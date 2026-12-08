using UnityEngine;

/// <summary>
/// Capa de fondo con efecto parallax: se mueve más lento que la cámara para dar profundidad
/// (cielo y cordillera lejos, árboles más cerca).
/// </summary>
public class ParallaxLayer : MonoBehaviour
{
    [Tooltip("0 = se queda fijo en el mundo, 1 = se mueve igual que la cámara.")]
    [Range(0f, 1f)] public float parallaxX = 0.5f;
    [Range(0f, 1f)] public float parallaxY = 0.3f;

    Transform cam;
    Vector3 startPos;
    Vector3 camStart;

    void Start()
    {
        if (Camera.main != null) cam = Camera.main.transform;
        startPos = transform.position;
        if (cam != null) camStart = cam.position;
    }

    void LateUpdate()
    {
        if (cam == null) return;
        Vector3 delta = cam.position - camStart;
        transform.position = new Vector3(
            startPos.x + delta.x * parallaxX,
            startPos.y + delta.y * parallaxY,
            startPos.z);
    }
}
