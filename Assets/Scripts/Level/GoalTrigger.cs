using UnityEngine;

/// <summary>
/// Punto B: el refugio del pudú. Al llegar se detiene el control y se muestra la pantalla de victoria.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class GoalTrigger : MonoBehaviour
{
    bool reached;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (reached || !other.CompareTag("Player")) return;
        if (other.TryGetComponent(out PlayerHealth health) && health.IsDead) return;

        reached = true;
        if (other.TryGetComponent(out PlayerController controller))
        {
            controller.SetControl(false);
        }
        AudioManager.Instance?.StopMusic();
        AudioManager.Play(SfxType.Victory);
        if (UIManager.Instance != null) UIManager.Instance.ShowVictory();
    }
}
