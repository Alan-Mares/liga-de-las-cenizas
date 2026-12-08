using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public class FighterController : MonoBehaviour
{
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

    // Patada visible: la hoja de ataque pesado es un puñetazo con
    // arco, no una patada, así que la patada lleva una pierna
    // extendida que se ve al patear (como en KOF 2002: la pierna
    // sale, se queda extendida y vuelve). Sin esto el pie no se mueve.
    // Es una pierna DE VERDAD: muslo largo y un pie con zapato claro
    // en la punta. La versión anterior era una barrita oscura y fina
    // que no se veía contra la arena.
    private GameObject kickLeg;
    private SpriteRenderer kickLegSR;
    private SpriteRenderer kickFootSR;
    private float kickVisualTimer;
    private float kickVisualDuration;
    // Aturdimiento al recibir un golpe: la patada aturde más que
    // el puño, por eso se siente más pesada.
    private float hitstunTimer;

    private float moveInput;
    private bool isGrounded;
    private bool facingRight = true;
    private bool isAttacking;
    private int jumpCount;
    private const int MaxJumps = 2; // Doble salto, no más.
    private FighterInput input;
    private float aiCooldown;
    private float aiBlockTimer;
    private bool aiCrouch;

    bool HasAnimator()
    {
        return animator != null && animator.runtimeAnimatorController != null;
    }

    bool HasTrigger(string name)
    {
        if (animator == null) return false;
        foreach (var p in animator.parameters)
            if (p.name == name && p.type == AnimatorControllerParameterType.Trigger)
                return true;
        return false;
    }

    void Awake()
    {
        input = new FighterInput(isPlayerOne);
        // Pierna de la patada, hija del luchador: se gira sola al
        // girar el luchador (localScale.x = -1 al mirar a la izquierda).
        // Muslo de 1.4 unidades a la altura de la cadera, con un pie
        // con zapato blanco en la punta, para que la patada se lea
        // como patada y no como un palo oscuro contra la arena.
        kickLeg = new GameObject("KickVisual");
        kickLeg.transform.SetParent(transform);
        kickLeg.transform.localPosition = new Vector3(0.1f, 1.0f, 0f);
        kickLeg.transform.localRotation = Quaternion.Euler(0f, 0f, -8f);
        var legTex = new Texture2D(32, 8);
        var legPx = new Color[32 * 8];
        for (int i = 0; i < legPx.Length; i++) legPx[i] = Color.white;
        legTex.SetPixels(legPx);
        legTex.Apply();
        var legGO = new GameObject("KickLeg");
        legGO.transform.SetParent(kickLeg.transform);
        legGO.transform.localPosition = Vector3.zero;
        kickLegSR = legGO.AddComponent<SpriteRenderer>();
        kickLegSR.sprite = Sprite.Create(legTex, new Rect(0, 0, 32, 8), new Vector2(0f, 0.5f), 16f);
        kickLegSR.sortingOrder = 1;
        legGO.transform.localScale = new Vector3(0f, 0.6f, 1f);
        var footTex = new Texture2D(8, 8);
        var footPx = new Color[64];
        for (int i = 0; i < footPx.Length; i++) footPx[i] = Color.white;
        footTex.SetPixels(footPx);
        footTex.Apply();
        var footGO = new GameObject("KickFoot");
        footGO.transform.SetParent(kickLeg.transform);
        footGO.transform.localPosition = Vector3.zero;
        kickFootSR = footGO.AddComponent<SpriteRenderer>();
        kickFootSR.sprite = Sprite.Create(footTex, new Rect(0, 0, 8, 8), new Vector2(0f, 0.5f), 16f);
        kickFootSR.sortingOrder = 2;
        footGO.transform.localScale = new Vector3(0.9f, 0.7f, 1f);
        kickLeg.SetActive(false);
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
        // Color de la pierna: pantalón oscuro del luchador, o su
        // tinte oscurecido si es un personaje de la plantilla nueva.
        if (kickLegSR != null && data != null)
        {
            Color leg = data.fighterId == "Kael" ? new Color(0.1f, 0.1f, 0.25f)
                : data.fighterId == "Mira" ? new Color(0.25f, 0.1f, 0.35f)
                : data.fighterId == "Ren" ? new Color(0.3f, 0.2f, 0.12f)
                : new Color(data.tint.r * 0.55f, data.tint.g * 0.55f, data.tint.b * 0.55f);
            kickLegSR.color = leg;
            // Zapato blanco para que el pie se distinga del muslo
            // y de la arena oscura.
            if (kickFootSR != null) kickFootSR.color = Color.white;
        }
        // Por si isPlayerOne cambió en el Inspector después de Awake
        input = new FighterInput(isPlayerOne);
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
        var bm = FindAnyObjectByType<BattleManager>();
        if (bm != null && bm.battleOver) return;

        if (advanceStrikeActive)
        {
            advanceTimer -= Time.deltaTime;
            if (advanceTimer <= 0f) advanceStrikeActive = false;
        }

        // Animación de la pierna en la patada: sale rápido, se queda
        // extendida un momento y vuelve. La pierna mide 1.4 unidades
        // y el pie va pegado a la punta, siguiéndola.
        if (kickVisualTimer > 0f)
        {
            kickVisualTimer -= Time.deltaTime;
            float p = 1f - kickVisualTimer / kickVisualDuration;
            float ext = p < 0.3f ? p / 0.3f : (p < 0.7f ? 1f : 1f - (p - 0.7f) / 0.3f);
            if (kickLeg != null)
            {
                if (!kickLeg.activeSelf) kickLeg.SetActive(true);
                float legLen = 1.4f * ext;
                if (kickLegSR != null)
                    kickLegSR.transform.localScale = new Vector3(0.7f * ext, 0.6f, 1f);
                if (kickFootSR != null)
                    kickFootSR.transform.localPosition = new Vector3(legLen, 0f, 0f);
            }
        }
        else if (kickLeg != null && kickLeg.activeSelf)
        {
            kickLeg.SetActive(false);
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
        }
        else
        {
            // Teclado o mando, lo decide FighterInput: si hay mando, manda el mando.
            moveInput = input.GetMove();
        }

        // El GroundCheck estaba detectando el propio collider del
        // luchador, así que isGrounded siempre era true y el salto
        // se reseteaba cada frame (saltos infinitos). Ahora se
        // ignoran los colliders propios y de los hijos.
        isGrounded = false;
        var hits = Physics2D.OverlapCircleAll(groundCheck.position, groundCheckRadius, groundLayer);
        foreach (var hit in hits)
        {
            if (hit == null) continue;
            if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;
            isGrounded = true;
            break;
        }
        if (isGrounded) jumpCount = 0;

        // Agacharse: S en P1, flecha abajo en P2. El bot se agacha a veces.
        bool isCrouching = (useAI ? aiCrouch : input.GetCrouch()) && isGrounded && !isAttacking;
        if (isCrouching) moveInput = 0f;

        // Bloqueo: si el rival está pegando y se sostiene hacia
        // atrás, se ve la pose de bloqueo.
        var foe = opponent != null ? opponent.GetComponent<FighterController>() : null;
        bool holdingBack = isGrounded && ((facingRight && moveInput < 0f) || (!facingRight && moveInput > 0f));
        if (holdingBack && foe != null && foe.IsAttacking && HasAnimator() && HasTrigger("Block"))
            animator.SetTrigger("Block");

        // Agacharse se tiene que ver: no hay clip de agacharse,
        // así que se baja la altura del personaje mientras se agacha.
        // El GroundCheck se baja en local para seguir tocando el
        // suelo con la escala reducida y que no parpadee.
        var sc = transform.localScale;
        float targetY = isCrouching ? 0.65f : 1f;
        if (Mathf.Abs(sc.y - targetY) > 0.01f)
            transform.localScale = new Vector3(sc.x, targetY, sc.z);
        if (groundCheck != null)
            groundCheck.localPosition = new Vector3(0f, isCrouching ? -1.46f : -0.95f, 0f);

        AutoFace();

        if (HasAnimator())
        {
            animator.SetFloat("Speed", Mathf.Abs(moveInput));
            animator.SetBool("IsGrounded", isGrounded);
            animator.SetBool("IsCrouching", isCrouching);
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
                var bm2 = FindAnyObjectByType<BattleManager>();
                if (bm2 != null) bm2.CallAssist();
            }
        }
    }

    // El bot (P2): se acerca, pega cuando está cerca, salta a
    // veces, se agacha a veces y se cubre si el rival está pegando.
    void DecideAI()
    {
        if (opponent == null || isAttacking) { moveInput = 0f; return; }

        float dist = Mathf.Abs(opponent.position.x - transform.position.x);
        var foe = opponent.GetComponent<FighterController>();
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

    void StartAttack(int damage, float duration, Vector3 hitboxPos, string trigger)
    {
        isAttacking = true;
        // La patada se tiene que VER como patada: la pierna sale
        // extendida y el luchador da un paso hacia adelante, como
        // en KOF 2002. El puño no hace esto.
        if (trigger == "Kick")
        {
            // La patada se ve más tiempo que el daño (0.45s contra
            // 0.3s), para que se alcance a ver la pierna y el pie.
            kickVisualTimer = 0.45f;
            kickVisualDuration = 0.45f;
            // De pie o en el aire sale a la altura de la cadera;
            // agachado sale baja, como patada baja de KOF.
            if (kickLeg != null)
                kickLeg.transform.localPosition = new Vector3(0.1f, IsCrouchingNow() ? 0.5f : 1.0f, 0f);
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
        StartCoroutine(AttackCoroutine(damage, duration, hitboxPos));
    }

    IEnumerator AttackCoroutine(int damage, float duration, Vector3 hitboxPos)
    {
        var hitboxGO = GetComponentInChildren<HitboxManager>();
        if (hitboxGO != null)
        {
            hitboxGO.transform.localPosition = hitboxPos;
            var col = hitboxGO.GetComponent<BoxCollider2D>();
            if (col != null) col.size = new Vector2(1.4f, 0.8f);
            hitboxGO.EnableHitbox(damage);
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
        Debug.Log($"{data.displayName} usa Advance Strike.");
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
        if (HasAnimator() && HasTrigger("TeamSuper")) animator.SetTrigger("TeamSuper");
        // El súper congela el juego un instante antes de salir,
        // como en KOF, y es un especial (roza 1 de vida si se bloquea).
        var bm = FindAnyObjectByType<BattleManager>();
        if (bm != null) bm.HitStop(0.3f);
        // El súper sí hace daño visible al rival.
        var foe = opponent != null ? opponent.GetComponent<FighterController>() : null;
        if (foe != null) foe.TakeDamage(200, transform, true);
        Debug.Log($"{data.displayName} activa Súper de Equipo");
        Debug.Log($"{data.displayName} activa Súper de Equipo");
    }

    public void TakeDamage(int damage, Transform attacker, bool isSpecial = false)
    {
        // Ya noqueado: no sigue bajando la vida bajo cero.
        if (isKO || currentHealth <= 0) return;

        // Advance Strike: absorbe el golpe sin daño y contraataca
        // derribando al rival, recuperando la media barra.
        if (advanceStrikeActive)
        {
            advanceStrikeActive = false;
            var foe = attacker != null ? attacker.GetComponent<FighterController>() : null;
            if (foe != null)
            {
                foe.TakeDamage(120, transform);
                if (foe.rb != null)
                    foe.rb.linearVelocity = new Vector2((foe.transform.position.x - transform.position.x > 0 ? 1f : -1f) * 8f, 6f);
            }
            AddSuperMeter(0.5f);
            Debug.Log($"¡Advance Strike! {data.displayName} contraataca.");
            return;
        }

        // Bloqueo: si se sostiene hacia atrás (alejándose del
        // rival) y se está en el suelo, el golpe se cubre y no
        // quita vida. Sin esto, esquivar no servía de nada.
        bool holdingBack = isGrounded && ((facingRight && moveInput < 0f) || (!facingRight && moveInput > 0f));
        if (holdingBack)
        {
            // Un especial bloqueado sí roza 1 de vida (chip damage,
            // como en KOF). Un golpe normal bloqueado no quita nada.
            if (isSpecial)
            {
                currentHealth = Mathf.Max(0, currentHealth - 1);
                Debug.Log($"{data.displayName} bloquea el especial, pero le roza 1 de vida. Vida: {currentHealth}");
                if (currentHealth <= 0) PlayKO();
            }
            else
            {
                Debug.Log($"{data.displayName} bloquea el golpe.");
            }
            AddSuperMeter(0.25f);
            return;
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
        Debug.Log($"{data.displayName} recibe {finalDamage}. Vida: {currentHealth}");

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
            Debug.Log($"{data.displayName} cargó una asistencia: {assistCharges}/3. Pulsa L para usarla.");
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
            Debug.Log($"{data.displayName} barra de súper: {superBars}/3.");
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
