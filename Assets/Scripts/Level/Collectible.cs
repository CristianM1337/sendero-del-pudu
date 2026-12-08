using UnityEngine;

/// <summary>
/// Fruto de maqui coleccionable (opcional). Suma al contador del HUD.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Collectible : MonoBehaviour
{
    public int value = 1;
    public float bobHeight = 0.08f;
    public float bobSpeed = 3f;

    public static int Collected { get; private set; }
    public static int TotalInLevel { get; private set; }

    Vector3 startPos;
    bool taken;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Collected = 0; TotalInLevel = 0; }

    void Start()
    {
        // Se cuenta en Start: UIManager reinicia el contador en Awake, que siempre ocurre antes.
        TotalInLevel++;
        startPos = transform.position;
        UIManager.Instance?.UpdateFruits(Collected, TotalInLevel);
    }

    void Update()
    {
        // Pequeña flotación para que el fruto llame la atención.
        transform.position = startPos + Vector3.up * Mathf.Sin((Time.time + startPos.x) * bobSpeed) * bobHeight;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (taken || !other.CompareTag("Player")) return;
        taken = true;
        Collected += value;
        AudioManager.Play(SfxType.Collect);
        UIManager.Instance?.UpdateFruits(Collected, TotalInLevel);
        Destroy(gameObject);
    }

    public static void ResetCount() { Collected = 0; TotalInLevel = 0; }
}
