
using UnityEngine;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(PlayerMovement))]
[RequireComponent(typeof(PlanetGravity))]
public class PlayerAnimation : MonoBehaviour
{
    [Header("Referencias")]
    public Animator animator;

    [Header("Suavizado de animaciones")]
    [Min(0.01f)]
    public float startSmoothTime = 0.15f;

    [Min(0.01f)]
    public float stopSmoothTime = 0.25f;

    [Min(0.01f)]
    public float directionSmoothTime = 0.18f;

    [Header("Estabilidad")]
    [Range(0f, 0.5f)]
    public float deadZone = 0.1f;

    public float groundedGraceTime = 0.1f;

    private PlayerMovement movement;
    private PlanetGravity planetGravity;

    private Vector2 currentDirection;
    private Vector2 directionVelocity;

    private float currentSpeed;
    private float speedVelocity;

    private float lastGroundedTime =
        float.NegativeInfinity;

    private static readonly int SpeedHash =
        Animator.StringToHash("Speed");

    private static readonly int MoveXHash =
        Animator.StringToHash("MoveX");

    private static readonly int MoveYHash =
        Animator.StringToHash("MoveY");

    private static readonly int GroundedHash =
        Animator.StringToHash("Grounded");

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        planetGravity = GetComponent<PlanetGravity>();

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (animator == null)
        {
            Debug.LogError("No se encuentra el Animator.");
            enabled = false;
            return;
        }

        animator.applyRootMotion = false;
    }

    void Update()
    {
        UpdateMovement();
        UpdateGrounded();
    }

    // ========================================
    // ANIMACIONES DE MOVIMIENTO
    // ========================================

    void UpdateMovement()
    {
        Vector2 targetDirection = new Vector2(
            movement.MoveX,
            movement.MoveY
        );

        targetDirection = Vector2.ClampMagnitude(
            targetDirection,
            1f
        );

        if (targetDirection.magnitude < deadZone)
        {
            targetDirection = Vector2.zero;
        }

        bool isMoving =
            targetDirection.sqrMagnitude > 0.0001f;

        float targetSpeed = isMoving
            ? 1f
            : 0f;

        // Elegir el tiempo de suavizado.
        float smoothTime;

        if (!isMoving)
        {
            smoothTime = stopSmoothTime;
        }
        else if (currentDirection.magnitude < 0.1f)
        {
            smoothTime = startSmoothTime;
        }
        else
        {
            smoothTime = directionSmoothTime;
        }

        // Suavizar las direcciones.
        currentDirection = Vector2.SmoothDamp(
            currentDirection,
            targetDirection,
            ref directionVelocity,
            smoothTime,
            Mathf.Infinity,
            Time.deltaTime
        );

        currentDirection = Vector2.ClampMagnitude(
            currentDirection,
            1f
        );

        // Suavizar la velocidad.
        currentSpeed = Mathf.SmoothDamp(
            currentSpeed,
            targetSpeed,
            ref speedVelocity,
            isMoving
                ? startSmoothTime
                : stopSmoothTime,
            Mathf.Infinity,
            Time.deltaTime
        );

        // Evitar valores numericos residuales.
        if (Mathf.Abs(
            currentDirection.x - targetDirection.x
        ) < 0.001f)
        {
            currentDirection.x = targetDirection.x;
            directionVelocity.x = 0f;
        }

        if (Mathf.Abs(
            currentDirection.y - targetDirection.y
        ) < 0.001f)
        {
            currentDirection.y = targetDirection.y;
            directionVelocity.y = 0f;
        }

        if (Mathf.Abs(
            currentSpeed - targetSpeed
        ) < 0.001f)
        {
            currentSpeed = targetSpeed;
            speedVelocity = 0f;
        }

        // Enviar valores al Animator.
        animator.SetFloat(
            MoveXHash,
            currentDirection.x
        );

        animator.SetFloat(
            MoveYHash,
            currentDirection.y
        );

        animator.SetFloat(
            SpeedHash,
            currentSpeed
        );
    }

    // ========================================
    // ANIMACION DE FLOATING
    // ========================================

    void UpdateGrounded()
    {
        if (movement.IsGrounded)
        {
            lastGroundedTime = Time.time;
        }

        bool grounded =
            movement.IsGrounded ||
            Time.time - lastGroundedTime
                <= groundedGraceTime;

        // Al invertir la gravedad,
        // activar Floating al abandonar el suelo.
        if (planetGravity.IsGravityInverted &&
            !movement.IsGrounded)
        {
            grounded = false;
        }

        animator.SetBool(
            GroundedHash,
            grounded
        );
    }
}
