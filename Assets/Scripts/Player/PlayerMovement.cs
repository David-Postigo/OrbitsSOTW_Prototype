
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(PlanetGravity))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Referencias")]
    public Transform cameraTransform;
    public Transform playerModel;

    [Header("Movimiento")]
    public float speed = 6f;
    public float acceleration = 45f;
    public float deceleration = 55f;

    [Header("Rotacion")]
    public float rotationSpeed = 720f;

    [Header("Control aereo")]
    public float airAcceleration = 5f;

    [Header("Deteccion de suelo")]
    public float groundDistance = 1.2f;
    public LayerMask groundLayer;

    [Header("Input")]
    public float deadZone = 0.1f;

    private Rigidbody rb;
    private PlanetGravity planetGravity;
    private PlayerHealth playerHealth;
    private InputSystem_Actions inputs;

    private Vector2 moveInput;
    private Vector3 cameraForward;

    public bool IsGrounded { get; private set; }
    public float MoveAmount { get; private set; }
    public float CurrentSpeed { get; private set; }
    public float VerticalSpeed { get; private set; }

    public float MoveX => moveInput.x;
    public float MoveY => moveInput.y;

    // ========================================
    // BLOQUEO DE MOVIMIENTO
    // ========================================

    private bool MovementLocked =>
        !planetGravity.CanControlMovement ||
        (
            playerHealth != null &&
            (
                playerHealth.IsKnockedBack ||
                playerHealth.IsDead
            )
        );

    void Awake()
    {
        rb = GetComponent<Rigidbody>();

        planetGravity =
            GetComponent<PlanetGravity>();

        playerHealth =
            GetComponent<PlayerHealth>();

        inputs = new InputSystem_Actions();

        if (cameraTransform == null &&
            Camera.main != null)
        {
            cameraTransform =
                Camera.main.transform;
        }
    }

    void OnEnable()
    {
        inputs.Enable();
    }

    void OnDisable()
    {
        inputs.Disable();

        moveInput = Vector2.zero;
        MoveAmount = 0f;
    }

    // ========================================
    // INPUT
    // ========================================

    void Update()
    {
        if (MovementLocked)
        {
            ClearMovementInput();
            return;
        }

        moveInput =
            inputs.Player.Move.ReadValue<Vector2>();

        if (Mathf.Abs(moveInput.x) < deadZone)
            moveInput.x = 0f;

        if (Mathf.Abs(moveInput.y) < deadZone)
            moveInput.y = 0f;

        moveInput = Vector2.ClampMagnitude(
            moveInput,
            1f
        );

        MoveAmount = moveInput.magnitude;
    }

    void ClearMovementInput()
    {
        moveInput = Vector2.zero;
        MoveAmount = 0f;
    }

    // ========================================
    // MOVIMIENTO FISICO
    // ========================================

    void FixedUpdate()
    {
        // FUERA DE LA ATMOSFERA

        if (!planetGravity.HasActiveGravity)
        {
            IsGrounded = false;

            ClearMovementInput();

            CurrentSpeed =
                rb.linearVelocity.magnitude;

            VerticalSpeed = Vector3.Dot(
                rb.linearVelocity,
                planetGravity.GravityUp
            );

            // No modificar la velocidad.
            // El jugador conserva su inercia.

            return;
        }

        if (planetGravity.currentPlanet == null)
        {
            IsGrounded = false;
            return;
        }

        Vector3 up =
            planetGravity.GravityUp;

        Vector3 gravityDir =
            planetGravity.GravityDirection;

        // DETECCION DEL SUELO

        IsGrounded =
            planetGravity.IsOnPlatform ||
            Physics.Raycast(
                rb.position,
                gravityDir,
                groundDistance,
                groundLayer,
                QueryTriggerInteraction.Ignore
            );

        // VELOCIDAD DE PLATAFORMA

        Vector3 platformVelocity =
            planetGravity.PlatformVelocity;

        Vector3 relativeVelocity =
            rb.linearVelocity -
            platformVelocity;

        CurrentSpeed = Vector3.ProjectOnPlane(
            relativeVelocity,
            up
        ).magnitude;

        VerticalSpeed = Vector3.Dot(
            relativeVelocity,
            up
        );

        // BLOQUEAR MOVIMIENTO DURANTE KNOCKBACK

        if (MovementLocked)
        {
            ClearMovementInput();
            return;
        }

        // REFERENCIA DE CAMARA

        Transform reference =
            cameraTransform != null
                ? cameraTransform
                : transform;

        Vector3 forward = Vector3.ProjectOnPlane(
            reference.forward,
            up
        );

        if (forward.sqrMagnitude < 0.001f)
        {
            forward = Vector3.Cross(
                reference.right,
                up
            );
        }

        if (forward.sqrMagnitude < 0.001f)
        {
            forward = Vector3.ProjectOnPlane(
                transform.forward,
                up
            );
        }

        if (forward.sqrMagnitude < 0.001f)
        {
            forward = Vector3.Cross(
                up,
                Mathf.Abs(
                    Vector3.Dot(up, Vector3.right)
                ) < 0.9f
                    ? Vector3.right
                    : Vector3.forward
            );
        }

        forward.Normalize();

        Vector3 right =
            Vector3.Cross(up, forward).normalized;

        cameraForward = forward;

        // DIRECCION DE MOVIMIENTO

        Vector3 moveDirection =
            forward * moveInput.y +
            right * moveInput.x;

        moveDirection = Vector3.ClampMagnitude(
            moveDirection,
            1f
        );

        Vector3 targetVelocity =
            moveDirection * speed;

        // SEPARAR VELOCIDADES

        Vector3 verticalVelocity =
            Vector3.Project(
                relativeVelocity,
                gravityDir
            );

        Vector3 horizontalVelocity =
            Vector3.ProjectOnPlane(
                relativeVelocity,
                up
            );

        // MOVIMIENTO TERRESTRE

        if (IsGrounded)
        {
            float smoothSpeed =
                MoveAmount > 0.01f
                    ? acceleration
                    : deceleration;

            horizontalVelocity =
                Vector3.MoveTowards(
                    horizontalVelocity,
                    targetVelocity,
                    smoothSpeed * Time.fixedDeltaTime
                );
        }

        // CONTROL AEREO DENTRO DE LA GRAVEDAD

        else if (MoveAmount > 0.01f)
        {
            horizontalVelocity =
                Vector3.MoveTowards(
                    horizontalVelocity,
                    targetVelocity,
                    airAcceleration * Time.fixedDeltaTime
                );
        }

        rb.linearVelocity =
            verticalVelocity +
            horizontalVelocity +
            platformVelocity;

        CurrentSpeed =
            horizontalVelocity.magnitude;
    }

    // ========================================
    // ROTACION VISUAL
    // ========================================

    void LateUpdate()
    {
        if (MovementLocked)
            return;

        RotateModel();
    }

    void RotateModel()
    {
        if (playerModel == null ||
            playerModel == transform ||
            playerModel.parent == null)
        {
            return;
        }

        if (MoveAmount < 0.01f)
            return;

        if (cameraForward.sqrMagnitude < 0.001f)
            return;

        Vector3 localDirection =
            playerModel.parent.InverseTransformDirection(
                cameraForward
            );

        localDirection.y = 0f;

        if (localDirection.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation =
            Quaternion.LookRotation(
                localDirection.normalized,
                Vector3.up
            );

        playerModel.localRotation =
            Quaternion.RotateTowards(
                playerModel.localRotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
    }

    void OnDestroy()
    {
        if (inputs != null)
        {
            inputs.Disable();
            inputs.Dispose();
        }
    }
}
