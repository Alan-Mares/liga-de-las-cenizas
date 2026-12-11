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
        Absorbed  // lo absorbió el Advance Strike y contraatacó
    }

    [Header("Referencias")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Animator animator;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private Transform opponent;

    [Header("Movimiento")]
    [SerializeField] private float moveSpeed = 6f;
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
    public const int AssistHitsPerCharge = 6;
    public float ashMeter; // 0 a 100, comeback
    public bool hasTeamSuper; // Viene de la historia, ver sección D
    public bool isPlayerOne = true;
    public bool useAI; // P2: el bot pelea solo (ataca, bloquea, salta)
    public bool isKO;
    public bool IsAttacking => isAttacking;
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
        var scale = transform.localScale;
        float scaleX = Mathf.Abs(scale.x) > 0.01f ? Mathf.Abs(scale.x) : 1f;
        transform.localScale = new Vector3(faceRight ? scaleX : -scaleX, 1f, scale.z);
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
        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (HasAnimator() && HasTrigger("KO")) animator.SetTrigger("KO");
    }

    public void PlayVictory()
    {
        isAttacking = false;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (HasAnimator() && HasTrigger("Victory")) animator.SetTrigger("Victory");
    }

    void Update()
    {
        if (isKO) return;
        // Cuando la pelea terminó, nadie se mueve ni pega más.
        if (battleManager == null) battleManager = FindAnyObjectByType<BattleManager>();
        if (battleManager != null && battleManager.battleOver) return;

        if (advanceStrikeActive)
        {
            advanceTimer -= Time.deltaTime;
            if (advanceTimer <= 0f) advanceStrikeActive = false;
        }

        // Aturdido por un golpe: no se mueve ni pega hasta que pasa.
        if (hitstunTimer > 0f)
        {
            hitstunTimer -= Time.deltaTime;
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
        if (isGrounded) jumpCount = 0;

        // Aterrizaje: el cuerpo se aplasta un momento y vuelve,
        // como en los juegos de pelea con squash & stretch.
        if (!wasGrounded && isGrounded) squashY = 0.8f;
        wasGrounded = isGrounded;
        squashY = Mathf.MoveTowards(squashY, 1f, Time.deltaTime * 4f);

        // Agacharse: S en P1, flecha abajo en P2. El bot se agacha a veces.
        bool isCrouching = (useAI ? aiCrouch : input.GetCrouch()) && isGrounded && !isAttacking;
        if (isCrouching) moveInput = 0f;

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
        var sc = transform.localScale;
        float targetY = (isCrouching ? 0.65f : 1f) * squashY;
        if (Mathf.Abs(sc.y - targetY) > 0.01f)
            transform.localScale = new Vector3(sc.x, targetY, sc.z);
        if (groundCheck != null)
            groundCheck.localPosition = new Vector3(0f, isCrouching ? -1.46f : -0.95f, 0f);

        AutoFace();

        if (HasAnimator())
        {
            // Solo se escriben los parámetros cuando cambian:
            // escribirlos cada frame pesa en el CPU.
            float speed = Mathf.Abs(moveInput);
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
        }

        // Humano: salto, puño, patada, súper y asistencia.
        if (!useAI)
        {
            if (input.GetJumpDown() && jumpCount < MaxJumps && !isAttacking && !isCrouching)
            {
                Jump();
            }

            if (input.GetLightDown() && !isAttacking)
            {
                LightAttack();
            }

            // Patada (U): más daño y más alcance que el puño, y vale
            // de pie, agachado y en el aire, igual que el puño.
            if (input.GetKickDown() && !isAttacking)
            {
                KickAttack();
            }

            // Advance Strike (I): contraataque de KOF XV, cuesta media
            // barra de súper. El bot lo usa a veces al cubrirse.
            if (input.GetAdvanceDown())
            {
                TryAdvanceStrike();
            }

            // K: activar apoyo. Con 3 barras de súper se gana una
            // carga de asistencia para usar con L.
            if (input.GetActivateAssistDown())
            {
                TryActivateAssist();
            }

            // Súper de equipo con P, solo si la historia lo desbloqueó
            if (input.GetSuperDown())
            {
                TryTeamSuper();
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
        // Movimiento horizontal con Rigidbody2D
        rb.linearVelocity = new Vector2(moveInput * moveSpeed, rb.linearVelocity.y);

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
        if (!isGrounded || isAttacking || hitstunTimer > 0f) return false;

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
            hitboxGO.transform.localPosition = hitboxPos;
            var col = hitboxGO.GetComponent<BoxCollider2D>();
            if (col != null) col.size = new Vector2(1.4f, 0.8f);
            hitboxGO.EnableHitbox(damage, isKick);
        }
        yield return new WaitForSeconds(duration);
        if (hitboxGO != null) hitboxGO.DisableHitbox();
        isAttacking = false;
    }

    // Gira automáticamente hacia el oponente, estilo KOF
    void AutoFace()
    {
        if (opponent == null || isAttacking) return;

        bool shouldFaceRight = opponent.position.x > transform.position.x;
        if (shouldFaceRight != facingRight)
        {
            Flip();
        }
    }

    void Flip()
    {
        facingRight = !facingRight;
        Vector3 scale = transform.localScale;
        scale.x *= -1;
        transform.localScale = scale;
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

        // Aguante reduce un poco el daño
        int finalDamage = Mathf.Max(1, damage - data.aguante / 4);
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
