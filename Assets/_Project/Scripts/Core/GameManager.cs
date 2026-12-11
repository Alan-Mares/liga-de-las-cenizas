using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Estado global de la partida: party, flags de historia y perks.
/// Persistente entre escenas (DontDestroyOnLoad). Vive solo en la escena Bootstrap.
/// Es el puente entre la narrativa (StoryManager) y el combate (BattleManager).
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Roster")]
    [Tooltip("Todos los FighterData disponibles, para resolver la party guardada por fighterId al cargar.")]
    [SerializeField] private List<FighterData> allFighters = new List<FighterData>();

    [Header("Estado de la partida")]
    public List<FighterData> currentParty = new List<FighterData>();
    public List<string> storyFlags = new List<string>();
    public List<string> unlockedPerks = new List<string>();
    public string currentNodeId = "Intro_01";

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // ---- Flags de historia ----

    public void AddFlag(string flag)
    {
        if (string.IsNullOrEmpty(flag)) return;
        if (!storyFlags.Contains(flag)) storyFlags.Add(flag);
    }

    public bool HasFlag(string flag)
    {
        if (string.IsNullOrEmpty(flag)) return true;
        return storyFlags.Contains(flag);
    }

    // ---- Perks ----

    public void UnlockPerk(string perkId)
    {
        if (string.IsNullOrEmpty(perkId)) return;
        if (!unlockedPerks.Contains(perkId)) unlockedPerks.Add(perkId);
    }

    public bool HasPerk(string perkId)
    {
        if (string.IsNullOrEmpty(perkId)) return false;
        return unlockedPerks.Contains(perkId);
    }

    // ---- Party ----

    public void SetParty(List<FighterData> party)
    {
        currentParty = new List<FighterData>(party);
    }

    // Equipo rival (bot), elegido en el selector de personajes.
    public List<FighterData> enemyParty = new List<FighterData>();

    public void SetEnemyParty(List<FighterData> party)
    {
        enemyParty = new List<FighterData>(party);
    }

    // ================================================================
    // Ciclo arcade de tercias rivales
    //
    // El jugador conserva su equipo y va peleando contra tercias
    // rivales al azar, sin repetir personajes: cada tercia derrotada
    // queda marcada y la siguiente sale de los que todavía no han
    // entrado. Cuentan los 20 personajes, incluidos los 3 de tu
    // equipo: también pueden salir como rivales, así que a veces
    // peleas contra tus mismos personajes. Son 6 tercias completas
    // (18) y una última con los 2 que faltaban más 1 que ya había
    // entrado, para que nadie se quede sin pelear: 7 tercias por
    // ciclo. Al derrotar esa última, empieza un ciclo nuevo con
    // todos disponibles otra vez, en otro orden al azar.
    //
    // Si pierdes, la tercia que te ganó NO se marca: "Volver a
    // intentar" te manda contra los mismos tres. Si sales, el ciclo
    // se cierra y al jugar de nuevo eliges otro equipo y empieza
    // otro ciclo desde cero.
    // ================================================================

    [Header("Ciclo arcade")]
    public bool arcadeActive;
    public bool lastBattleWon;
    // Tercia actual dentro del ciclo (1, 2, 3...) y número de ciclo.
    public int arcadeStage = 1;
    public int arcadeCycle = 1;
    // Ids de rivales ya derrotados en este ciclo.
    public List<string> arcadeUsedEnemyIds = new List<string>();
    // Al entrar a CharacterSelect con esto activo, se abre directo
    // la pantalla de orden con tu equipo, sin pasar por la ruleta.
    public bool pendingOrderSelection;

    // Empieza un ciclo nuevo con el equipo elegido en la ruleta y
    // sortea la primera tercia rival de los 20 personajes,
    // incluidos los de tu propio equipo.
    public void StartArcadeRun(List<FighterData> team, List<FighterData> allFighters)
    {
        SetParty(team);
        arcadeActive = true;
        lastBattleWon = false;
        arcadeStage = 1;
        arcadeCycle = 1;
        arcadeUsedEnemyIds = new List<string>();
        pendingOrderSelection = false;
        enemyParty = DrawNextEnemyTrio(allFighters);
    }

    // Ganaste: la tercia derrotada queda marcada, se sortea la
    // siguiente sin repetir a nadie que falte por entrar y se pide
    // elegir de nuevo el orden de tu equipo antes de pelear.
    // Devuelve false si no se pudo sortear (sin roster cargado).
    public bool AdvanceArcadeAfterWin()
    {
        if (!arcadeActive || currentParty.Count != 3) return false;

        var allFighters = new List<FighterData>(Resources.LoadAll<FighterData>("Fighters"));
        allFighters.RemoveAll(f => f == null);
        if (allFighters.Count < 3) return false;

        var justDefeatedIds = new List<string>();
        foreach (var fighter in enemyParty)
        {
            if (fighter == null || string.IsNullOrEmpty(fighter.fighterId)) continue;
            justDefeatedIds.Add(fighter.fighterId);
            if (!arcadeUsedEnemyIds.Contains(fighter.fighterId))
                arcadeUsedEnemyIds.Add(fighter.fighterId);
        }

        lastBattleWon = true;

        // ¿Ya entraron todos los rivales posibles? Empieza otro ciclo.
        if (UnusedRivals(allFighters).Count == 0)
        {
            arcadeCycle++;
            arcadeStage = 1;
            arcadeUsedEnemyIds.Clear();
        }
        else
        {
            arcadeStage++;
        }

        enemyParty = DrawNextEnemyTrio(allFighters, justDefeatedIds);
        if (enemyParty.Count != 3) return false;

        pendingOrderSelection = true;
        Debug.Log($"[Arcade] Ciclo {arcadeCycle}, tercia {arcadeStage}: " +
                  $"{enemyParty[0].displayName}, {enemyParty[1].displayName} y {enemyParty[2].displayName}.");
        return true;
    }

    // Perdiste: la tercia rival se queda como está para reintentar
    // contra los mismos tres; no se marca a nadie como derrotado.
    public void RegisterArcadeLoss()
    {
        lastBattleWon = false;
        pendingOrderSelection = false;
    }

    // "Volver a intentar": mismos tres rivales, solo se vuelve a
    // elegir el orden de tu equipo antes de la revancha.
    public void RetryArcadeBattle()
    {
        pendingOrderSelection = true;
    }

    // "Salir": se cierra el ciclo. Al jugar de nuevo eliges otro
    // equipo en la ruleta y las tercias empiezan desde cero.
    public void EndArcadeRun()
    {
        arcadeActive = false;
        lastBattleWon = false;
        arcadeStage = 1;
        arcadeCycle = 1;
        arcadeUsedEnemyIds.Clear();
        pendingOrderSelection = false;
        enemyParty = new List<FighterData>();
    }

    // Rivales que todavía no han entrado en este ciclo: todos los
    // personajes (también los de tu equipo) menos los ya derrotados.
    List<FighterData> UnusedRivals(List<FighterData> allFighters)
    {
        var unused = new List<FighterData>();
        foreach (var fighter in allFighters)
        {
            if (fighter == null || string.IsNullOrEmpty(fighter.fighterId)) continue;
            if (arcadeUsedEnemyIds.Contains(fighter.fighterId)) continue;
            unused.Add(fighter);
        }
        return unused;
    }

    // Sortea la siguiente tercia. Primero entran los que faltan por
    // pelear; si al final solo quedan 2 o 1 sin entrar, esos entran
    // sí o sí y la tercia se completa con alguien que ya peleó
    // (evitando, si se puede, a los de la tercia que acabas de ganar).
    List<FighterData> DrawNextEnemyTrio(
        List<FighterData> allFighters, List<string> avoidFillerIds = null)
    {
        var trio = new List<FighterData>();
        var unused = UnusedRivals(allFighters);

        while (unused.Count > 0 && trio.Count < 3)
        {
            int i = Random.Range(0, unused.Count);
            trio.Add(unused[i]);
            unused.RemoveAt(i);
        }

        if (trio.Count < 3)
        {
            var fillers = new List<FighterData>();
            var fallbackFillers = new List<FighterData>();
            foreach (var fighter in allFighters)
            {
                if (fighter == null || string.IsNullOrEmpty(fighter.fighterId)) continue;
                if (trio.Contains(fighter)) continue;
                if (avoidFillerIds != null && avoidFillerIds.Contains(fighter.fighterId))
                    fallbackFillers.Add(fighter);
                else
                    fillers.Add(fighter);
            }

            while (trio.Count < 3 && (fillers.Count > 0 || fallbackFillers.Count > 0))
            {
                var source = fillers.Count > 0 ? fillers : fallbackFillers;
                int i = Random.Range(0, source.Count);
                trio.Add(source[i]);
                source.RemoveAt(i);
            }
        }

        // Mezclar el orden de pelea de la tercia, para que el que
        // completa la última tercia no salga siempre al final.
        for (int i = trio.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            var tmp = trio[i];
            trio[i] = trio[j];
            trio[j] = tmp;
        }

        return trio;
    }

    public bool PartyContains(string fighterId)
    {
        foreach (var fighter in currentParty)
        {
            if (fighter != null && fighter.fighterId == fighterId) return true;
        }
        return false;
    }

    public FighterData FindFighter(string fighterId)
    {
        foreach (var fighter in allFighters)
        {
            if (fighter != null && fighter.fighterId == fighterId) return fighter;
        }
        return null;
    }

    // ---- Guardado ----

    public void NewGame()
    {
        storyFlags = new List<string>();
        unlockedPerks = new List<string>();
        currentParty = new List<FighterData>();
        currentNodeId = "Intro_01";
        SaveGame();
    }

    public void SaveGame()
    {
        var data = new SaveData
        {
            flags = new List<string>(storyFlags),
            unlockedPerks = new List<string>(unlockedPerks),
            currentNodeId = currentNodeId
        };

        data.partyIds = new List<string>();
        foreach (var fighter in currentParty)
        {
            if (fighter != null) data.partyIds.Add(fighter.fighterId);
        }

        if (StoryManager.Instance != null && StoryManager.Instance.currentNode != null)
        {
            data.currentNodeId = StoryManager.Instance.currentNode.nodeId;
            currentNodeId = data.currentNodeId;
        }

        SaveSystem.Save(data);
        Debug.Log("Partida guardada en Liga de las Cenizas.");
    }

    public void LoadGame()
    {
        SaveData data = SaveSystem.Load();
        if (data == null) return;

        storyFlags = data.flags ?? new List<string>();
        unlockedPerks = data.unlockedPerks ?? new List<string>();
        currentNodeId = string.IsNullOrEmpty(data.currentNodeId) ? "Intro_01" : data.currentNodeId;

        currentParty = new List<FighterData>();
        if (data.partyIds != null)
        {
            foreach (string id in data.partyIds)
            {
                FighterData fighter = FindFighter(id);
                if (fighter != null) currentParty.Add(fighter);
            }
        }

        Debug.Log($"Partida cargada. Flags: {storyFlags.Count}, Perks: {unlockedPerks.Count}, Party: {currentParty.Count}");
    }
}
