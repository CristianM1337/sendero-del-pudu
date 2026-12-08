using UnityEngine;

/// <summary>Animación simple por cuadros para elementos decorativos (por ejemplo, la bandera del refugio).</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteFlipbook : MonoBehaviour
{
    public Sprite[] frames;
    public float framesPerSecond = 6f;

    SpriteRenderer sr;

    void Awake() => sr = GetComponent<SpriteRenderer>();

    void Update()
    {
        if (frames == null || frames.Length == 0) return;
        sr.sprite = frames[Mathf.FloorToInt(Time.time * framesPerSecond) % frames.Length];
    }
}
