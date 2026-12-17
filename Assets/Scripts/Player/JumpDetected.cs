using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(PlanetGravity))]
[RequireComponent(typeof(PlayerMovement))]
[DefaultExecutionOrder(10)]
public class JumpDetected : MonoBehaviour
{
    [Header("Ground Detection")]
    public bool isgrounded;

    [Header("Jump")]
    public float jumpForce = 7f;
    public float jumpCooldown = 1f;
    public float jumpBuffer = 0.12f;

    [Header("Audio")]
    public AudioSource audioSource;

    public AudioClip jumpSound;
    public AudioClip landingSound;

    [Range(0f, 1f)]
    public float jumpVolume = 1f;

    [Range(0f, 1f)]
    public float landingVolume = 0.7f;

    [Header("Landing")]
    [Min(0f)]
    public float minAirTime = 0.2f;

    private float airTime;
    private float nextJumpTime;

    private float requestedUntil =
        float.NegativeInfinity;

    private InputSystem_Actions inputActions;

    private Rigidbody rb;
    private PlanetGravity planetGravity;
    private PlayerMovement playerMovement;
    private PlayerHealth playerHealth;

    private PlanetSurface previousPlanet;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        planetGravity = GetComponent<PlanetGravity>();
        playerMovement = GetComponent<PlayerMovement>();
        playerHealth = GetComponent<PlayerHealth>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        inputActions = new InputSystem_Actions();
    }

    private void OnEnable()
    {
        inputActions.Enable();

        airTime = 0f;
        previousPlanet = planetGravity.currentPlanet;
    }

    private void OnDisable()
    {
        inputActions.Disable();

        requestedUntil = float.NegativeInfinity;
        airTime = 0f;
    }

    // Comprobar si podemos saltar

    private bool CanJump()
    {
        return !PauseMenu.IsPaused &&
            playerMovement.isActiveAndEnabled &&
            planetGravity.HasActiveGravity &&
            planetGravity.currentPlanet != null &&
            !planetGravity.IsReturningToPlanet &&
            (
                playerHealth == null ||
                (
                    !playerHealth.IsDead &&
                    !playerHealth.IsKnockedBack
                )
            );
    }

    // Leer input

    private void Update()
    {
        if (!CanJump())
        {
            requestedUntil = float.NegativeInfinity;
            return;
        }

        if (inputActions.Player.Jump
            .WasPressedThisFrame())
        {
            requestedUntil = Time.time +
                Mathf.Max(
                    jumpBuffer,
                    Time.fixedDeltaTime
                );
        }
    }

    // Comprobar salto y aterrizaje

    private void FixedUpdate()
    {
        if (PauseMenu.IsPaused ||
            !playerMovement.isActiveAndEnabled)
        {
            return;
        }

        if (playerHealth != null &&
            playerHealth.IsDead)
        {
            airTime = 0f;
            return;
        }

        isgrounded = playerMovement.IsGrounded;

        CheckLanding();

        if (!CanJump())
        {
            requestedUntil = float.NegativeInfinity;
            return;
        }

        if (Time.time > requestedUntil ||
            Time.time < nextJumpTime ||
            !playerMovement.CanUseGroundJump)
        {
            return;
        }

        requestedUntil = float.NegativeInfinity;

        Jump();
    }

    // Detectar aterrizaje

    private void CheckLanding()
    {
        // Reiniciar deteccion al cambiar de planeta

        if (previousPlanet != planetGravity.currentPlanet)
        {
            previousPlanet = planetGravity.currentPlanet;
            airTime = 0f;
            return;
        }

        // Contar tiempo en el aire

        if (!isgrounded)
        {
            airTime += Time.fixedDeltaTime;
            return;
        }

        // Reproducir sonido al recuperar el suelo

        if (airTime >= minAirTime && airTime > 0f)
        {
            PlayLandingSound();
        }

        airTime = 0f;
    }

    // Saltar contra la gravedad local

    private void Jump()
    {
        Vector3 direction =
            planetGravity.GravityUp.normalized;

        Vector3 relativeVelocity =
            rb.linearVelocity -
            planetGravity.PlatformVelocity;

        float verticalSpeed = Vector3.Dot(
            relativeVelocity,
            direction
        );

        if (verticalSpeed < 0f)
        {
            rb.linearVelocity -=
                direction * verticalSpeed;
        }

        playerMovement.NotifyJump();

        rb.AddForce(
            direction * jumpForce,
            ForceMode.Impulse
        );

        PlayJumpSound();

        isgrounded = false;
        airTime = 0f;

        nextJumpTime =
            Time.time + jumpCooldown;
    }

    // Reproducir sonido de salto

    private void PlayJumpSound()
    {
        if (audioSource == null || jumpSound == null)
            return;

        audioSource.PlayOneShot(
            jumpSound,
            jumpVolume
        );
    }

    // Reproducir sonido de aterrizaje

    private void PlayLandingSound()
    {
        if (audioSource == null || landingSound == null)
            return;

        audioSource.PlayOneShot(
            landingSound,
            landingVolume
        );
    }

    // Limpieza

    private void OnDestroy()
    {
        if (inputActions != null)
        {
            inputActions.Disable();
            inputActions.Dispose();
        }
    }
}