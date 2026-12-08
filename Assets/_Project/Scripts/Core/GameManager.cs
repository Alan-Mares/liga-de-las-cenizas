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
