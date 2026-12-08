using UnityEngine;

/// <summary>
/// Enemigo que patrulla entre dos puntos (izquierda/derecha de su posición inicial).
/// Daña al pudú por contacto lateral; si el pudú cae encima, el enemigo queda aturdido
/// y el pudú rebota.
/// </summary>
public class EnemyPatrol : MonoBehaviour
{
    [Header("Patrulla")]
    [Tooltip("Distancia hacia la izquierda desde la posición inicial.")]
    public float leftDistance = 2f;
    [Tooltip("Distancia hacia la derecha desde la posición inicial.")]
    public float rightDistance = 2f;
    public float speed = 2f;
    public float waitAtEnds = 0.3f;

    [Header("Combate")]
    public int damage = 1;
    public bool canBeStomped = true;
    public float stompBounce = 10f;
    public float stunnedTime = 3f;

    [Header("Animación")]
    public SpriteRenderer spriteRenderer;
    public Sprite[] walkFrames;
    public float framesPerSecond = 6f;
    [Tooltip("Marca si el sprite original mira a la izquierda.")]
    public bool spriteFacesLeft = true;

    float minX, maxX;
    int direction = 1;
    float waitTimer;
    float stunTimer;
    float animTimer;
    Rigidbody2D rb;
    Vector3 baseScale;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        baseScale = transform.localScale;
    }

    void Start()
    {
        minX = transform.position.x - leftDistance;
        maxX = transform.position.x + rightDistance;
    }

    void FixedUpdate()
    {
        if (stunTimer > 0f)
        {
            stunTimer -= Time.fixedDeltaTime;
            if (stunTimer <= 0f) Recover();
            return;
        }

        if (waitTimer > 0f)
        {
            waitTimer -= Time.fixedDeltaTime;
            return;
        }

        Vector2 pos = rb != null ? rb.position : (Vector2)transform.position;
        pos.x += direction * speed * Time.fixedDeltaTime;

        if (pos.x >= maxX) { pos.x = maxX; direction = -1; waitTimer = waitAtEnds; }
        else if (pos.x <= minX) { pos.x = minX; direction = 1; waitTimer = waitAtEnds; }

        if (rb != null) rb.MovePosition(pos);
        else transform.position = pos;
    }

    void Update()
    {
        if (spriteRenderer == null) return;
        bool movingRight = direction > 0;
        spriteRenderer.flipX = spriteFacesLeft ? movingRight : !movingRight;

        if (stunTimer <= 0f && walkFrames != null && walkFrames.Length > 0 && waitTimer <= 0f)
        {
            animTimer += Time.deltaTime;
            spriteRenderer.sprite = walkFrames[Mathf.FloorToInt(animTimer * framesPerSecond) % walkFrames.Length];
        }
    }

    void OnTriggerEnter2D(Collider2D other) => HandleContact(other);
    void OnTriggerStay2D(Collider2D other) => HandleContact(other);

    void HandleContact(Collider2D other)
    {
        if (stunTimer > 0f || !other.CompareTag("Player")) return;
        if (!other.TryGetComponent(out PlayerHealth health) || health.IsDead) return;

        var playerRb = other.attachedRigidbody;
        bool fallingOnTop = playerRb != null
                            && playerRb.linearVelocity.y < -0.5f
                            && other.bounds.min.y > transform.position.y + 0.05f;

        if (canBeStomped && fallingOnTop)
        {
            Stun();
            if (other.TryGetComponent(out PlayerController pc)) pc.Bounce(stompBounce);
            return;
        }

        health.TakeDamage(damage, transform.position);
    }

    void Stun()
    {
        stunTimer = stunnedTime;
        AudioManager.Play(SfxType.Stomp);
        transform.localScale = new Vector3(baseScale.x, baseScale.y * 0.5f, baseScale.z);
        if (spriteRenderer != null) spriteRenderer.color = new Color(0.7f, 0.7f, 0.7f, 0.8f);
    }

    void Recover()
    {
        transform.localScale = baseScale;
        if (spriteRenderer != null) spriteRenderer.color = Color.white;
    }

    void OnDrawGizmosSelected()
    {
        float y = transform.position.y;
        float left = Application.isPlaying ? minX : transform.position.x - leftDistance;
        float right = Application.isPlaying ? maxX : transform.position.x + rightDistance;
        Gizmos.color = Color.red;
        Gizmos.DrawLine(new Vector3(left, y), new Vector3(right, y));
        Gizmos.DrawWireSphere(new Vector3(left, y), 0.15f);
        Gizmos.DrawWireSphere(new Vector3(right, y), 0.15f);
    }
}
