using System.Collections.Generic;
using UnityEngine;

public class HitboxManager : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private FighterController owner;
    [SerializeField] private Collider2D attackHitbox; // BoxCollider2D, IsTrigger = true

    [Header("Daño actual")]
    [SerializeField] private int currentDamage = 10;

    private HashSet<FighterController> alreadyHit = new HashSet<FighterController>();
    // Para el sonido: la patada suena más grave y pesada que el puño.
    private bool currentIsKick;

    void Awake()
    {
        if (owner == null) owner = GetComponentInParent<FighterController>();
        if (attackHitbox == null) attackHitbox = GetComponent<Collider2D>();
        // La hitbox empieza apagada, solo se enciende en el frame del golpe
        if (attackHitbox != null) attackHitbox.enabled = false;
    }

    // Animation Event: se llama en el frame activo del ataque.
    // El daño escala con la Fuerza del que ataca: antes eran 10
    // fijos y con el Aguante del rival quedaban solo 3 por golpe.
    public void EnableHitbox()
    {
        currentIsKick = false;
        if (owner != null && owner.data != null)
            currentDamage = 20 + owner.data.fuerza * 4;
        ActivateHitbox();
    }

    // Ataques con daño propio, como la patada. No debe llamar a
    // EnableHitbox() porque ese recalcula el daño del puño y
    // borraba el daño mayor que se acababa de asignar.
    public void EnableHitbox(int damage, bool isKick = false)
    {
        currentDamage = damage;
        currentIsKick = isKick;
        ActivateHitbox();
    }

    void ActivateHitbox()
    {
        alreadyHit.Clear();
        if (attackHitbox != null) attackHitbox.enabled = true;
    }

    // Animation Event: se llama al terminar el frame activo
    public void DisableHitbox()
    {
        if (attackHitbox == null) attackHitbox = GetComponent<Collider2D>();
        if (attackHitbox != null) attackHitbox.enabled = false;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!attackHitbox.enabled) return;
        if (!other.CompareTag("Hurtbox")) return;

        FighterController target = other.GetComponentInParent<FighterController>();
        if (target == null || target == owner) return;
        if (alreadyHit.Contains(target)) return;

        alreadyHit.Add(target);
        var result = target.TakeDamage(currentDamage, owner.transform);
        // Sonido del golpe solo si conectó: puño seco, patada grave;
        // si lo cubrió, suena el bloqueo.
        if (result == FighterController.HitResult.Hit)
        {
            if (currentIsKick) FighterSounds.PlayKickHit();
            else FighterSounds.PlayPunchHit();
        }
        else if (result == FighterController.HitResult.Blocked)
        {
            FighterSounds.PlayBlock();
        }
        // Si el rival lo esquivó con el dash hacia atrás, el golpe
        // no conectó: no llena súper ni asistencia.
        if (result != FighterController.HitResult.Evaded &&
            result != FighterController.HitResult.None)
        {
            owner.AddSuperMeter(0.5f);
            owner.AddAssistHit();
        }
    }
}
