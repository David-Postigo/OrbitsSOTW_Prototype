
using UnityEngine;
using UnityEngine.SceneManagement;
using System;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(PlanetGravity))]
public class PlayerHealth : MonoBehaviour
{
    [Header("Vida del jugador")]
    [Min(1)]
    public int maxHealth = 3;

    [Header("Invulnerabilidad")]
    public float invulnerabilityTime = 1.5f;

    [Header("Knockback")]
    public float knockbackForce = 8f;
    public float knockbackUpForce = 3f;
    public float knockbackDuration = 0.3f;

    private int currentHealth;
    private float nextDamageTime;
    private float knockbackEndTime;

    private bool isDead;

    private Rigidbody rb;
    private PlanetGravity planetGravity;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsDead => isDead;

    public bool IsInvulnerable =>
        Time.time < nextDamageTime;

    public bool IsKnockedBack =>
        Time.time < knockbackEndTime;

    public event Action<int> OnHealthChanged;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        planetGravity = GetComponent<PlanetGravity>();

        currentHealth = maxHealth;
    }

    // ========================================
    // DAÑO DE OBSTACULOS
    // ========================================

    public void TakeDamage(
        int amount,
        Vector3 damageSource)
    {
        if (!RemoveHealth(amount))
            return;

        if (isDead)
            return;

        ApplyKnockback(damageSource);
    }

    // ========================================
    // DAÑO POR PERDERSE EN EL ESPACIO
    // ========================================

    public void TakeDamage(int amount = 1)
    {
        if (!RemoveHealth(amount))
            return;

        if (isDead)
            return;

        knockbackEndTime = 0f;

        planetGravity.ResetPlayer();
    }

    // ========================================
    // QUITAR VIDA
    // ========================================

    private bool RemoveHealth(int amount)
    {
        if (isDead ||
            IsInvulnerable ||
            amount <= 0)
        {
            return false;
        }

        currentHealth = Mathf.Max(
            currentHealth - amount,
            0
        );

        nextDamageTime =
            Time.time + invulnerabilityTime;

        OnHealthChanged?.Invoke(currentHealth);

        Debug.Log(
            "Vida restante: " + currentHealth
        );

        if (currentHealth <= 0)
        {
            Die();
        }

        return true;
    }

    // ========================================
    // RETROCESO
    // ========================================

    private void ApplyKnockback(
        Vector3 damageSource)
    {
        // Arriba respecto a la gravedad actual.
        Vector3 up = planetGravity.GravityUp;

        // Direccion contraria al obstaculo.
        Vector3 direction =
            rb.position - damageSource;

        // Proyectar sobre la superficie.
        direction = Vector3.ProjectOnPlane(
            direction,
            up
        );

        // Direccion alternativa.
        if (direction.sqrMagnitude < 0.001f)
        {
            direction = Vector3.ProjectOnPlane(
                -transform.forward,
                up
            );
        }

        if (direction.sqrMagnitude < 0.001f)
        {
            direction = Vector3.Cross(
                up,
                Mathf.Abs(
                    Vector3.Dot(up, Vector3.right)
                ) < 0.9f
                    ? Vector3.right
                    : Vector3.forward
            );
        }

        direction.Normalize();

        knockbackEndTime =
            Time.time + knockbackDuration;

        // Conservar la velocidad orbital.
        Vector3 platformVelocity =
            planetGravity.PlatformVelocity;

        rb.linearVelocity = platformVelocity;

        // Empuje horizontal y vertical.
        Vector3 impulse =
            direction * knockbackForce +
            up * knockbackUpForce;

        rb.AddForce(
            impulse,
            ForceMode.VelocityChange
        );

        Debug.Log("Knockback aplicado");
    }

    // ========================================
    // RECUPERAR VIDA
    // ========================================

    public void Heal(int amount = 1)
    {
        if (isDead || amount <= 0)
            return;

        currentHealth = Mathf.Min(
            currentHealth + amount,
            maxHealth
        );

        OnHealthChanged?.Invoke(currentHealth);
    }

    // ========================================
    // CANCELAR RETROCESO
    // ========================================

    public void CancelKnockback()
    {
        knockbackEndTime = 0f;
    }

    // ========================================
    // MORIR Y REINICIAR NIVEL
    // ========================================

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        Debug.Log("Game Over");

        RestartLevel();
    }

    public void RestartLevel()
    {
        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name
        );
    }
}
