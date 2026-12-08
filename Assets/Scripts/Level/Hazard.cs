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
            // El punto de origen del daño es el punto más cercano del obstáculo, para empujar en la dirección correcta.
            Vector2 source = other.ClosestPoint(transform.position);
            source = new Vector2(source.x, other.bounds.min.y - 0.5f);
            health.TakeDamage(damage, source);
        }
    }
}
