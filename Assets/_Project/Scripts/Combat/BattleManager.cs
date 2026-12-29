using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// <summary>
/// Controla un combate 1v1 por turnos de personajes, estilo KOF por equipos de 3 (sin tag).
/// Cuando un luchador pierde, entra el siguiente de su equipo y ambos
/// vuelven a sus posiciones iniciales.
/// El compañero de apoyo siempre es el siguiente personaje del equipo;
/// el último personaje ya no tiene apoyo.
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

    private BattleHUD hud;
    private float timer = 99f;
    private int round = 1;
    private bool introActive;
    private bool hitStopping;
    private static Sprite assistPowerSprite;

    private int playerIndex;
    private int enemyIndex;
    // El compañero solo puede salir una vez cada 10 segundos:
    // sin esto salía dos o tres veces seguidas y al mismo tiempo.
    private float nextAssistTime;
    public float AssistCooldownRemaining =>
        Mathf.Max(0f, nextAssistTime - Time.time);

    void Start()
    {
        // Por si se entra directo a Battle sin pasar por Bootstrap.
        BootstrapLoader.ApplyFrameRate();
        // La pista de controles de la escena puede ser de un Setup
        // viejo: se actualiza en runtime con el doble toque A/D.
        var hint = GameObject.Find("HintText");
        var hintText = hint != null ? hint.GetComponent<TextMeshProUGUI>() : null;
        if (hintText != null)
            hintText.text = "P1: A/D caminar - doble toque hacia el rival correr - doble toque atrás dash - W saltar - S agacharse - J puño - U patada - I Advance Strike - K activar apoyo - P poder - L Asistencia - ESC pausa";
        InitBattle();
    }

    public void InitBattle()
    {
        battleOver = false;
        assistUsed = false;
        nextAssistTime = 0f;
        playerIndex = 0;
        enemyIndex = 0;
        round = 1;
        timer = 99f;

        // Si GameManager ya tiene party, úsala como equipo del jugador.
        if (GameManager.Instance != null && GameManager.Instance.currentParty.Count > 0)
        {
            playerTeam = new List<FighterData>(GameManager.Instance.currentParty);
        }

        // Si el selector eligió equipo rival para el bot, se usa.
        if (GameManager.Instance != null && GameManager.Instance.enemyParty.Count > 0)
        {
            enemyTeam = new List<FighterData>(GameManager.Instance.enemyParty);
        }

        // Si los equipos vienen vacíos o con nulos (el setup no los
        // guardó en la escena Battle, como pasó con allNodes), se
        // crean en memoria para que el combate arranque igual.
        playerTeam.RemoveAll(f => f == null);
        enemyTeam.RemoveAll(f => f == null);
        if (playerTeam.Count == 0)
        {
            Debug.LogWarning("[BattleManager] playerTeam vacío, creando equipo en memoria.");
            playerTeam = new List<FighterData>
            {
                CreateFallbackFighter("Kael", 1000, 12, 8, 10),
                CreateFallbackFighter("Mira", 900, 8, 12, 8),
                CreateFallbackFighter("Ren", 1200, 10, 8, 14)
            };
        }
        if (enemyTeam.Count == 0)
        {
            Debug.LogWarning("[BattleManager] enemyTeam vacío, creando equipo en memoria.");
            enemyTeam = new List<FighterData>
            {
                CreateFallbackFighter("Ren", 1200, 10, 8, 14),
                CreateFallbackFighter("Mira", 900, 8, 12, 8),
                CreateFallbackFighter("Kael", 1000, 12, 8, 10)
            };
        }
        if (spawnP1 == null) spawnP1 = CreateSpawn("SpawnP1", new Vector3(-3f, -1f, 0f));
        if (spawnP2 == null) spawnP2 = CreateSpawn("SpawnP2", new Vector3(3f, -1f, 0f));

        hasTeamSuper = CheckTeamSuper();

        currentP1 = SpawnFighter(playerTeam[playerIndex], spawnP1, true, null);
        currentP2 = SpawnFighter(enemyTeam[enemyIndex], spawnP2, false, null);
        if (currentP1 == null || currentP2 == null)
        {
            Debug.LogError("[BattleManager] No se pudo spawnear a los luchadores, combate cancelado.");
            battleOver = true;
            return;
        }

        // Ahora que existen los dos, se asignan como oponentes entre sí.
        currentP1.InitFighter(playerTeam[playerIndex], currentP2.transform, hasTeamSuper);
        currentP2.InitFighter(enemyTeam[enemyIndex], currentP1.transform, false);
        ResetFighterPositions();

        Debug.Log($"Combate iniciado. Súper de Equipo disponible: {hasTeamSuper}");

        // Conecta el HUD: sin esto las barras se quedaban llenas
        // aunque la vida bajara en consola.
        hud = FindAnyObjectByType<BattleHUD>();
        if (hud != null)
        {
            hud.SetMaxHealth(currentP1, true);
            hud.SetMaxHealth(currentP2, false);
            hud.SetTeamSuperAvailable(hasTeamSuper);
            hud.SetRound(round);
            hud.SetTimer(timer);
        }

        // Entrada estilo KOF XV: "ROUND 1" y luego "¡PELEA!".
        // Nadie se mueve ni pega hasta que termina la entrada.
        StartCoroutine(IntroSequence());
    }

    // Cada pelea entre dos personajes empieza desde las posiciones
    // iniciales: P1 a la izquierda mirando a la derecha y P2 a la
    // derecha mirando a la izquierda, sin velocidad ni ataques viejos.
    void ResetFighterPositions()
    {
        if (currentP1 != null && spawnP1 != null)
            currentP1.ResetForNextRound(spawnP1.position, true);
        if (currentP2 != null && spawnP2 != null)
            currentP2.ResetForNextRound(spawnP2.position, false);
    }

    // El apoyo siempre es el siguiente en entrar. Si el personaje
    // actual ya es el último del equipo, no hay compañero de apoyo.
    public FighterData NextAssistData()
    {
        int nextIndex = playerIndex + 1;
        if (nextIndex < 0 || nextIndex >= playerTeam.Count) return null;
        return playerTeam[nextIndex];
    }

    public bool HasNextAssist()
    {
        return NextAssistData() != null;
    }

    // Los que aun no pelean, en orden de entrada. El primero de
    // la lista del jugador es el compañero de apoyo.
    public List<FighterData> RemainingTeam(bool isPlayer)
    {
        var team = isPlayer ? playerTeam : enemyTeam;
        int index = isPlayer ? playerIndex : enemyIndex;
        var rest = new List<FighterData>();
        for (int i = index + 1; i < team.Count; i++)
            if (team[i] != null) rest.Add(team[i]);
        return rest;
    }

    // Entrada de cada round: el texto en pantalla y la pausa
    // antes de que empiece la pelea, como en los videos de KOF.
    private IEnumerator IntroSequence()
    {
        introActive = true;
        battleOver = true;
        if (hud != null) hud.ShowKO($"ROUND {round}");
        yield return new WaitForSeconds(1.2f);
        if (hud != null) hud.ShowKO("¡PELEA!");
        yield return new WaitForSeconds(0.6f);
        if (hud != null) hud.ShowKO("");
        battleOver = false;
        introActive = false;
    }

    // Pausa de impacto: congela el juego unas centésimas para
    // que cada golpe se sienta. La patada usa una pausa más larga.
    public void HitStop(float seconds)
    {
        if (hitStopping) return;
        StartCoroutine(HitStopCoroutine(seconds));
    }

    private IEnumerator HitStopCoroutine(float seconds)
    {
        hitStopping = true;
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(seconds);
        Time.timeScale = 1f;
        hitStopping = false;
    }

    // Sacudida de cámara en golpes fuertes (patada, súper).
    public void ShakeCamera(float strength)
    {
        StartCoroutine(ShakeCameraCoroutine(strength));
    }

    private IEnumerator ShakeCameraCoroutine(float strength)
    {
        var cam = Camera.main;
        if (cam == null) yield break;
        Vector3 original = cam.transform.position;
        float t = 0f;
        while (t < 0.15f)
        {
            t += Time.unscaledDeltaTime;
            cam.transform.position = original + new Vector3(
                Random.Range(-strength, strength),
                Random.Range(-strength, strength), 0f);
            yield return null;
        }
        cam.transform.position = original;
    }

    static Transform CreateSpawn(string name, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.position = pos;
        return go.transform;
    }

    static FighterData CreateFallbackFighter(string id, int maxHealth, int fuerza, int tecnica, int aguante)
    {
        // Primero intenta cargar el FighterData real del proyecto
        // (creado por Setup Completo en Resources/Fighters). Ese
        // trae prefab y AnimatorController, así el luchador ya no
        // es un cuadro de color. Solo si no existe, crea uno en
        // memoria.
        var real = Resources.Load<FighterData>($"Fighters/{id}");
        if (real != null)
        {
            Debug.Log($"[BattleManager] {id} cargado desde Resources/Fighters, prefab: {(real.prefab != null ? "sí" : "no")}.");
            return real;
        }
        var data = ScriptableObject.CreateInstance<FighterData>();
        data.fighterId = id;
        data.displayName = id;
        data.maxHealth = maxHealth;
        data.fuerza = fuerza;
        data.tecnica = tecnica;
        data.aguante = aguante;
        return data;
    }

    /// <summary>
    /// El Súper de Equipo requiere: Kael y Mira en el equipo Y el perk de vínculo nivel 3.
    /// </summary>
    public bool CheckTeamSuper()
    {
        // Ya no hay historia ni vínculos que desbloquear: el súper
        // está disponible para cualquier equipo con 3 barras llenas.
        return true;
    }

    public FighterController SpawnFighter(FighterData data, Transform spawnPoint, bool isPlayerOne, Transform opponentTransform)
    {
        if (data == null)
        {
            Debug.LogError("BattleManager: FighterData nulo al spawnear.");
            return null;
        }

        // Si el FighterData no trae prefab (el setup no lo asignó),
        // se crea un luchador provisional en runtime con un cuadro
        // de color, para probar movimiento, salto y ataque.
        if (data.prefab == null)
        {
            Debug.LogWarning($"[BattleManager] {data.displayName} sin prefab, creando luchador provisional.");
            var fallback = CreateFallbackFighterObject(data, spawnPoint, isPlayerOne);
            if (fallback != null) fallback.useAI = !isPlayerOne;
            return fallback;
        }

        GameObject go = Instantiate(data.prefab, spawnPoint.position, Quaternion.identity);
        FighterController fighter = go.GetComponent<FighterController>();
        if (fighter == null)
        {
            Debug.LogError($"BattleManager: el prefab de {data.displayName} no tiene FighterController.");
            return null;
        }

        fighter.isPlayerOne = isPlayerOne;
        // P2 lo pelea el bot: se acerca, pega, bloquea y salta.
        fighter.useAI = !isPlayerOne;

        Animator animator = go.GetComponent<Animator>();
        if (animator != null && data.animatorController != null)
        {
            animator.runtimeAnimatorController = data.animatorController;
        }

        return fighter;
    }

    FighterController CreateFallbackFighterObject(FighterData data, Transform spawnPoint, bool isPlayerOne)
    {
        var go = new GameObject(data.fighterId);
        go.transform.position = spawnPoint != null ? spawnPoint.position : Vector3.zero;
        try { go.tag = "Hurtbox"; } catch { }

        // Cuadro de color como sprite provisional.
        var tex = new Texture2D(32, 64);
        var pixels = new Color[32 * 64];
        Color c = data.fighterId == "Kael" ? Color.red
            : data.fighterId == "Mira" ? new Color(0.6f, 0.2f, 0.8f)
            : new Color(0.6f, 0.4f, 0.2f);
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.Apply();
        var sprite = Sprite.Create(tex, new Rect(0, 0, 32, 64), new Vector2(0.5f, 0.5f), 32f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = c;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.gravityScale = 4f;
        var hurtbox = go.AddComponent<CapsuleCollider2D>();
        hurtbox.size = new Vector2(0.8f, 1.8f);
        hurtbox.direction = CapsuleDirection2D.Vertical;
        go.AddComponent<Animator>();
        // Si el FighterData ya tiene AnimatorController (tras correr
        // Setup Animaciones), el luchador provisional muestra el
        // personaje real animado en vez del cuadro de color.
        var fallbackAnimator = go.GetComponent<Animator>();
        if (fallbackAnimator != null && data.animatorController != null)
            fallbackAnimator.runtimeAnimatorController = data.animatorController;

        var groundCheck = new GameObject("GroundCheck");
        groundCheck.transform.SetParent(go.transform);
        groundCheck.transform.localPosition = new Vector3(0f, -0.95f, 0f);

        var fighter = go.AddComponent<FighterController>();
        fighter.data = data;
        fighter.isPlayerOne = isPlayerOne;

        var hitboxGO = new GameObject("AttackHitbox");
        hitboxGO.transform.SetParent(go.transform);
        hitboxGO.transform.localPosition = new Vector3(0.8f, 0.2f, 0f);
        var hitbox = hitboxGO.AddComponent<BoxCollider2D>();
        hitbox.size = new Vector2(1.2f, 0.8f);
        hitbox.isTrigger = true;
        hitbox.enabled = false;
        hitboxGO.AddComponent<HitboxManager>();

        return fighter;
    }

    private bool koInProgress;

    void Update()
    {
        if (battleOver || currentP1 == null || currentP2 == null) return;

        // Actualiza las barras de vida, súper y ceniza cada frame.
        if (hud == null) hud = FindAnyObjectByType<BattleHUD>();
        if (hud != null)
        {
            hud.UpdateFighter(currentP1, true);
            hud.UpdateFighter(currentP2, false);
            hud.UpdateAssist(currentP1, NextAssistData(),
                AssistCooldownRemaining);
            hud.SetTeamQueue(RemainingTeam(true), RemainingTeam(false));
            hud.SetTeamSuperAvailable(hasTeamSuper && currentP1.superBars >= 3);
        }

        if (!koInProgress && currentP1.currentHealth <= 0)
        {
            StartCoroutine(KOSequence(true));
        }
        else if (!koInProgress && currentP2.currentHealth <= 0)
        {
            StartCoroutine(KOSequence(false));
        }

        // El temporizador baja como en KOF: si se acaba el tiempo,
        // pierde el que tenga menos vida.
        if (!introActive && !koInProgress)
        {
            timer -= Time.deltaTime;
            if (hud != null) hud.SetTimer(Mathf.Max(0f, timer));
            if (timer <= 0f)
            {
                timer = 99f;
                TimeUp();
            }
        }
    }

    void TimeUp()
    {
        if (koInProgress || battleOver) return;
        bool playerOneLost = currentP1.currentHealth <= currentP2.currentHealth;
        Debug.Log("¡Tiempo! Pierde el que tenía menos vida.");
        StartCoroutine(KOSequence(playerOneLost));
    }

    // Final estilo KOF: el perdedor cae con animación KO, sale
    // "K.O." en pantalla, y entra el siguiente o termina la pelea.
    private IEnumerator KOSequence(bool playerOneLost)
    {
        koInProgress = true;
        FighterSounds.PlayKO();
        var loser = playerOneLost ? currentP1 : currentP2;
        var winner = playerOneLost ? currentP2 : currentP1;
        if (loser != null) loser.PlayKO();
        if (hud != null) hud.ShowKO("K.O.");
        Debug.Log("K.O.");
        yield return new WaitForSeconds(1.5f);
        if (hud != null) hud.ShowKO("");
        OnFighterKO(playerOneLost);
        koInProgress = false;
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
            currentP2.InitFighter(enemyTeam[enemyIndex], currentP1.transform, false, false);
            ResetFighterPositions();
            timer = 99f;
            Debug.Log($"Entra {playerTeam[playerIndex].displayName} por el jugador.");
            if (hud != null)
            {
                hud.SetMaxHealth(currentP1, true);
                hud.SetTimer(timer);
            }
            round++;
            if (hud != null) hud.SetRound(round);
            StartCoroutine(IntroSequence());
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
            currentP1.InitFighter(playerTeam[playerIndex], currentP2.transform, hasTeamSuper, false);
            ResetFighterPositions();
            timer = 99f;
            Debug.Log($"Entra {enemyTeam[enemyIndex].displayName} por el enemigo.");
            if (hud != null)
            {
                hud.SetMaxHealth(currentP2, false);
                hud.SetTimer(timer);
            }
            round++;
            if (hud != null) hud.SetRound(round);
            StartCoroutine(IntroSequence());
        }
    }

    /// <summary>
    /// Asistencia: el compañero de apoyo siempre es el siguiente
    /// personaje en entrar. Si el actual es el último, no hay apoyo
    /// y no se gasta ninguna carga.
    /// </summary>
    public void CallAssist()
    {
        if (battleOver) return;
        if (currentP1 == null || playerTeam.Count < 2) return;

        FighterData assistData = NextAssistData();
        if (assistData == null)
        {
            Debug.Log("Eres el último personaje: ya no tienes compañero de apoyo.");
            return;
        }

        // Se gasta una carga, y se recargan pegando 6 veces al
        // rival (barra azul).
        if (currentP1.assistCharges <= 0)
        {
            Debug.Log("Sin asistencias. Pega 6 veces al rival para cargar una (barra azul).");
            return;
        }

        // Una sola salida cada 10 segundos, aunque queden cargas.
        if (Time.time < nextAssistTime)
        {
            Debug.Log($"Apoyo en espera: {AssistCooldownRemaining:0} s.");
            return;
        }
        nextAssistTime = Time.time + 10f;

        // Con las 3 cargas llenas (barra roja), L llama a los dos
        // compañeros que quedan, o al único que quede, a hacer un
        // combo que baja poco menos de la mitad de la vida.
        if (currentP1.assistCharges >= 3)
        {
            currentP1.assistCharges = 0;
            StartCoroutine(TeamComboCoroutine(RemainingTeam(true)));
            return;
        }

        currentP1.assistCharges--;
        StartCoroutine(AssistCoroutine(assistData));
    }


    private IEnumerator TeamComboCoroutine(List<FighterData> mates)
    {
        if (mates == null || mates.Count == 0 || currentP2 == null)
            yield break;
        int totalDamage = Mathf.RoundToInt(currentP2.data.maxHealth * 0.65f);
        int hitsPerMate = 4;
        int perHit = Mathf.Max(1, totalDamage / (mates.Count * hitsPerMate));
        foreach (var mate in mates)
        {
            var assist = SpawnFighter(mate, spawnP1, true, currentP2.transform);
            if (assist == null) continue;
            assist.InitFighter(mate, currentP2.transform, false);
            assist.enabled = false;
            assist.transform.position = currentP2.transform.position
                + new Vector3(currentP2.transform.position.x
                    > currentP1.transform.position.x ? -1.2f : 1.2f, 0f, 0f);
            FighterSounds.PlayShout(mate);
            var anim = assist.GetComponent<Animator>();
            Debug.Log($"{mate.displayName} entra al combo de equipo.");
            for (int i = 0; i < hitsPerMate; i++)
            {
                if (currentP2 == null || currentP2.currentHealth <= 0) break;
                if (anim != null)
                    anim.SetTrigger(i % 2 == 0 ? "LightAttack" : "Kick");
                var result = currentP2.TakeDamage(perHit, assist.transform, true);
                if (result == FighterController.HitResult.Hit)
                    FighterSounds.PlayPunchHit();
                else if (result == FighterController.HitResult.Blocked)
                    FighterSounds.PlayBlock();
                yield return new WaitForSeconds(0.18f);
            }
            if (assist != null) Destroy(assist.gameObject);
            yield return new WaitForSeconds(0.15f);
        }
        var foeRb = currentP2 != null
            ? currentP2.GetComponent<Rigidbody2D>() : null;
        if (foeRb != null)
            foeRb.linearVelocity = new Vector2(
                currentP2.transform.position.x > currentP1.transform.position.x
                    ? 8f : -8f, 6f);
    }

    private IEnumerator AssistCoroutine(FighterData assistData)
    {
        if (assistData == null) yield break;

        FighterController assist = SpawnFighter(assistData, spawnP1, true, currentP2.transform);
        if (assist == null) yield break;

        assist.InitFighter(assistData, currentP2.transform, false);
        // La asistencia solo entra, lanza su poder y se va: sin
        // esto corría el mismo Update que un luchador normal
        // (leyendo el mando de P1) y pesaba como otro peleador.
        assist.enabled = false;
        // Entra gritando, como en los juegos de pelea.
        FighterSounds.PlayShout(assistData);
        Animator assistAnimator = assist.GetComponent<Animator>();
        if (assistAnimator != null) assistAnimator.SetTrigger("AssistAttack");

        Debug.Log($"{assistData.displayName} entra como asistencia.");
        // La asistencia lanza un poder: un proyectil hacia el rival.
        yield return new WaitForSeconds(0.2f);
        SpawnAssistProjectile(assist, assistData);
        yield return new WaitForSeconds(1.0f);

        if (assist != null) Destroy(assist.gameObject);
    }

    void SpawnAssistProjectile(FighterController assist, FighterData assistData)
    {
        if (assist == null || currentP2 == null) return;
        var go = new GameObject("AssistPower");
        float dir = currentP2.transform.position.x > assist.transform.position.x ? 1f : -1f;
        go.transform.position = assist.transform.position + new Vector3(dir * 0.8f, 0.2f, 0f);

        // Sprite blanco compartido: crear textura y sprite nuevos
        // en cada asistencia dejaba basura en memoria.
        if (assistPowerSprite == null)
        {
            var tex = new Texture2D(16, 16);
            var pixels = new Color[16 * 16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            tex.SetPixels(pixels);
            tex.Apply();
            assistPowerSprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 32f);
        }
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = assistPowerSprite;
        // El poder de la asistencia es del elemento del que asiste:
        // agua azul, fuego naranja, oscuridad morada, etc. Si el
        // FighterData es de antes de los elementos (element vacío),
        // se usan los colores viejos de Mira/Ren.
        sr.color = !string.IsNullOrEmpty(assistData.element)
            ? assistData.elementColor
            : assistData.fighterId == "Mira" ? new Color(0.7f, 0.3f, 1f)
            : assistData.fighterId == "Ren" ? new Color(1f, 0.6f, 0.2f)
            : Color.yellow;
        // Bola del tamaño de una mano (0.5 unidades), no de 2.
        go.transform.localScale = new Vector3(1f, 1f, 1f);

        var proj = go.AddComponent<AssistProjectile>();
        proj.target = currentP2;
        proj.attacker = assist.transform;
        proj.damage = 80;
        proj.speed = 12f;
        proj.element = assistData.element;
        // Sonido de su elemento al lanzar el poder.
        FighterSounds.PlayElementPower(assistData.element);
        Debug.Log($"{assistData.displayName} lanza su poder.");
    }

    void EndBattle(bool playerWon)
    {
        battleOver = true;
        Debug.Log(playerWon ? "Victoria del jugador." : "Derrota del jugador.");
        StartCoroutine(EndBattleSequence(playerWon));
    }

    // Final estilo KOF: el ganador hace su pose de victoria y sale
    // el texto en pantalla. De ahí, según el ciclo arcade:
    // - Si ganaste, no hay pantalla de resultados: se sortea la
    //   siguiente tercia rival (sin repetir personajes hasta agotar
    //   el roster) y pasas directo a elegir de nuevo tu orden.
    // - Si perdiste, vas a Resultados, donde "Volver a intentar"
    //   te manda contra los mismos tres y "Salir" cierra el ciclo.
    private IEnumerator EndBattleSequence(bool playerWon)
    {
        var winner = playerWon ? currentP1 : currentP2;
        if (winner != null) winner.PlayVictory();
        if (hud != null) hud.ShowKO(playerWon ? "¡VICTORIA!" : "DERROTA");
        yield return new WaitForSeconds(3.5f);
        if (hud != null) hud.ShowKO("");

        string nextScene = "Results";
        var gm = GameManager.Instance;
        if (gm != null && gm.arcadeActive)
        {
            if (playerWon)
            {
                if (gm.AdvanceArcadeAfterWin())
                    nextScene = "CharacterSelect";
            }
            else
            {
                gm.RegisterArcadeLoss();
            }
        }

        try { UnityEngine.SceneManagement.SceneManager.LoadScene(nextScene); }
        catch { Debug.Log($"Fin de la pelea. Pulsa Stop y abre {nextScene} si quieres verla."); }
    }
}
