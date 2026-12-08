using System;
using System.Collections;
using UnityEngine;
using Unity.Cinemachine;

/// <summary>
/// Sistema de salud del pudú: 3 corazones, daño con invulnerabilidad breve,
/// muerte al llegar a 0 (Game Over) y reaparición en el último checkpoint.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    [Header("Salud")]
    public int maxHealth = 3;
    [Tooltip("Segundos de invulnerabilidad después de recibir daño.")]
    public float invulnerableTime = 1f;
    public float blinkInterval = 0.1f;

    public int CurrentHealth { get; private set; }
    public bool IsDead { get; private set; }
    public bool IsInvulnerable => invulnerableTimer > 0f;

    /// <summary>(salud actual, salud máxima)</summary>
    public event Action<int, int> OnHealthChanged;
    public event Action OnDied;
    public event Action OnRespawned;

    PlayerController controller;
    SpriteRenderer spriteRenderer;
    Rigidbody2D rb;
    float invulnerableTimer;
    Coroutine blinkRoutine;

    void Awake()
    {
        controller = GetComponent<PlayerController>();
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        CurrentHealth = maxHealth;
    }

    void Start()
    {
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    void Update()
    {
        if (invulnerableTimer > 0f) invulnerableTimer -= Time.deltaTime;
    }

    /// <summary>Resta salud. Devuelve true si el daño se aplicó.</summary>
    public bool TakeDamage(int amount, Vector2 sourcePosition)
    {
        if (IsDead || IsInvulnerable) return false;

        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

        if (CurrentHealth <= 0)
        {
            Die();
            return true;
        }

        AudioManager.Play(SfxType.Hurt);
        if (controller != null) controller.Knockback(sourcePosition);
        invulnerableTimer = invulnerableTime;
        if (blinkRoutine != null) StopCoroutine(blinkRoutine);
        blinkRoutine = StartCoroutine(Blink());
        return true;
    }

    /// <summary>Muerte inmediata (por ejemplo, caer a la quebrada).</summary>
    public void Kill()
    {
        if (IsDead) return;
        CurrentHealth = 0;
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        Die();
    }

    void Die()
    {
        IsDead = true;
        if (controller != null)
        {
            controller.SetControl(false);
            controller.ResetMotion();
        }
        // Se congela el cuerpo para que no siga cayendo mientras se muestra el Game Over.
        rb.simulated = false;
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
            spriteRenderer.color = new Color(1f, 0.55f, 0.55f, 0.85f);
        }
        AudioManager.Play(SfxType.GameOver);
        OnDied?.Invoke();
    }

    /// <summary>
    /// Reaparición: mueve al pudú al checkpoint activo (o Punto A), restaura la salud
    /// completa, reinicia la física y devuelve el control al jugador.
    /// </summary>
    public void Respawn()
    {
        Vector3 spawn = CheckpointManager.Instance != null
            ? CheckpointManager.Instance.CurrentSpawnPoint
            : transform.position;

        Vector3 delta = spawn - transform.position;
        transform.position = spawn;
        rb.simulated = true;
        if (controller != null)
        {
            controller.ResetMotion();
            controller.SetControl(true);
        }

        // Avisa a Cinemachine del "teletransporte" para que la cámara no haga un barrido.
        foreach (var cam in FindObjectsByType<CinemachineCamera>())
        {
            cam.OnTargetObjectWarped(transform, delta);
        }

        IsDead = false;
        CurrentHealth = maxHealth;
        if (spriteRenderer != null) spriteRenderer.color = Color.white;
        invulnerableTimer = invulnerableTime;
        if (blinkRoutine != null) StopCoroutine(blinkRoutine);
        blinkRoutine = StartCoroutine(Blink());

        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        AudioManager.Play(SfxType.Respawn);
        OnRespawned?.Invoke();
    }

    IEnumerator Blink()
    {
        while (invulnerableTimer > 0f && !IsDead)
        {
            if (spriteRenderer != null) spriteRenderer.enabled = !spriteRenderer.enabled;
            yield return new WaitForSeconds(blinkInterval);
        }
        if (spriteRenderer != null) spriteRenderer.enabled = true;
    }
}
