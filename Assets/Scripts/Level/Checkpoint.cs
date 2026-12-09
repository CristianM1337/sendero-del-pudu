using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Fogata del sendero (checkpoint). Al tocarla se enciende, guarda la posición
/// de reaparición y avisa al jugador con un mensaje breve y un sonido.
/// Requiere un Collider2D con "Is Trigger" activado y el Tag "Checkpoint".
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour
{
    public string checkpointName = "Fogata del Sendero";
    public SpriteRenderer fireRenderer;
    public Sprite unlitSprite;
    public Sprite[] litFrames;
    public float framesPerSecond = 8f;
    [Tooltip("Luz cálida 2D que se enciende al activar la fogata (opcional).")]
    public Light2D fireLight;
    [Tooltip("Desplazamiento del punto de reaparición respecto a la fogata.")]
    public Vector2 spawnOffset = new Vector2(0f, 0.6f);

    public bool IsLit { get; private set; }
    public Vector3 SpawnPosition => transform.position + (Vector3)spawnOffset;

    float animTimer;

    void Start()
    {
        if (fireRenderer != null && unlitSprite != null) fireRenderer.sprite = unlitSprite;
        if (fireLight != null) fireLight.enabled = IsLit;
    }

    void Update()
    {
        if (!IsLit) return;
        animTimer += Time.deltaTime;
        if (fireRenderer != null && litFrames != null && litFrames.Length > 0)
        {
            fireRenderer.sprite = litFrames[Mathf.FloorToInt(animTimer * framesPerSecond) % litFrames.Length];
        }
        if (fireLight != null)
        {
            fireLight.enabled = true;
            fireLight.intensity = 1.05f + Mathf.Sin(animTimer * 8.5f) * 0.14f;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (other.TryGetComponent(out PlayerHealth health) && health.IsDead) return;
        if (CheckpointManager.Instance == null) return;

        if (CheckpointManager.Instance.SetCheckpoint(this))
        {
            IsLit = true;
            AudioManager.Play(SfxType.Checkpoint);
            if (UIManager.Instance != null) UIManager.Instance.ShowToast("Checkpoint: " + checkpointName);
        }
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.8f);
        Gizmos.DrawWireSphere(SpawnPosition, 0.25f);
    }
}
