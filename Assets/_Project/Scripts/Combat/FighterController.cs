using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public class FighterController : MonoBehaviour
{
    // Cómo terminó un golpe, para elegir el sonido correcto.
    public enum HitResult
    {
        None,     // ya estaba KO, no pasó nada
        Hit,      // conectó
        Blocked,  // lo cubrió sosteniendo hacia atrás
        Absorbed, // lo absorbió el Advance Strike y contraatacó
        Evaded    // lo esquivó con el dash hacia atrás (doble toque)
    }

    [Header("Referencias")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Animator animator;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private Transform opponent;

    [Header("Movimiento")]
    // Caminar ya no va a 6: a esa velocidad los pies patinaban
    // porque la zancada del sprite es corta. Caminar hacia el
    // rival es un poco más rápido que retroceder, como en KOF,
    // y la velocidad de verdad llega con el doble toque (correr).
    [SerializeField] private float walkForwardSpeed = 3.4f;
    [SerializeField] private float walkBackSpeed = 2.9f;
    [SerializeField] private float runSpeed = 7.4f;
    [SerializeField] private float backdashSpeed = 7.2f;
    [SerializeField] private float jumpForce = 12f;
    [SerializeField] private float groundCheckRadius = 0.15f;

    [Header("Escenario")]
    [SerializeField] private float stageMinX = -5f;
    [SerializeField] private float stageMaxX = 5f;

    [Header("Stats")]
    public FighterData data;
    public int currentHealth;
    public int superBars; // 0 a 3
    public float superMeter; // 0 a 1: llena una barra al llegar a 1
    public int assistCharges = 1; // asistencias guardadas, máx 3
    public float assistMeter; // 0 a 1: con 6 golpes se carga una asistencia
    public const int AssistHitsPerCharge = 4;
    public float ashMeter; // 0 a 100, comeback
    public bool hasTeamSuper; // Viene de la historia, ver sección D
    public bool isPlayerOne = true;
    public bool useAI; // P2: el bot pelea solo (ataca, bloquea, salta)
    public bool isKO;
    public bool IsAttacking => isAttacking;
    public bool IsRunning => isRunning;
    public bool IsBackdashing => backdashTimer > 0f;
    // Advance Strike (KOF XV): contraataque que absorbe golpes.
    public bool advanceStrikeActive;
    private float advanceTimer;

    // Aturdimiento al recibir un golpe: la patada aturde más que
    // el puño, por eso se siente más pesada.
    private float hitstunTimer;
    // Squash & stretch: al aterrizar el cuerpo se aplasta un poco
    // y al saltar se estira, para que no se vean tan tiezos. 1 = normal.
    private float squashY = 1f;
    private bool wasGrounded = true;

    private float moveInput;
    // Dirección sostenida antes de agacharse. Al agacharse el
    // movimiento se pone en 0, pero S + atrás debe seguir contando
    // como bloqueo agachado; por eso se guarda aparte.
    private float rawMoveInput;
    private bool wasBlocking;
    private bool isGrounded;
    private bool facingRight = true;
    private bool isAttacking;
    private int jumpCount;
    private const int MaxJumps = 2; // Doble salto, no más.
    private FighterInput input;
    // Doble toque A/D: hacia el rival corre (sosteniendo el
    // segundo toque), hacia atrás hace dash de esquive con un
    // pequeño salto. Solo de pie en el suelo: ni saltando ni
    // agachado, como se pidió.
    private const float DoubleTapWindow = 0.28f;
    private const float BackdashDuration = 0.30f;
    private const float BackdashInvulnTime = 0.17f;
    private int lastTapDirection;
    private float lastTapTime = -10f;
    private bool isRunning;
    private int runDirection;
    private bool aiRunning;
    private float backdashTimer;
    private float backdashInvulnTimer;
    private int backdashDirection;
    private bool backdashAirborne;
    // Velocidad horizontal deseada y actual: se acelera y frena
    // suave en vez de arrancar/parar de golpe, para que caminar
    // y correr se vean con peso y no tiezos.
    private float targetMoveVelocityX;
    private float currentMoveVelocityX;
    private float locomotionPhase;
    private float aiCooldown;
    private float aiBlockTimer;
    private bool aiCrouch;
    // Cachés para no buscar objetos ni crear arreglos cada frame:
    // en una laptop modesta eso se nota como lentitud.
    private BattleManager battleManager;
    private FighterController foeCache;
    private Transform foeTransformCache;
    private HashSet<string> triggerNames;
    private readonly Collider2D[] groundHits = new Collider2D[8];
    private float lastAnimSpeed = -1f;
    private bool lastAnimGrounded;
    private bool lastAnimCrouching;
    private SpriteRenderer spriteRenderer;
    private float coyoteTimer;
    private float jumpBufferTimer;
    // Movimiento de palanca: 1 adelante, 2 abajo, 3 atrás,
    // relativo a donde mira. Con D-S-A (o A-S-D) + I sale la
    // habilidad especial sin gastar energía.
    private readonly System.Collections.Generic.List<(int dir, float time)>
        motionHistory = new System.Collections.Generic.List<(int, float)>();
    private float specialCooldownUntil;
    // Combos: secuencia de botones en menos de 1.2 s. J puño,
    // U patada, CJ = S+J puño bajo, CU = S+U barrida, I poder.
    private readonly System.Collections.Generic.List<(string btn, float time)>
        comboHistory = new System.Collections.Generic.List<(string, float)>();
    private bool comboRunning;
    private bool ultimateRunning;
    // Modo Definitiva estilo KOF 97: P con la barra llena lo
    // activa, el luchador brilla rojo y el rival se da cuenta.
    private float maxModeUntil;
    public bool MaxModeActive => Time.time < maxModeUntil;
    private bool crouchPoseSent;
    private bool crouchWarned;

    FighterController Foe()
    {
        if (opponent == null) return null;
        if (foeTransformCache != opponent)
        {
            foeTransformCache = opponent;
            foeCache = opponent.GetComponent<FighterController>();
        }
        return foeCache;
    }

    bool HasAnimator()
    {
        return animator != null && animator.runtimeAnimatorController != null;
    }

    bool HasTrigger(string name)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return false;
        if (triggerNames == null)
        {
            triggerNames = new HashSet<string>();
            foreach (var p in animator.parameters)
                if (p.type == AnimatorControllerParameterType.Trigger)
                    triggerNames.Add(p.name);
        }
        return triggerNames.Contains(name);
    }

    void Awake()
    {
        input = new FighterInput(isPlayerOne);
        // Si las referencias no quedaron asignadas en el prefab
        // (el setup no las guardó), se resuelven solas en runtime.
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (animator == null) animator = GetComponent<Animator>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (groundCheck == null)
        {
            var gc = transform.Find("GroundCheck");
            if (gc != null) groundCheck = gc;
            else
            {
                var gcGO = new GameObject("GroundCheck");
                gcGO.transform.SetParent(transform);
                gcGO.transform.localPosition = new Vector3(0f, -0.95f, 0f);
                groundCheck = gcGO.transform;
            }
        }
        if (groundLayer == 0) groundLayer = LayerMask.GetMask("Default");
    }

    // Lo llama BattleManager al iniciar el combate. Con freshStart
    // en false (el ganador sigue al siguiente round), conserva su
    // vida y sus medidores y recupera un 25% de vida, como en KOF.
    public void InitFighter(FighterData fighterData, Transform opponentTransform, bool enableTeamSuper, bool freshStart = true)
    {
        data = fighterData;
        opponent = opponentTransform;
        hasTeamSuper = enableTeamSuper;
        if (freshStart)
        {
            currentHealth = data.maxHealth;
            superBars = 0;
            superMeter = 0f;
            assistCharges = 1;
            assistMeter = 0f;
            ashMeter = 0;
        }
        else
        {
            currentHealth = Mathf.Min(data.maxHealth, currentHealth + data.maxHealth / 4);
        }
        isGrounded = true;
        // Por si isPlayerOne cambió en el Inspector después de Awake
        input = new FighterInput(isPlayerOne);
    }

    // Al terminar una pelea entre dos personajes, el ganador y el
    // siguiente rival vuelven a sus posiciones iniciales. Sin esto
    // el ganador se quedaba donde terminó el KO anterior.
    public void ResetForNextRound(Vector3 startPosition, bool faceRight)
    {
        transform.position = startPosition;
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.position = startPosition;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.WakeUp();
        }

        moveInput = 0f;
        rawMoveInput = 0f;
        lastTapDirection = 0;
        isRunning = false;
        aiRunning = false;
        backdashTimer = 0f;
        backdashInvulnTimer = 0f;
        backdashAirborne = false;
        targetMoveVelocityX = 0f;
        currentMoveVelocityX = 0f;
        transform.rotation = Quaternion.identity;
        if (animator != null) animator.speed = 1f;
        hitstunTimer = 0f;
        advanceStrikeActive = false;
        advanceTimer = 0f;
        isAttacking = false;
        isKO = false;
        jumpCount = 0;
        squashY = 1f;
        wasGrounded = true;
        wasBlocking = false;
        aiCooldown = 0.5f;
        aiBlockTimer = 0f;
        aiCrouch = false;
        lastAnimSpeed = -1f;
        lastAnimGrounded = false;
        lastAnimCrouching = false;

        facingRight = faceRight;
        ApplyFacing();
        if (groundCheck != null)
            groundCheck.localPosition = new Vector3(0f, -0.95f, 0f);

        var hitbox = GetComponentInChildren<HitboxManager>(true);
        if (hitbox != null) hitbox.DisableHitbox();

        if (HasAnimator())
        {
            animator.Rebind();
            animator.Update(0f);
        }
    }

    public void PlayKO()
    {
        isKO = true;
        isAttacking = false;
        isRunning = false;
        backdashTimer = 0f;
        backdashInvulnTimer = 0f;
        targetMoveVelocityX = 0f;
        currentMoveVelocityX = 0f;
        transform.rotation = Quaternion.identity;
        if (animator != null) animator.speed = 1f;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (HasAnimator() && HasTrigger("KO")) animator.SetTrigger("KO");
    }

    public void PlayVictory()
    {
        isAttacking = false;
        isRunning = false;
        backdashTimer = 0f;
        targetMoveVelocityX = 0f;
        currentMoveVelocityX = 0f;
        transform.rotation = Quaternion.identity;
        if (animator != null) animator.speed = 1f;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (HasAnimator() && HasTrigger("Victory")) animator.SetTrigger("Victory");
    }

    void Update()
    {
        if (isKO) return;
        // Cuando la pelea terminó, nadie se mueve ni pega más.
        if (battleManager == null) battleManager = FindAnyObjectByType<BattleManager>();
        if (battleManager != null && battleManager.battleOver) return;
        // En pausa o hitstop (timeScale 0) no se registran toques
        // ni ataques: si no, un doble toque en pausa saldría como
        // dash al reanudar.
        if (Time.timeScale == 0f) return;

        if (advanceStrikeActive)
        {
            advanceTimer -= Time.deltaTime;
            if (advanceTimer <= 0f) advanceStrikeActive = false;
        }

        if (backdashTimer > 0f) backdashTimer -= Time.deltaTime;
        if (backdashInvulnTimer > 0f) backdashInvulnTimer -= Time.deltaTime;

        // Aturdido por un golpe: no se mueve ni pega hasta que pasa.
        // La inclinación de correr/caminar vuelve a cero y la
        // animación a su velocidad normal mientras tanto.
        if (hitstunTimer > 0f)
        {
            hitstunTimer -= Time.deltaTime;
            isRunning = false;
            targetMoveVelocityX = 0f;
            if (animator != null)
                animator.speed = Mathf.MoveTowards(animator.speed, 1f, Time.deltaTime * 8f);
            float z = transform.eulerAngles.z;
            if (z > 180f) z -= 360f;
            transform.rotation = Quaternion.Euler(0f, 0f,
                Mathf.LerpAngle(z, 0f, Time.deltaTime * 10f));
            return;
        }

        if (useAI)
        {
            DecideAI();
            rawMoveInput = moveInput;
        }
        else
        {
            // Teclado o mando, lo decide FighterInput: si hay mando, manda el mando.
            rawMoveInput = input.GetMove();
            moveInput = rawMoveInput;
        }

        // El GroundCheck estaba detectando el propio collider del
        // luchador, así que isGrounded siempre era true y el salto
        // se reseteaba cada frame (saltos infinitos). Ahora se
        // ignoran los colliders propios y de los hijos.
        isGrounded = false;
        int hitCount = Physics2D.OverlapCircleNonAlloc(groundCheck.position, groundCheckRadius, groundHits, groundLayer);
        for (int i = 0; i < hitCount; i++)
        {
            var hit = groundHits[i];
            if (hit == null) continue;
            if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;
            isGrounded = true;
            break;
        }
        if (isGrounded)
        {
            jumpCount = 0;
            coyoteTimer = 0.1f;
            if (backdashTimer <= 0f) backdashAirborne = false;
        }
        else coyoteTimer -= Time.deltaTime;
        jumpBufferTimer -= Time.deltaTime;

        // Aterrizaje: el cuerpo se aplasta un momento y vuelve,
        // como en los juegos de pelea con squash & stretch.
        if (!wasGrounded && isGrounded) squashY = 0.8f;
        wasGrounded = isGrounded;
        squashY = Mathf.MoveTowards(squashY, 1f, Time.deltaTime * 4f);

        // Agacharse: S en P1, flecha abajo en P2. El bot se agacha a veces.
        // Durante el dash de esquive no se agacha: está en el saltito.
        bool isCrouching = (useAI ? aiCrouch : input.GetCrouch())
            && isGrounded && !isAttacking && backdashTimer <= 0f;
        if (isCrouching) moveInput = 0f;

        // Doble toque A/D (humano): hacia el rival corre sosteniendo
        // el segundo toque; hacia atrás hace el dash de esquive en
        // vez de cubrirse. Solo de pie en el suelo: un toque en el
        // aire o agachado no cuenta ni se guarda para después.
        if (!useAI && input.GetMoveTapDown(out int tapDirection))
        {
            if (isGrounded && !isCrouching && !isAttacking && backdashTimer <= 0f)
            {
                if (tapDirection == lastTapDirection
                    && Time.time - lastTapTime <= DoubleTapWindow)
                {
                    lastTapDirection = 0;
                    if (tapDirection == DirectionTowardOpponent())
                    {
                        isRunning = true;
                        runDirection = tapDirection;
                    }
                    else
                    {
                        StartBackdash(tapDirection);
                    }
                }
                else
                {
                    lastTapDirection = tapDirection;
                    lastTapTime = Time.time;
                }
            }
            else
            {
                lastTapDirection = 0;
            }
        }

        // Correr se mantiene mientras se sostiene la dirección
        // hacia el rival. Se corta al soltar, agacharse, atacar,
        // salir del suelo o llegar junto al rival (para no
        // empujarlo ni atravesarlo corriendo).
        if (isRunning)
        {
            bool stillHolding = Mathf.Sign(rawMoveInput) == runDirection
                && Mathf.Abs(rawMoveInput) > 0.1f;
            float foeDistance = opponent != null
                ? Mathf.Abs(opponent.position.x - transform.position.x)
                : 99f;
            if (!stillHolding || !isGrounded || isCrouching || isAttacking
                || backdashTimer > 0f || foeDistance < 1.05f
                || runDirection != DirectionTowardOpponent())
                isRunning = false;
        }
        if (backdashTimer > 0f) moveInput = backdashDirection;

        // Velocidad horizontal deseada según el estado. FixedUpdate
        // acelera hacia ella suave, no de golpe.
        if (backdashTimer > 0f)
        {
            targetMoveVelocityX = backdashDirection * backdashSpeed;
        }
        else if (isAttacking || isCrouching)
        {
            targetMoveVelocityX = 0f;
        }
        else if (!isGrounded)
        {
            // En el aire se conserva el impulso (si venía corriendo,
            // FixedUpdate lo baja suave) y se puede corregir un poco.
            // Tras el dash, en cambio, no se sigue volando hacia atrás.
            targetMoveVelocityX = backdashAirborne
                ? 0f
                : Mathf.Sign(rawMoveInput) * 4.6f
                    * Mathf.Min(1f, Mathf.Abs(rawMoveInput));
            if (Mathf.Abs(rawMoveInput) < 0.1f) targetMoveVelocityX = 0f;
        }
        else if (Mathf.Abs(moveInput) > 0.1f)
        {
            int moveDirection = moveInput > 0f ? 1 : -1;
            bool towardFoe = moveDirection == DirectionTowardOpponent();
            float speed = (isRunning || aiRunning)
                ? runSpeed
                : towardFoe ? walkForwardSpeed : walkBackSpeed;
            targetMoveVelocityX = moveDirection * speed
                * Mathf.Min(1f, Mathf.Abs(moveInput));
        }
        else
        {
            targetMoveVelocityX = 0f;
        }

        // Bloqueo: si el rival está pegando y se sostiene hacia
        // atrás, se ve la pose de bloqueo. También vale agachado:
        // S + atrás cubre aunque moveInput ya se puso en 0 para
        // que el personaje no camine mientras está agachado.
        var foe = Foe();
        bool holdingBack = IsHoldingBack(opponent);
        bool showBlock = holdingBack && foe != null && foe.IsAttacking;
        if (showBlock && !wasBlocking && HasAnimator() && HasTrigger("Block"))
            animator.SetTrigger("Block");
        wasBlocking = showBlock;

        // Agacharse se tiene que ver: no hay clip de agacharse,
        // así que se baja la altura del personaje mientras se agacha.
        // El GroundCheck se baja en local para seguir tocando el
        // suelo con la escala reducida y que no parpadee.
        // Peso en movimiento: la zancada se prueba corriendo, no en
        // una pose. Al caminar/correr el cuerpo sube y baja con
        // cada paso y se inclina hacia donde va (más al correr),
        // sincronizado con la distancia recorrida para que el pie
        // apoyado no patine sobre el suelo.
        bool locomoting = isGrounded && !isAttacking && !isCrouching
            && Mathf.Abs(currentMoveVelocityX) > 0.4f;
        if (locomoting)
        {
            float strideCycle = (isRunning || aiRunning) ? 2.1f : 1.5f;
            locomotionPhase += Mathf.Abs(currentMoveVelocityX)
                * Time.deltaTime / strideCycle * Mathf.PI * 2f;
        }
        float bob = locomoting
            ? Mathf.Sin(locomotionPhase) * ((isRunning || aiRunning) ? 0.035f : 0.02f)
            : 0f;
        float leanDegrees = 0f;
        if (backdashTimer > 0f) leanDegrees = 6f;
        else if (locomoting && (isRunning || aiRunning)) leanDegrees = 7f;
        else if (locomoting) leanDegrees = 2.5f;
        int leanDirection = backdashTimer > 0f
            ? backdashDirection
            : currentMoveVelocityX > 0f ? 1 : -1;
        float currentZ = transform.eulerAngles.z;
        if (currentZ > 180f) currentZ -= 360f;
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(
            currentZ, -leanDirection * leanDegrees, Time.deltaTime * 12f));

        var sc = transform.localScale;
        // Agacharse ya no aplasta la imagen: la pose viene dibujada
        // en la hoja Crouch. Solo queda el squash de aterrizaje.
        float targetY = squashY * (1f + bob);
        if (Mathf.Abs(sc.y - targetY) > 0.002f)
            transform.localScale = new Vector3(sc.x, targetY, sc.z);
        if (groundCheck != null)
            groundCheck.localPosition = new Vector3(0f, -0.95f, 0f);

        AutoFace();

        // Aura roja pulsante del Modo Definitiva, para que el
        // rival vea que viene el combo fuerte.
        if (spriteRenderer != null)
        {
            spriteRenderer.color = MaxModeActive
                ? Color.Lerp(Color.white, new Color(1f, 0.35f, 0.3f),
                    0.5f + 0.5f * Mathf.Sin(Time.time * 14f))
                : Color.white;
        }

        if (HasAnimator())
        {
            // Solo se escriben los parámetros cuando cambian:
            // escribirlos cada frame pesa en el CPU.
            float speed = backdashTimer > 0f ? 1f
                : (isRunning || aiRunning) ? 2f
                : Mathf.Round(Mathf.Abs(moveInput) * 100f) / 100f;
            // El clip de caminata (6 frames) se reproduce al ritmo
            // de la zancada real: caminando un poco más rápido que
            // su fps base y corriendo al doble, para que los pies
            // acompañen el avance en vez de patinar. Fuera de la
            // locomoción vuelve a 1 y no acelera ataques ni golpes.
            float targetAnimSpeed = 1f;
            if (isGrounded && !isAttacking && !isCrouching
                && Mathf.Abs(moveInput) > 0.1f)
                targetAnimSpeed = (isRunning || aiRunning) ? 2.15f : 1.35f;
            animator.speed = Mathf.MoveTowards(
                animator.speed, targetAnimSpeed, Time.deltaTime * 8f);
            if (speed != lastAnimSpeed)
            {
                animator.SetFloat("Speed", speed);
                lastAnimSpeed = speed;
            }
            if (isGrounded != lastAnimGrounded)
            {
                animator.SetBool("IsGrounded", isGrounded);
                lastAnimGrounded = isGrounded;
            }
            if (isCrouching != lastAnimCrouching)
            {
                animator.SetBool("IsCrouching", isCrouching);
                lastAnimCrouching = isCrouching;
            }
            // Respaldo directo: si el controlador no trae la
            // transición a Crouch (Setup viejo), se entra al estado
            // a mano para que S siempre agache de verdad.
            var animState = animator.GetCurrentAnimatorStateInfo(0);
            bool hasCrouch = animator.HasState(
                0, Animator.StringToHash("Crouch"));
            if (isCrouching && !crouchPoseSent
                && !animState.IsName("Crouch")
                && !animState.IsName("CrouchAttack")
                && !animState.IsName("CrouchKick"))
            {
                if (hasCrouch)
                {
                    // Una sola vez por presionada: repetir CrossFade
                    // cada frame reinicia la transición y nunca llega.
                    animator.CrossFade("Crouch", 0.05f);
                    crouchPoseSent = true;
                }
                else if (!crouchWarned)
                {
                    crouchWarned = true;
                    Debug.LogWarning("[Liga] Sin estado Crouch: extrae "
                        + "el zip en Assets/_Project y corre Setup "
                        + "Animaciones sin Play.");
                }
            }
            if (!isCrouching)
            {
                crouchPoseSent = false;
                if (animState.IsName("Crouch")
                    && !animator.IsInTransition(0)
                    && animator.HasState(0, Animator.StringToHash("Idle")))
                    animator.CrossFade("Idle", 0.05f);
            }
        }

        // Humano: salto, puño, patada, súper y asistencia.
        // Durante el dash de esquive no se puede actuar: es la
        // recuperación del esquive, como en KOF.
        if (!useAI && backdashTimer <= 0f)
        {
            // Salto fluido: GroundCheck manda. El primer salto solo
            // sale en el suelo (con 0.1 s de gracia al salir de una
            // orilla), el segundo es el doble salto y no hay tercero
            // en el aire. Si aprietas W justo antes de caer, el
            // salto se guarda 0.12 s y sale al tocar el suelo.
            if (input.GetJumpDown()) jumpBufferTimer = 0.12f;
            if (jumpBufferTimer > 0f && !isAttacking && !isCrouching
                && ((jumpCount == 0 && (isGrounded || coyoteTimer > 0f))
                    || (jumpCount == 1 && !isGrounded)))
            {
                jumpBufferTimer = 0f;
                Jump();
            }

            if (input.GetLightDown())
            {
                RecordComboInput(isCrouching ? "CJ" : "J");
                if (!isAttacking) LightAttack();
            }

            // Patada (U): más daño y más alcance que el puño, y vale
            // de pie, agachado y en el aire, igual que el puño.
            if (input.GetKickDown())
            {
                RecordComboInput(isCrouching ? "CU" : "U");
                if (!isAttacking) KickAttack();
            }

            // Habilidad (I): ya no es Advance Strike inservible.
            // I sola lanza el poder elemental sin gastar energía;
            // con movimiento de palanca D-S-A o A-S-D antes, sale
            // la versión fuerte. Tampoco gasta energía.
            RecordMotionInput();
            if (input.GetAdvanceDown())
            {
                RecordComboInput("I");
                if (!isAttacking) TrySpecialAbility(HasMotionInput());
            }

            // K: activar apoyo. Con 3 barras de súper se gana una
            // carga de asistencia para usar con L.
            if (input.GetActivateAssistDown())
            {
                TryActivateAssist();
            }

            // P es el activador estilo KOF 97: con la barra llena
            // enciende el Modo Definitiva. Ya encendido, la
            // definitiva sale con palanca D-S-A + I.
            if (input.GetSuperDown())
            {
                // P al final del combo de definitiva: si la barra
                // está llena y la secuencia viene hecha, sale la
                // animación de definitiva estilo KOF XV. P sola
                // con barra llena activa el Modo Definitiva.
                RecordComboInput("P");
                if (!ultimateRunning && superBars >= 3 && HasUltimateCombo())
                    StartCoroutine(UltimateCinematicCoroutine());
                else
                    ActivateMaxMode();
            }

            // Asistencia (L): nadie la llamaba, por eso no hacía nada.
            if (input.GetAssistDown())
            {
                if (battleManager == null) battleManager = FindAnyObjectByType<BattleManager>();
                if (battleManager != null) battleManager.CallAssist();
            }
        }
    }

    // El bot (P2): se acerca, pega cuando está cerca, salta a
    // veces, se agacha a veces y se cubre si el rival está pegando.
    void DecideAI()
    {
        aiRunning = false;
        if (opponent == null || isAttacking) { moveInput = 0f; return; }

        float dist = Mathf.Abs(opponent.position.x - transform.position.x);
        var foe = Foe();
        bool foeAttacking = foe != null && foe.IsAttacking;

        aiCooldown -= Time.deltaTime;
        aiBlockTimer -= Time.deltaTime;

        // Defenderse: si el rival pega cerca, cubrirse un rato, y a
        // veces responder con Advance Strike.
        if (foeAttacking && dist < 2.2f && aiBlockTimer <= 0f && Random.value < 0.5f)
        {
            aiBlockTimer = 0.5f;
            if (Random.value < 0.3f) TryAdvanceStrike();
        }

        // El bot también usa el poder y activa el apoyo cuando
        // tiene las 3 barras llenas.
        if (aiCooldown <= 0f && superBars >= 3)
        {
            if (hasTeamSuper && Random.value < 0.5f) TryTeamSuper();
            else if (assistCharges < 3) TryActivateAssist();
        }

        if (aiBlockTimer > 0f)
        {
            // Hacia atrás = bloquear.
            moveInput = facingRight ? -1f : 1f;
            aiCrouch = false;
            return;
        }

        aiCrouch = false;
        if (dist > 1.6f)
        {
            moveInput = opponent.position.x > transform.position.x ? 1f : -1f;
            // De lejos el bot corre hacia el jugador, igual que el
            // doble toque del humano; de cerca camina.
            aiRunning = dist > 3.4f && isGrounded;
            if (dist > 4f && isGrounded && Random.value < 0.01f && jumpCount < MaxJumps)
                Jump();
        }
        else
        {
            moveInput = 0f;
            if (aiCooldown <= 0f)
            {
                aiCooldown = Random.Range(0.7f, 1.4f);
                // A veces agachado, a veces en el aire, a veces de pie.
                if (Random.value < 0.2f && isGrounded)
                {
                    aiCrouch = true;
                    if (Random.value < 0.5f) LightAttack(); else KickAttack();
                    aiCrouch = false;
                }
                else if (Random.value < 0.15f && jumpCount < MaxJumps)
                {
                    Jump();
                    LightAttack();
                }
                else if (Random.value < 0.5f)
                {
                    LightAttack();
                }
                else
                {
                    KickAttack();
                }
            }
        }
    }

    void FixedUpdate()
    {
        if (rb == null) return;
        // Movimiento horizontal con Rigidbody2D. Ya no se pone la
        // velocidad de golpe: se acelera/frena hacia la deseada
        // para que caminar y correr tengan peso. El dash entra
        // directo, y aturdido o atacando se conserva el empuje
        // (knockback / paso de la patada) decayendo suave, en vez
        // de borrarlo al siguiente frame de física.
        if (isKO || (battleManager != null && battleManager.battleOver))
        {
            currentMoveVelocityX = 0f;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }
        else if (backdashTimer > 0f)
        {
            currentMoveVelocityX = backdashDirection * backdashSpeed;
            rb.linearVelocity = new Vector2(currentMoveVelocityX, rb.linearVelocity.y);
        }
        else if (hitstunTimer > 0f || isAttacking)
        {
            currentMoveVelocityX = Mathf.MoveTowards(
                rb.linearVelocity.x, 0f, 12f * Time.fixedDeltaTime);
            rb.linearVelocity = new Vector2(currentMoveVelocityX, rb.linearVelocity.y);
        }
        else
        {
            float accel = !isGrounded ? 14f
                : targetMoveVelocityX == 0f ? 38f : 30f;
            currentMoveVelocityX = Mathf.MoveTowards(
                currentMoveVelocityX, targetMoveVelocityX,
                accel * Time.fixedDeltaTime);
            rb.linearVelocity = new Vector2(currentMoveVelocityX, rb.linearVelocity.y);
        }

        // Límite del escenario: la cámara, con 1.2 de margen a
        // cada lado, así ninguno se sale de la pantalla y los dos
        // siempre están visibles.
        float minX = stageMinX, maxX = stageMaxX;
        var cam = Camera.main;
        if (cam != null && cam.orthographic)
        {
            float halfW = cam.orthographicSize * cam.aspect;
            minX = -halfW + 1.2f;
            maxX = halfW - 1.2f;
        }
        Vector2 clampedPos = rb.position;
        clampedPos.x = Mathf.Clamp(clampedPos.x, minX, maxX);
        rb.position = clampedPos;
    }

    void Jump()
    {
        // Saltar corta la carrera (el impulso se conserva en el
        // aire y baja suave) y el doble toque no aplica en el aire.
        isRunning = false;
        lastTapDirection = 0;
        jumpCount++;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        // Al saltar el cuerpo se estira un poco.
        squashY = 1.12f;
        if (HasAnimator() && HasTrigger("Jump")) animator.SetTrigger("Jump");
    }

    void LightAttack()
    {
        // Puño: vale de pie, agachado y en el aire.
        StartAttack(20 + data.fuerza * 4, 0.25f, new Vector3(0.8f, IsCrouchingNow() ? -0.2f : 0.2f, 0f), "LightAttack");
    }

    void KickAttack()
    {
        // Patada: más daño y más alcance que el puño, también
        // vale de pie, agachado y en el aire.
        StartAttack(30 + data.fuerza * 5, 0.3f, new Vector3(1.0f, IsCrouchingNow() ? -0.2f : 0.2f, 0f), "Kick");
    }

    bool IsCrouchingNow()
    {
        if (useAI) return aiCrouch && isGrounded;
        return input != null && input.GetCrouch() && isGrounded;
    }

    // ¿Está sosteniendo hacia atrás para cubrirse? Se lee la
    // dirección cruda, no moveInput, porque al agacharse con S
    // moveInput se pone en 0 y antes eso hacía que S + atrás no
    // bloqueara y el golpe entrara completo.
    bool IsHoldingBack(Transform attacker = null)
    {
        // Corriendo o en el dash de esquive no se cubre: el doble
        // toque hacia atrás esquiva en lugar de cubrirse. Sostener
        // hacia atrás una sola vez sigue bloqueando como siempre.
        if (!isGrounded || isAttacking || hitstunTimer > 0f
            || isRunning || backdashTimer > 0f) return false;

        float heldDirection = useAI
            ? moveInput
            : input != null ? input.GetMove() : rawMoveInput;
        if (Mathf.Abs(heldDirection) < 0.1f) return false;

        // Atrás es alejarse de quien pega, no solo lo contrario
        // de hacia dónde mira el sprite.
        if (attacker != null)
        {
            float attackerSide = attacker.position.x - transform.position.x;
            if (Mathf.Abs(attackerSide) > 0.01f)
                return heldDirection * attackerSide < 0f;
        }

        return facingRight ? heldDirection < 0f : heldDirection > 0f;
    }

    void StartAttack(int damage, float duration, Vector3 hitboxPos, string trigger)
    {
        isAttacking = true;
        isRunning = false;
        aiRunning = false;
        // La patada se tiene que VER como patada: la pierna sale
        // extendida y el luchador da un paso hacia adelante, como
        // en KOF 2002. El puño no hace esto.
        if (trigger == "Kick")
        {
            // La patada da un paso hacia adelante, como en KOF 2002.
            // La pierna y el pie vienen de la hoja de patada del
            // sprite sheet (clip Kick), no de una forma procedural.
            if (isGrounded && rb != null)
                rb.linearVelocity = new Vector2((facingRight ? 1f : -1f) * 2.5f, rb.linearVelocity.y);
        }
        // Animación según el estado: en el aire, agachado o de pie.
        // Si el controller no tiene ese trigger, cae al de pie.
        string stateTrigger = trigger;
        if (!isGrounded) stateTrigger = trigger == "Kick" ? "AirKick" : "AirAttack";
        else if (IsCrouchingNow()) stateTrigger = trigger == "Kick" ? "CrouchKick" : "CrouchAttack";
        if (HasAnimator() && HasTrigger(stateTrigger)) animator.SetTrigger(stateTrigger);
        else if (HasAnimator() && HasTrigger(trigger)) animator.SetTrigger(trigger);
        else if (HasAnimator() && HasTrigger("LightAttack")) animator.SetTrigger("LightAttack");
        // El ataque hace daño aunque no haya animación: se enciende
        // la hitbox y se apaga. Sin esto, J no hacía nada.
        StartCoroutine(AttackCoroutine(damage, duration, hitboxPos, trigger == "Kick"));
    }

    IEnumerator AttackCoroutine(int damage, float duration, Vector3 hitboxPos, bool isKick)
    {
        var hitboxGO = GetComponentInChildren<HitboxManager>();
        if (hitboxGO != null)
        {
            // Con Flip X la escala ya no voltea a los hijos: la
            // hitbox se pone hacia donde mira el luchador a mano.
            hitboxGO.transform.localPosition = new Vector3(
                Mathf.Abs(hitboxPos.x) * (facingRight ? 1f : -1f),
                hitboxPos.y, hitboxPos.z);
            var col = hitboxGO.GetComponent<BoxCollider2D>();
            if (col != null) col.size = new Vector2(1.4f, 0.8f);
            hitboxGO.EnableHitbox(damage, isKick);
        }
        yield return new WaitForSeconds(duration);
        if (hitboxGO != null) hitboxGO.DisableHitbox();
        isAttacking = false;
    }

    // Dirección hacia el rival: 1 si está a la derecha, -1 si no.
    int DirectionTowardOpponent()
    {
        if (opponent != null)
            return opponent.position.x >= transform.position.x ? 1 : -1;
        return facingRight ? 1 : -1;
    }

    // Dash de esquive: pequeño salto hacia atrás con unos
    // instantes de invulnerabilidad al inicio, como el backdash
    // de KOF. No cubre: si el golpe llega después de esos
    // instantes y todavía alcanza, sí pega.
    void StartBackdash(int direction)
    {
        isRunning = false;
        backdashDirection = direction;
        backdashTimer = BackdashDuration;
        backdashInvulnTimer = BackdashInvulnTime;
        backdashAirborne = true;
        currentMoveVelocityX = direction * backdashSpeed;
        if (rb != null)
            rb.linearVelocity = new Vector2(currentMoveVelocityX, 5.2f);
        squashY = 1.08f;
        if (HasAnimator() && HasTrigger("Jump")) animator.SetTrigger("Jump");
    }

    // Gira automáticamente hacia el oponente, estilo KOF, con
    // Flip X del Sprite Renderer: voltear con escala negativa
    // también volteaba hitbox, GroundCheck y la inclinación al
    // correr, y eso se veía tieso. Solo en el suelo y sin atacar,
    // con una zona muerta chica para que no parpadee al cruzarse.
    void AutoFace()
    {
        if (opponent == null || isAttacking || !isGrounded) return;
        float dx = opponent.position.x - transform.position.x;
        if (Mathf.Abs(dx) < 0.05f) return;
        bool shouldFaceRight = dx > 0f;
        if (shouldFaceRight != facingRight)
        {
            facingRight = shouldFaceRight;
            ApplyFacing();
        }
    }

    void ApplyFacing()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
            spriteRenderer.flipX = !facingRight;
        var scale = transform.localScale;
        float scaleX = Mathf.Abs(scale.x) > 0.01f ? Mathf.Abs(scale.x) : 1f;
        transform.localScale = new Vector3(scaleX, scale.y, scale.z);
    }



    static readonly (string[] seq, string name, int hits, int damage)[] Combos =
    {
        (new[] { "J", "U", "CJ" }, "Ceniza Triple", 3, 45),
        (new[] { "J", "J", "U" }, "Remate de Ceniza", 3, 50),
        (new[] { "J", "J", "J" }, "Triple Puño", 3, 38),
        (new[] { "U", "U", "J" }, "Patada Giratoria", 3, 48),
        (new[] { "CU", "J" }, "Barrida y Puño", 2, 42),
        (new[] { "CJ", "CU" }, "Bajo Doble", 2, 40),
        (new[] { "J", "I" }, "Puño y Poder", 2, 55),
        (new[] { "U", "I" }, "Patada y Poder", 2, 60),
    };


    System.Collections.IEnumerator ClearKoTextLater()
    {
        yield return new WaitForSeconds(1.4f);
        var hud = FindAnyObjectByType<BattleHUD>();
        if (hud != null) hud.ShowKO("");
    }

    // Combo firma de cada personaje, solo con la definitiva
    // activada. Secuencia, nombre, golpes y daño por golpe.
    static readonly System.Collections.Generic.Dictionary<string,
        (string[] seq, string name, int hits, int damage)> SignatureCombos =
        new System.Collections.Generic.Dictionary<string,
            (string[], string, int, int)>
    {
        { "Kael",   (new[] { "J", "J", "J", "U" }, "Puños de Brasa", 5, 42) },
        { "Mira",   (new[] { "U", "J", "U", "J" }, "Danza Violeta", 5, 40) },
        { "Ren",    (new[] { "U", "U", "CU" }, "Martillo de Tierra", 3, 70) },
        { "Yuna",   (new[] { "CJ", "J", "I" }, "Raíces del Bosque", 4, 44) },
        { "Dante",  (new[] { "J", "I", "J" }, "Mordida Carmesí", 4, 46) },
        { "Sombra", (new[] { "CJ", "CJ", "U" }, "Garras de Sombra", 5, 40) },
        { "Luna",   (new[] { "U", "CJ", "I" }, "Eclipse Lunar", 4, 48) },
        { "Brax",   (new[] { "U", "U", "U" }, "Embiste del Minotauro", 3, 72) },
        { "Nia",    (new[] { "J", "U", "J", "U" }, "Tormenta Kitsune", 6, 36) },
        { "Kuro",   (new[] { "J", "CJ", "U" }, "Corte del Demonio", 4, 50) },
        { "Aria",   (new[] { "I", "J", "I" }, "Canto de Sirena", 4, 46) },
        { "Volkan", (new[] { "U", "CU", "U" }, "Erupción", 3, 68) },
        { "Ivy",    (new[] { "CJ", "U", "CJ" }, "Látigo de Enredadera", 5, 38) },
        { "Rex",    (new[] { "J", "U", "U" }, "Furia Bestial", 4, 52) },
        { "Saya",   (new[] { "CJ", "I", "J" }, "Ventisca Kitsune", 5, 40) },
        { "Orion",  (new[] { "I", "U", "I" }, "Juicio Celestial", 4, 50) },
        { "Vera",   (new[] { "U", "J", "CU" }, "Prensa de Acero", 3, 66) },
        { "Ash",    (new[] { "J", "J", "CJ" }, "Ceniza Viviente", 5, 42) },
        { "Ember",  (new[] { "J", "I", "U" }, "Chispa Diablilla", 5, 40) },
        { "Titan",  (new[] { "U", "CU", "CU" }, "Terremoto", 3, 74) },
    };

    void RecordComboInput(string btn)
    {
        comboHistory.Add((btn, Time.time));
        comboHistory.RemoveAll(m => Time.time - m.time > 1.2f);
        if (comboRunning) return;
        // Combo firma: ya activada la definitiva, cada personaje
        // tiene su propia secuencia de golpes.
        if (MaxModeActive && data != null
            && SignatureCombos.TryGetValue(data.fighterId, out var sig)
            && comboHistory.Count >= sig.seq.Length)
        {
            bool sigMatch = true;
            for (int i = 0; i < sig.seq.Length; i++)
                if (comboHistory[comboHistory.Count - sig.seq.Length + i].btn
                    != sig.seq[i]) sigMatch = false;
            if (sigMatch)
            {
                comboHistory.Clear();
                var hud = FindAnyObjectByType<BattleHUD>();
                if (hud != null) hud.ShowKO(sig.name);
                StartCoroutine(ComboCoroutine(sig.name, sig.hits, sig.damage));
                StartCoroutine(ClearKoTextLater());
                return;
            }
        }
        foreach (var combo in Combos)
        {
            int n = combo.seq.Length;
            if (comboHistory.Count < n) continue;
            bool match = true;
            for (int i = 0; i < n; i++)
                if (comboHistory[comboHistory.Count - n + i].btn != combo.seq[i])
                    match = false;
            if (!match) continue;
            comboHistory.Clear();
            StartCoroutine(ComboCoroutine(combo.name, combo.hits, combo.damage));
            return;
        }
    }

    // Remate del combo: varios golpes seguidos si el rival está
    // cerca, el último empuja. Sin costo de energía.
    System.Collections.IEnumerator ComboCoroutine(string comboName, int hits, int damage)
    {
        comboRunning = true;
        yield return new WaitForSeconds(0.22f);
        var foe = Foe();
        if (foe != null && isGrounded
            && Mathf.Abs(foe.transform.position.x - transform.position.x) < 2.4f)
        {
            Debug.Log($"{data.displayName}: combo {comboName} x{hits}");
            for (int i = 0; i < hits; i++)
            {
                if (foe == null || foe.currentHealth <= 0) break;
                string trig = i % 2 == 0 ? "LightAttack" : "Kick";
                if (HasAnimator() && HasTrigger(trig)) animator.SetTrigger(trig);
                int comboDamage = damage
                    + (data != null ? data.fuerza * 2 : 0);
                if (MaxModeActive) comboDamage = Mathf.RoundToInt(comboDamage * 1.5f);
                var result = foe.TakeDamage(comboDamage, transform);
                if (result == HitResult.Hit)
                {
                    FighterSounds.PlayPunchHit();
                    AddSuperMeter(0.25f);
                }
                else if (result == HitResult.Blocked) FighterSounds.PlayBlock();
                if (i == hits - 1 && foe.rb != null)
                    foe.rb.linearVelocity = new Vector2(
                        (facingRight ? 1f : -1f) * 6f, 4f);
                yield return new WaitForSeconds(0.16f);
            }
        }
        comboRunning = false;
    }


    // Combo de definitiva: J-J-U-I y P para cerrar. La barra
    // llena avisa que viene; al presionar P se pone rojo y sale
    // la animación de que te agarró la definitiva, como KOF XV.
    bool HasUltimateCombo()
    {
        string[] seq = { "J", "J", "U", "I", "P" };
        if (comboHistory.Count < seq.Length) return false;
        for (int i = 0; i < seq.Length; i++)
            if (comboHistory[comboHistory.Count - seq.Length + i].btn != seq[i])
                return false;
        return true;
    }

    System.Collections.IEnumerator UltimateCinematicCoroutine()
    {
        ultimateRunning = true;
        comboHistory.Clear();
        superBars = 0;
        superMeter = 0f;
        maxModeUntil = Time.time + 3f;
        var foe = Foe();
        var hud = FindAnyObjectByType<BattleHUD>();
        FighterSounds.PlayShout(data, 0.9f);
        if (hud != null) hud.ShowKO("¡DEFINITIVA!");
        var bm = FindAnyObjectByType<BattleManager>();
        if (bm != null) bm.HitStop(0.45f);
        yield return new WaitForSeconds(0.7f);
        if (hud != null) hud.ShowKO(data.displayName + " - ¡TE AGARRÓ!");
        if (foe != null)
        {
            int total = Mathf.RoundToInt(foe.data.maxHealth * 0.65f);
            int hits = 6;
            for (int i = 0; i < hits; i++)
            {
                if (foe.currentHealth <= 0) break;
                string trig = i % 2 == 0 ? "LightAttack" : "Kick";
                if (HasAnimator() && HasTrigger(trig)) animator.SetTrigger(trig);
                FighterSounds.PlayElementPower(
                    data != null ? data.element : null, 0.6f, 0.8f + i * 0.08f);
                foe.TakeDamage(total / hits, transform, true);
                yield return new WaitForSeconds(0.22f);
            }
            if (foe.rb != null)
                foe.rb.linearVelocity = new Vector2(
                    (facingRight ? 1f : -1f) * 10f, 8f);
        }
        yield return new WaitForSeconds(0.6f);
        if (hud != null) hud.ShowKO("");
        maxModeUntil = 0f;
        ultimateRunning = false;
        Debug.Log($"{data.displayName}: DEFINITIVA cinematica.");
    }

    void RecordMotionInput()
    {
        int dir = 0;
        if (Input.GetKeyDown(KeyCode.S)) dir = 2;
        else if (Input.GetKeyDown(KeyCode.D)) dir = facingRight ? 1 : 3;
        else if (Input.GetKeyDown(KeyCode.A)) dir = facingRight ? 3 : 1;
        if (dir == 0) return;
        motionHistory.Add((dir, Time.time));
        motionHistory.RemoveAll(m => Time.time - m.time > 0.8f);
        if (motionHistory.Count > 6)
            motionHistory.RemoveRange(0, motionHistory.Count - 6);
    }

    bool HasMotionInput()
    {
        // Adelante, abajo, atrás o al revés, en menos de 0.8 s.
        for (int i = 0; i + 2 < motionHistory.Count; i++)
        {
            int a = motionHistory[i].dir;
            int b = motionHistory[i + 1].dir;
            int c = motionHistory[i + 2].dir;
            if (b == 2 && ((a == 1 && c == 3) || (a == 3 && c == 1)))
                return true;
        }
        return false;
    }

    // Habilidad elemental sin costo de energía. La versión con
    // palanca pega más fuerte y viaja más rápido.
    public void TrySpecialAbility(bool motionVersion)
    {
        if (MaxModeActive && motionVersion)
        {
            TryUltimate(true);
            return;
        }
        if (isAttacking || Time.time < specialCooldownUntil) return;
        specialCooldownUntil = Time.time + 1.5f;
        motionHistory.Clear();
        isRunning = false;
        if (HasAnimator() && HasTrigger("AssistAttack"))
            animator.SetTrigger("AssistAttack");
        FighterSounds.PlayElementPower(data != null ? data.element : null);
        StartCoroutine(SpecialProjectileCoroutine(motionVersion));
        Debug.Log($"{data.displayName} usa su habilidad"
            + (motionVersion ? " con palanca" : "") + ", sin energía.");
    }

    System.Collections.IEnumerator SpecialProjectileCoroutine(bool motionVersion)
    {
        isAttacking = true;
        yield return new WaitForSeconds(0.18f);
        var foe = Foe();
        if (foe != null)
        {
            var go = new GameObject("SpecialPower");
            float dir = facingRight ? 1f : -1f;
            go.transform.position = transform.position
                + new Vector3(dir * 0.8f, 0.2f, 0f);
            go.transform.localScale = Vector3.one * (motionVersion ? 0.7f : 0.5f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpecialPowerSprite();
            sr.color = data != null ? data.elementColor : Color.white;
            sr.sortingOrder = 5;
            var proj = go.AddComponent<AssistProjectile>();
            proj.target = foe;
            proj.attacker = transform;
            proj.element = data != null ? data.element : null;
            proj.damage = (motionVersion ? 110 : 70)
                + (data != null ? data.tecnica * 3 : 0);
            proj.speed = motionVersion ? 15f : 11f;
        }
        yield return new WaitForSeconds(0.25f);
        isAttacking = false;
    }

    private static Sprite specialPowerSprite;
    static Sprite SpecialPowerSprite()
    {
        if (specialPowerSprite != null) return specialPowerSprite;
        var tex = new Texture2D(32, 32);
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(16, 16));
                tex.SetPixel(x, y, d < 13f
                    ? new Color(1f, 1f, 1f, Mathf.Clamp01((13f - d) / 5f))
                    : Color.clear);
            }
        tex.Apply();
        specialPowerSprite = Sprite.Create(tex, new Rect(0, 0, 32, 32),
            new Vector2(0.5f, 0.5f), 32f);
        return specialPowerSprite;
    }

    // Advance Strike (KOF XV): cuesta media barra de súper, absorbe
    // ataques y lanzamientos 0.5s y, si absorbe un golpe, contraataca
    // derribando al rival y recupera la media barra gastada.
    public void TryAdvanceStrike()
    {
        if (advanceStrikeActive || isAttacking || !isGrounded) return;
        if (!SpendSuperMeter(0.5f))
        {
            Debug.Log("Advance Strike necesita media barra de súper. Pega para llenarla.");
            return;
        }
        advanceStrikeActive = true;
        advanceTimer = 0.5f;
        isRunning = false;
        if (HasAnimator() && HasTrigger("Block")) animator.SetTrigger("Block");
    }

    public bool SpendSuperMeter(float amount)
    {
        float total = superBars + superMeter;
        if (total < amount) return false;
        total -= amount;
        superBars = Mathf.FloorToInt(total);
        superMeter = total - superBars;
        return true;
    }

    // K activa el apoyo: con 3 barras de súper llenas, esas barras
    // se convierten en una carga de asistencia para usar con L.
    // El poder (Súper de Equipo) ya no va en K, va en P.
    public void TryActivateAssist()
    {
        // El último personaje no tiene compañero de apoyo, así que
        // K no debe gastar las 3 barras en una carga inutilizable.
        if (!useAI)
        {
            if (battleManager == null) battleManager = FindAnyObjectByType<BattleManager>();
            if (battleManager != null && !battleManager.HasNextAssist())
            {
                Debug.Log("Eres el último personaje: ya no tienes compañero de apoyo.");
                return;
            }
        }

        if (assistCharges >= 3)
        {
            Debug.Log("Ya tienes 3 asistencias guardadas.");
            return;
        }
        if (superBars < 3)
        {
            Debug.Log($"Para activar el apoyo necesitas 3 barras de súper (tienes {superBars}/3). Pega para llenarlas.");
            return;
        }
        SpendSuperMeter(3f);
        assistCharges++;
        Debug.Log($"{data.displayName} activó el apoyo: {assistCharges}/3. Pulsa L para usarlo.");
    }



    // Activador estilo KOF 97: P con la barra llena enciende el
    // Modo Definitiva 12 segundos. El rival se da cuenta: el bot
    // se cubre o retrocede al verlo, como un jugador real.
    public void ActivateMaxMode()
    {
        if (MaxModeActive) return;
        if (superBars < 3)
        {
            Debug.Log($"Modo Definitiva: llena la barra pegando ({superBars}/3) y aprieta P.");
            return;
        }
        superBars = 0;
        superMeter = 0f;
        maxModeUntil = Time.time + 12f;
        FighterSounds.PlayShout(data, 0.8f);
        FighterSounds.PlayElementPower(data != null ? data.element : null);
        var bm = FindAnyObjectByType<BattleManager>();
        if (bm != null) bm.HitStop(0.25f);
        var foe = Foe();
        if (foe != null) foe.NoticeMaxMode();
        Debug.Log($"{data.displayName} activa MODO DEFINITIVA. "
            + "Combos mas fuertes; D-S-A + I para la definitiva.");
    }

    // El rival noto el Modo Definitiva: se cubre un rato.
    public void NoticeMaxMode()
    {
        if (!useAI) return;
        aiBlockTimer = 1.2f;
        aiCooldown = Mathf.Max(aiCooldown, 0.8f);
    }

    // Definitiva: barra llena (3) + palanca + P. Baja poco menos
    // de la mitad de la vida, no toda, para que no esté rota.
    public void TryUltimate(bool motionDone)
    {
        if (isAttacking) return;
        if (!MaxModeActive && superBars < 3)
        {
            Debug.Log($"Definitiva: llena la barra, aprieta P y luego D-S-A + I.");
            return;
        }
        if (!motionDone)
        {
            Debug.Log("Definitiva lista: haz D-S-A y luego P.");
            return;
        }
        superBars = 0;
        superMeter = 0f;
        maxModeUntil = 0f;
        motionHistory.Clear();
        isRunning = false;
        FighterSounds.PlayShout(data, 0.7f);
        FighterSounds.PlayElementPower(data != null ? data.element : null);
        if (HasAnimator() && HasTrigger("TeamSuper"))
            animator.SetTrigger("TeamSuper");
        var bm = FindAnyObjectByType<BattleManager>();
        if (bm != null) bm.HitStop(0.35f);
        var foe = Foe();
        if (foe != null)
        {
            int dmg = Mathf.RoundToInt(foe.data.maxHealth * 0.65f);
            if (foe.TakeDamage(dmg, transform, true) == HitResult.Blocked)
                FighterSounds.PlayBlock();
            if (foe.rb != null)
                foe.rb.linearVelocity = new Vector2(
                    (facingRight ? 1f : -1f) * 9f, 7f);
        }
        Debug.Log($"{data.displayName} usa su DEFINITIVA.");
    }

    public void TryTeamSuper()
    {
        if (!hasTeamSuper)
        {
            Debug.Log($"Súper no disponible: hasTeamSuper={hasTeamSuper}, barras={superBars}/3.");
            return;
        }
        if (superBars < 3)
        {
            Debug.Log($"Súper no listo: barras={superBars}/3. Pega con J para llenarlas.");
            return;
        }

        superBars = 0;
        superMeter = 0f;
        isRunning = false;
        // Grito y sonido de su elemento al lanzar el poder.
        FighterSounds.PlayShout(data, 0.7f);
        FighterSounds.PlayElementPower(data != null ? data.element : null);
        if (HasAnimator() && HasTrigger("TeamSuper")) animator.SetTrigger("TeamSuper");
        // El súper congela el juego un instante antes de salir,
        // como en KOF, y es un especial (roza 1 de vida si se bloquea).
        var bm = FindAnyObjectByType<BattleManager>();
        if (bm != null) bm.HitStop(0.3f);
        // El súper sí hace daño visible al rival.
        var foe = opponent != null ? opponent.GetComponent<FighterController>() : null;
        if (foe != null && foe.TakeDamage(200, transform, true) == HitResult.Blocked)
            FighterSounds.PlayBlock();
        Debug.Log($"{data.displayName} activa Súper de Equipo");
        Debug.Log($"{data.displayName} activa Súper de Equipo");
    }

    public HitResult TakeDamage(int damage, Transform attacker, bool isSpecial = false)
    {
        // Ya noqueado: no sigue bajando la vida bajo cero.
        if (isKO || currentHealth <= 0) return HitResult.None;

        // Dash de esquive: durante sus primeros instantes el golpe
        // pasa de largo, sin daño y sin llenar medidores al rival.
        if (backdashInvulnTimer > 0f) return HitResult.Evaded;

        // Advance Strike: absorbe el golpe sin daño y contraataca
        // derribando al rival, recuperando la media barra.
        if (advanceStrikeActive)
        {
            advanceStrikeActive = false;
            var foe = attacker != null ? attacker.GetComponent<FighterController>() : null;
            if (foe != null)
            {
                var counterResult = foe.TakeDamage(120, transform);
                if (counterResult == HitResult.Hit) FighterSounds.PlayKickHit();
                else if (counterResult == HitResult.Blocked) FighterSounds.PlayBlock();
                if (foe.rb != null)
                    foe.rb.linearVelocity = new Vector2((foe.transform.position.x - transform.position.x > 0 ? 1f : -1f) * 8f, 6f);
            }
            AddSuperMeter(0.5f);
            return HitResult.Absorbed;
        }

        // Bloqueo: si se sostiene hacia atrás (alejándose del
        // rival) y se está en el suelo, el golpe se cubre y no
        // quita vida. También cubre agachado con S + atrás.
        bool holdingBack = IsHoldingBack(attacker);
        if (holdingBack)
        {
            // Un especial bloqueado sí roza 1 de vida (chip damage,
            // como en KOF). Un golpe normal bloqueado no quita nada.
            if (isSpecial)
            {
                currentHealth = Mathf.Max(0, currentHealth - 1);
                if (currentHealth <= 0) PlayKO();
            }
            else
            {
            }
            AddSuperMeter(0.25f);
            return HitResult.Blocked;
        }

        // El golpe corta la carrera y el dash si ya pasó la
        // invulnerabilidad inicial del esquive.
        isRunning = false;
        aiRunning = false;
        backdashTimer = 0f;
        backdashInvulnTimer = 0f;

        // La vida baja mas lento para que el combate dure mas y
        // sea mas entretenido: todo el daño normal va al 55%.
        int finalDamage = Mathf.Max(1,
            Mathf.RoundToInt((damage - data.aguante / 4) * 0.55f));
        currentHealth = Mathf.Max(0, currentHealth - finalDamage);

        // La barra de súper también se llena al recibir daño.
        AddSuperMeter(0.25f);

        // Al recibir daño, se llena Ceniza para comeback
        ashMeter = Mathf.Clamp(ashMeter + finalDamage * 0.15f, 0, 100);

        // Aturdimiento: la patada aturde más que el puño.
        bool strongHit = finalDamage >= 80;
        hitstunTimer = strongHit ? 0.35f : 0.2f;

        if (HasAnimator() && HasTrigger("Hurt")) animator.SetTrigger("Hurt");

        // Que el golpe SE SIENTA: empuje hacia atrás, pausa de
        // impacto (hitstop) y sacudida de cámara en golpes fuertes
        // (patada, súper, Advance Strike). La patada empuja más.
        if (rb != null && attacker != null)
        {
            float dir = transform.position.x >= attacker.position.x ? 1f : -1f;
            rb.linearVelocity = new Vector2(dir * (strongHit ? 7f : 4f), strongHit ? 2f : 0.5f);
        }
        var bm = FindAnyObjectByType<BattleManager>();
        if (bm != null)
        {
            bm.HitStop(strongHit ? 0.09f : 0.05f);
            if (strongHit) bm.ShakeCamera(0.15f);
        }

        if (currentHealth <= 0)
        {
            currentHealth = 0;
            PlayKO();
            // BattleManager detecta esto y cambia al siguiente personaje del equipo
        }
        return HitResult.Hit;
    }

    public void AddAssistHit()
    {
        // Cada golpe al rival llena la barra azul: 6 golpes = 1
        // asistencia guardada, hasta 3.
        if (assistCharges >= 3)
        {
            assistMeter = 1f;
            return;
        }
        assistMeter += 1f / AssistHitsPerCharge;
        if (assistMeter >= 1f)
        {
            assistMeter = 0f;
            assistCharges++;
        }
    }

    public void AddSuperMeter(float amount)
    {
        // Antes (int)0.5f era 0 y las barras nunca se llenaban.
        // Ahora se acumula y cada 1.0 es una barra.
        superMeter += amount;
        while (superMeter >= 1f && superBars < 3)
        {
            superMeter -= 1f;
            superBars++;
        }
        superMeter = Mathf.Clamp(superMeter, 0f, 1f);
    }

    // Llamado por Animation Event al final del ataque
    public void EndAttack()
    {
        isAttacking = false;
    }

    public void StartAttack()
    {
        isAttacking = true;
    }

    void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}
