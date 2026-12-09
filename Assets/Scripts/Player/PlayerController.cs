using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Movimiento del pudú: caminar, saltar, detección de suelo (GroundCheck),
/// giro del sprite y animación simple por cuadros.
/// Usa el Input System nuevo (teclado A/D, flechas, Espacio/W/↑ o gamepad).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Movimiento")]
    public float moveSpeed = 6.5f;
    public float acceleration = 70f;
    public float deceleration = 80f;

    [Header("Salto")]
    public float jumpForce = 13f;
    [Tooltip("Tiempo extra para saltar tras dejar el borde (coyote time).")]
    public float coyoteTime = 0.1f;
    [Tooltip("Recuerda el botón de salto unos instantes antes de tocar el suelo.")]
    public float jumpBufferTime = 0.12f;
    [Tooltip("Al soltar el salto antes de tiempo, el salto es más corto.")]
    public float jumpCutMultiplier = 0.5f;
    public float maxFallSpeed = 18f;

    [Header("Detección de suelo")]
    public Transform groundCheck;
    public Vector2 groundCheckSize = new Vector2(0.5f, 0.1f);
    public LayerMask groundLayer;

    [Header("Animación por cuadros")]
    public SpriteRenderer spriteRenderer;
    public Sprite[] idleFrames;
    public Sprite[] runFrames;
    public Sprite jumpSprite;
    public Sprite fallSprite;
    public float framesPerSecond = 10f;

    public bool IsGrounded { get; private set; }
    public bool ControlEnabled { get; private set; } = true;
    public int FacingDirection { get; private set; } = 1;

    Rigidbody2D rb;
    float coyoteCounter;
    float jumpBufferCounter;
    float knockbackTimer;
    float animTimer;
    float inputX;
    bool jumpHeld;
    bool isPlayerJumping;
    Collider2D groundCollider;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    void Update()
    {
        ReadInput();

        if (!ControlEnabled)
        {
            Animate();
            return;
        }

        // Coyote time y buffer de salto: hacen que el salto se sienta responsivo.
        coyoteCounter = IsGrounded ? coyoteTime : coyoteCounter - Time.deltaTime;
        jumpBufferCounter -= Time.deltaTime;

        if (jumpBufferCounter > 0f && coyoteCounter > 0f && knockbackTimer <= 0f)
        {
            Jump();
        }

        // Salto variable: si se suelta el botón mientras sube en un salto propio, se corta una sola vez.
        if (isPlayerJumping && !jumpHeld && rb.linearVelocity.y > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCutMultiplier);
            isPlayerJumping = false;
        }
        else if (isPlayerJumping && rb.linearVelocity.y <= 0f)
        {
            isPlayerJumping = false;
        }

        if (inputX > 0.01f) SetFacing(1);
        else if (inputX < -0.01f) SetFacing(-1);

        Animate();
    }

    void FixedUpdate()
    {
        CheckGround();

        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.fixedDeltaTime;
            return;
        }

        float target = ControlEnabled ? inputX * moveSpeed : 0f;

        // Si está sobre una plataforma móvil, hereda su velocidad horizontal.
        float platformVx = 0f;
        if (IsGrounded && groundCollider != null && groundCollider.TryGetComponent(out MovingPlatform platform))
        {
            platformVx = platform.Velocity.x;
        }

        float current = rb.linearVelocity.x - platformVx;
        float rate = Mathf.Abs(target) > 0.01f ? acceleration : deceleration;
        float newX = Mathf.MoveTowards(current, target, rate * Time.fixedDeltaTime) + platformVx;
        float newY = Mathf.Max(rb.linearVelocity.y, -maxFallSpeed);
        rb.linearVelocity = new Vector2(newX, newY);
    }

    void ReadInput()
    {
        inputX = 0f;
        bool jumpPressed = false;
        jumpHeld = false;

        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) inputX -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) inputX += 1f;
            jumpPressed |= kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame;
            jumpHeld |= kb.spaceKey.isPressed || kb.wKey.isPressed || kb.upArrowKey.isPressed;
        }

        var pad = Gamepad.current;
        if (pad != null)
        {
            float stick = pad.leftStick.ReadValue().x + pad.dpad.ReadValue().x;
            if (Mathf.Abs(stick) > 0.2f) inputX = Mathf.Clamp(inputX + stick, -1f, 1f);
            jumpPressed |= pad.buttonSouth.wasPressedThisFrame;
            jumpHeld |= pad.buttonSouth.isPressed;
        }

        if (jumpPressed && ControlEnabled) jumpBufferCounter = jumpBufferTime;
    }

    void Jump()
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        jumpBufferCounter = 0f;
        coyoteCounter = 0f;
        isPlayerJumping = true;
        AudioManager.Play(SfxType.Jump);
    }

    /// <summary>Rebote al pisar un enemigo.</summary>
    public void Bounce(float force)
    {
        isPlayerJumping = false;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, force);
    }

    void CheckGround()
    {
        if (groundCheck == null) return;
        groundCollider = Physics2D.OverlapBox(groundCheck.position, groundCheckSize, 0f, groundLayer);
        // Solo cuenta como suelo si no está subiendo rápido (evita "doble salto" en bordes).
        IsGrounded = groundCollider != null && rb.linearVelocity.y <= 0.1f;
    }

    void SetFacing(int dir)
    {
        FacingDirection = dir;
        if (spriteRenderer != null) spriteRenderer.flipX = dir < 0;
    }

    void Animate()
    {
        if (spriteRenderer == null) return;
        animTimer += Time.deltaTime;
        int frame = Mathf.FloorToInt(animTimer * framesPerSecond);

        if (!IsGrounded)
        {
            var s = rb.linearVelocity.y > 0f ? jumpSprite : fallSprite;
            if (s != null) spriteRenderer.sprite = s;
        }
        else if (Mathf.Abs(rb.linearVelocity.x) > 0.3f && runFrames != null && runFrames.Length > 0)
        {
            spriteRenderer.sprite = runFrames[frame % runFrames.Length];
        }
        else if (idleFrames != null && idleFrames.Length > 0)
        {
            int idleFrame = Mathf.FloorToInt(animTimer * 2f);
            spriteRenderer.sprite = idleFrames[idleFrame % idleFrames.Length];
        }
    }

    /// <summary>Empuje al recibir daño; bloquea el control un instante.</summary>
    public void Knockback(Vector2 sourcePosition, float force = 7f, float duration = 0.25f)
    {
        float dx = transform.position.x - sourcePosition.x;
        float dir = Mathf.Abs(dx) < 0.05f ? -FacingDirection : Mathf.Sign(dx);
        isPlayerJumping = false;
        rb.linearVelocity = new Vector2(dir * force, force * 0.9f);
        knockbackTimer = duration;
    }

    public void SetControl(bool enabled)
    {
        ControlEnabled = enabled;
        if (!enabled)
        {
            inputX = 0f;
            jumpBufferCounter = 0f;
            isPlayerJumping = false;
        }
    }

    public void ResetMotion()
    {
        rb.linearVelocity = Vector2.zero;
        knockbackTimer = 0f;
        coyoteCounter = 0f;
        jumpBufferCounter = 0f;
        isPlayerJumping = false;
    }

    void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(groundCheck.position, groundCheckSize);
    }
}
