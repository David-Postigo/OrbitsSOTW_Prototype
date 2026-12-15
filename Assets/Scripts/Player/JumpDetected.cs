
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

    private float nextJumpTime;
    private bool jumpRequested;

    private InputSystem_Actions inputActions;

    private Rigidbody rb;
    private PlanetGravity planetGravity;
    private PlayerMovement playerMovement;
    private PlayerHealth playerHealth;

    // REFERENCIAS


    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        planetGravity =
            GetComponent<PlanetGravity>();

        playerMovement =
            GetComponent<PlayerMovement>();

        playerHealth =
            GetComponent<PlayerHealth>();

        inputActions = new InputSystem_Actions();

        nextJumpTime = 0f;
    }

    private void OnEnable()
    {
        inputActions.Enable();
    }

    private void OnDisable()
    {
        inputActions.Disable();
        jumpRequested = false;
    }


    // COMPROBAR SI PODEMOS SALTAR


    private bool CanJump()
    {
        if (PauseMenu.IsPaused)
            return false;

        if (!planetGravity.HasActiveGravity)
            return false;

        if (planetGravity.currentPlanet == null)
            return false;

        if (planetGravity.IsOnPlatform)
            return false;

        if (planetGravity.IsReturningToPlanet)
            return false;

        if (playerHealth != null &&
            (
                playerHealth.IsDead ||
                playerHealth.IsKnockedBack
            ))
        {
            return false;
        }

        return true;
    }


    // INPUT

    private void Update()
    {
        if (!CanJump())
        {
            jumpRequested = false;
            return;
        }

        if (inputActions.Player.Jump
            .WasPressedThisFrame())
        {
            jumpRequested = true;
        }
    }

  
    // FISICAS


    private void FixedUpdate()
    {
        // Usar la deteccion de suelo
        // de PlayerMovement.

        isgrounded = playerMovement.IsGrounded;

        if (!jumpRequested)
            return;

        jumpRequested = false;

        if (!CanJump())
            return;

        if (!isgrounded)
            return;

        if (Time.time < nextJumpTime)
            return;

        Jump();
    }


    // SALTO


    private void Jump()
    {
        // Direccion opuesta a la gravedad actual.
        // Funciona en cualquier planeta.

        Vector3 jumpDirection =
            planetGravity.GravityUp.normalized;

        // Eliminar velocidad hacia el suelo.

        float velocityAlongJump = Vector3.Dot(
            rb.linearVelocity,
            jumpDirection
        );

        if (velocityAlongJump < 0f)
        {
            rb.linearVelocity -=
                jumpDirection * velocityAlongJump;
        }

        // Aplicar fuerza de salto.

        rb.AddForce(
            jumpDirection * jumpForce,
            ForceMode.Impulse
        );

        isgrounded = false;

        nextJumpTime =
            Time.time + jumpCooldown;
    }


    // LIMPIEZA

    private void OnDestroy()
    {
        if (inputActions != null)
        {
            inputActions.Disable();
            inputActions.Dispose();
        }
    }
}
