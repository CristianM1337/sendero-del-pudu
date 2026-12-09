using UnityEngine;

/// <summary>
/// Obstáculo peligroso. Modo Damage: zarzamoras/espinas que restan 1 corazón.
/// Modo InstantKill: zona de caída (quebrada) que provoca la muerte inmediata.
/// Se usa con un Collider2D o TilemapCollider2D marcado como "Is Trigger".
/// </summary>
public class Hazard : MonoBehaviour
{
    public enum HazardMode { Damage, InstantKill }

    public HazardMode mode = HazardMode.Damage;
    public int damage = 1;

    Collider2D hazardCollider;

    void Awake()
    {
        hazardCollider = GetComponent<Collider2D>();
    }

    void OnTriggerEnter2D(Collider2D other) => TryHurt(other);

    // OnTriggerStay permite volver a dañar si el jugador sigue encima al terminar la invulnerabilidad.
    void OnTriggerStay2D(Collider2D other) => TryHurt(other);

    void TryHurt(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (!other.TryGetComponent(out PlayerHealth health) || health.IsDead) return;

        if (mode == HazardMode.InstantKill)
        {
            AudioManager.Play(SfxType.Fall);
            health.Kill();
        }
        else
        {
            // Usa el collider del obstáculo (no su transform, que en un Tilemap está en el origen)
            // para empujar en sentido contrario al contacto; si el centro ya coincide, empuja hacia atrás.
            Vector2 playerPos = other.transform.position;
            Vector2 source = hazardCollider != null
                ? hazardCollider.ClosestPoint(playerPos)
                : (Vector2)transform.position;
            if (Mathf.Abs(playerPos.x - source.x) < 0.05f)
            {
                source = playerPos;
            }
            health.TakeDamage(damage, source);
        }
    }
}
