using UnityEngine;

/// <summary>
/// Plataforma de madera que se mueve de ida y vuelta (cruce de la quebrada).
/// Usa un Rigidbody2D Kinematic; el PlayerController hereda su velocidad al estar encima.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class MovingPlatform : MonoBehaviour
{
    public Vector2 travel = new Vector2(4f, 0f);
    public float speed = 1.6f;
    public float waitAtEnds = 0.6f;

    public Vector2 Velocity { get; private set; }

    Rigidbody2D rb;
    Vector2 start;
    float t;
    int dir = 1;
    float wait;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        start = rb.position;
    }

    void FixedUpdate()
    {
        if (wait > 0f)
        {
            wait -= Time.fixedDeltaTime;
            Velocity = Vector2.zero;
            return;
        }

        float length = travel.magnitude;
        if (length < 0.001f) return;

        t += dir * speed * Time.fixedDeltaTime / length;
        if (t >= 1f) { t = 1f; dir = -1; wait = waitAtEnds; }
        else if (t <= 0f) { t = 0f; dir = 1; wait = waitAtEnds; }

        // Movimiento suave (ease in/out) entre los extremos.
        float eased = Mathf.SmoothStep(0f, 1f, t);
        Vector2 target = start + travel * eased;
        Velocity = (target - rb.position) / Time.fixedDeltaTime;
        rb.MovePosition(target);
    }

    void OnDrawGizmosSelected()
    {
        Vector3 a = Application.isPlaying ? (Vector3)start : transform.position;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(a, a + (Vector3)travel);
    }
}
