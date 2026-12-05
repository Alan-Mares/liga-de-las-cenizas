using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Controla un combate 1v1 por turnos de personajes, estilo KOF por equipos de 3 (sin tag).
/// Cuando un luchador pierde, entra el siguiente de su equipo.
/// La asistencia solo se puede usar una vez por pelea.
/// El Súper de Equipo solo se habilita si la historia desbloqueó el vínculo
/// "Vinculo_Kael_Mira_Nivel3" y Kael y Mira están en el equipo del jugador.
/// Vive solo en la escena Battle.
/// </summary>
public class BattleManager : MonoBehaviour
{
    public const string TeamSuperPerkId = "Vinculo_Kael_Mira_Nivel3";

    [Header("Spawns")]
    [SerializeField] private Transform spawnP1;
    [SerializeField] private Transform spawnP2;

    [Header("Equipos")]
    [SerializeField] private List<FighterData> playerTeam = new List<FighterData>();
    [SerializeField] private List<FighterData> enemyTeam = new List<FighterData>();

    [Header("Estado")]
    public FighterController currentP1;
    public FighterController currentP2;
    public bool hasTeamSuper;
    public bool assistUsed;
    public bool battleOver;

    private int playerIndex;
    private int enemyIndex;

    void Start()
    {
        InitBattle();
    }

    public void InitBattle()
    {
        battleOver = false;
        assistUsed = false;
        playerIndex = 0;
        enemyIndex = 0;

        // Si GameManager ya tiene party, úsala como equipo del jugador.
        if (GameManager.Instance != null && GameManager.Instance.currentParty.Count > 0)
        {
            playerTeam = new List<FighterData>(GameManager.Instance.currentParty);
        }

        hasTeamSuper = CheckTeamSuper();

        currentP1 = SpawnFighter(playerTeam[playerIndex], spawnP1, true, null);
        currentP2 = SpawnFighter(enemyTeam[enemyIndex], spawnP2, false, null);

        // Ahora que existen los dos, se asignan como oponentes entre sí.
        currentP1.InitFighter(playerTeam[playerIndex], currentP2.transform, hasTeamSuper);
        currentP2.InitFighter(enemyTeam[enemyIndex], currentP1.transform, false);

        Debug.Log($"Combate iniciado. Súper de Equipo disponible: {hasTeamSuper}");
    }

    /// <summary>
    /// El Súper de Equipo requiere: Kael y Mira en el equipo Y el perk de vínculo nivel 3.
    /// </summary>
    public bool CheckTeamSuper()
    {
        if (GameManager.Instance == null) return false;

        bool hasKael = GameManager.Instance.PartyContains("Kael");
        bool hasMira = GameManager.Instance.PartyContains("Mira");
        bool hasBond = GameManager.Instance.HasPerk(TeamSuperPerkId);

        // Si la party aún no se cargó en GameManager, revisa playerTeam directamente.
        if (GameManager.Instance.currentParty.Count == 0)
        {
            hasKael = playerTeam.Exists(f => f != null && f.fighterId == "Kael");
            hasMira = playerTeam.Exists(f => f != null && f.fighterId == "Mira");
        }

        return hasKael && hasMira && hasBond;
    }

    public FighterController SpawnFighter(FighterData data, Transform spawnPoint, bool isPlayerOne, Transform opponentTransform)
    {
        if (data == null || data.prefab == null)
        {
            Debug.LogError("BattleManager: FighterData o prefab nulo al spawnear.");
            return null;
        }

        GameObject go = Instantiate(data.prefab, spawnPoint.position, Quaternion.identity);
        FighterController fighter = go.GetComponent<FighterController>();
        if (fighter == null)
        {
            Debug.LogError($"BattleManager: el prefab de {data.displayName} no tiene FighterController.");
            return null;
        }

        fighter.isPlayerOne = isPlayerOne;

        Animator animator = go.GetComponent<Animator>();
        if (animator != null && data.animatorController != null)
        {
            animator.runtimeAnimatorController = data.animatorController;
        }

        return fighter;
    }

    void Update()
    {
        if (battleOver || currentP1 == null || currentP2 == null) return;

        if (currentP1.currentHealth <= 0)
        {
            OnFighterKO(true);
        }
        else if (currentP2.currentHealth <= 0)
        {
            OnFighterKO(false);
        }
    }

    void OnFighterKO(bool playerOneLost)
    {
        if (playerOneLost)
        {
            playerIndex++;
            if (playerIndex >= playerTeam.Count)
            {
                EndBattle(false);
                return;
            }

            Destroy(currentP1.gameObject);
            currentP1 = SpawnFighter(playerTeam[playerIndex], spawnP1, true, currentP2.transform);
            currentP1.InitFighter(playerTeam[playerIndex], currentP2.transform, hasTeamSuper);
            currentP2.InitFighter(enemyTeam[enemyIndex], currentP1.transform, false);
            Debug.Log($"Entra {playerTeam[playerIndex].displayName} por el jugador.");
        }
        else
        {
            enemyIndex++;
            if (enemyIndex >= enemyTeam.Count)
            {
                EndBattle(true);
                return;
            }

            Destroy(currentP2.gameObject);
            currentP2 = SpawnFighter(enemyTeam[enemyIndex], spawnP2, false, currentP1.transform);
            currentP2.InitFighter(enemyTeam[enemyIndex], currentP1.transform, false);
            currentP1.InitFighter(playerTeam[playerIndex], currentP2.transform, hasTeamSuper);
            Debug.Log($"Entra {enemyTeam[enemyIndex].displayName} por el enemigo.");
        }
    }

    /// <summary>
    /// Asistencia: llama a un compañero una vez por pelea.
    /// El compañero entra, hace su ataque (animación "AssistAttack") y sale.
    /// </summary>
    public void CallAssist()
    {
        if (battleOver || assistUsed) return;
        if (currentP1 == null || playerTeam.Count < 2) return;

        assistUsed = true;
        StartCoroutine(AssistCoroutine());
    }

    private IEnumerator AssistCoroutine()
    {
        // El siguiente compañero disponible de la party (que no sea el actual).
        FighterData assistData = null;
        foreach (var fighter in playerTeam)
        {
            if (fighter != null && fighter != playerTeam[playerIndex])
            {
                assistData = fighter;
                break;
            }
        }
        if (assistData == null) yield break;

        FighterController assist = SpawnFighter(assistData, spawnP1, true, currentP2.transform);
        if (assist == null) yield break;

        assist.InitFighter(assistData, currentP2.transform, false);
        Animator assistAnimator = assist.GetComponent<Animator>();
        if (assistAnimator != null) assistAnimator.SetTrigger("AssistAttack");

        Debug.Log($"{assistData.displayName} entra como asistencia.");
        yield return new WaitForSeconds(1.2f);

        if (assist != null) Destroy(assist.gameObject);
    }

    void EndBattle(bool playerWon)
    {
        battleOver = true;
        Debug.Log(playerWon ? "Victoria del jugador." : "Derrota del jugador.");
        // Aquí: cargar la escena Results y guardar progreso con GameManager.Instance.SaveGame();
    }
}
