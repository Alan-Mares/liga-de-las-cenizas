using UnityEngine;

/// <summary>
/// Poder que lanza el asistente (L): un proyectil que vuela
/// hacia el rival y le hace daño al alcanzarlo.
/// </summary>
public class AssistProjectile : MonoBehaviour
{
    public FighterController target;
    public Transform attacker;
    public int damage = 80;
    public float speed = 12f;
    // Elemento de quien lo lanzó, para el sonido al impactar.
    public string element;

    private float life = 2f;

    void Update()
    {
        life -= Time.deltaTime;
        if (life <= 0f || target == null)
        {
            Destroy(gameObject);
            return;
        }

        float dir = target.transform.position.x > transform.position.x ? 1f : -1f;
        transform.position += new Vector3(dir * speed * Time.deltaTime, 0f, 0f);

        if (Mathf.Abs(target.transform.position.x - transform.position.x) < 0.6f &&
            Mathf.Abs(target.transform.position.y - transform.position.y) < 1.5f)
        {
            var result = target.TakeDamage(damage, attacker, true);
            if (result == FighterController.HitResult.Hit)
            {
                FighterSounds.PlayElementPower(element, 0.55f, 0.9f);
                var owner = attacker != null
                    ? attacker.GetComponent<FighterController>() : null;
                if (owner != null) owner.AddSuperMeter(0.35f);
            }
            else if (result == FighterController.HitResult.Blocked)
                FighterSounds.PlayBlock();
            Destroy(gameObject);
        }
    }
}
