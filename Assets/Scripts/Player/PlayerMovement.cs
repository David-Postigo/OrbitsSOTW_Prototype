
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
    public float airAcceleration = 0.8f;

    [Header("Deteccion de suelo")]
    public float groundDistance = 1.2f;
    public float groundRadius = 0.25f;
    public LayerMask groundLayer;

    [Header("Pendientes")]
    [Range(0f, 85f)]
    public float maxSlopeAngle = 65f;
    public float groundStickForce = 0.8f;
    public float groundDetachSpeed = 1.5f;

    [Header("Input")]
    public float deadZone = 0.1f;

    private Rigidbody rb;
    private PlanetGravity planetGravity;
    private PlayerHealth playerHealth;
    private InputSystem_Actions inputs;

    private Vector2 moveInput;
    private Vector3 cameraForward;
    private Vector3 groundNormal;

    public bool IsGrounded { get; private set; }
    public float MoveAmount { get; private set; }
    public float CurrentSpeed { get; private set; }
    public float VerticalSpeed { get; private set; }

    public float MoveX => moveInput.x;
    public float MoveY => moveInput.y;

    private bool MovementLocked =>
        !planetGravity.CanControlMovement ||
        (
            playerHealth != null &&
            (
                playerHealth.IsKnockedBack ||
                playerHealth.IsDead
            )
        );

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        planetGravity = GetComponent<PlanetGravity>();
        playerHealth = GetComponent<PlayerHealth>();

        inputs = new InputSystem_Actions();

        if (cameraTransform == null &&
            Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
    }

    private void OnEnable()
    {
        inputs.Enable();
    }

    private void OnDisable()
    {
        inputs.Disable();
        ClearMovementInput();
    }

    // Leer movimiento

    private void Update()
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

    private void ClearMovementInput()
    {
        moveInput = Vector2.zero;
        MoveAmount = 0f;
    }

    // Movimiento fisico

    private void FixedUpdate()
    {
        // Conservar inercia en el espacio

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

            return;
        }

        if (planetGravity.currentPlanet == null)
        {
            IsGrounded = false;
            return;
        }

        Vector3 up = planetGravity.GravityUp;

        Vector3 gravityDir =
            planetGravity.GravityDirection;

        Vector3 platformVelocity =
            planetGravity.PlatformVelocity;

        Vector3 relativeVelocity =
            rb.linearVelocity - platformVelocity;

        // Detectar suelo

        DetectGround(
            up,
            gravityDir,
            relativeVelocity
        );

        CurrentSpeed = Vector3.ProjectOnPlane(
            relativeVelocity,
            up
        ).magnitude;

        VerticalSpeed = Vector3.Dot(
            relativeVelocity,
            up
        );

        // Bloquear movimiento durante dano

        if (MovementLocked)
        {
            ClearMovementInput();
            return;
        }

        // Calcular direccion de la camara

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

        // Calcular direccion de movimiento

        Vector3 moveDirection =
            forward * moveInput.y +
            right * moveInput.x;

        moveDirection = Vector3.ClampMagnitude(
            moveDirection,
            1f
        );

        Vector3 finalVelocity;

        if (IsGrounded)
        {
            finalVelocity = CalculateGroundMovement(
                moveDirection,
                relativeVelocity,
                up
            );
        }
        else
        {
            finalVelocity = CalculateAirMovement(
                moveDirection,
                relativeVelocity,
                up
            );
        }

        rb.linearVelocity =
            finalVelocity + platformVelocity;

        CurrentSpeed = Vector3.ProjectOnPlane(
            finalVelocity,
            IsGrounded ? groundNormal : up
        ).magnitude;

        VerticalSpeed = Vector3.Dot(
            finalVelocity,
            up
        );
    }

    // Detectar la superficie del terreno

    private void DetectGround(
        Vector3 up,
        Vector3 gravityDir,
        Vector3 relativeVelocity)
    {
        IsGrounded = false;
        groundNormal = up;

        if (planetGravity.IsOnPlatform)
        {
            IsGrounded = true;
            return;
        }

        RaycastHit hit;

        bool foundGround = Physics.Raycast(
            rb.position,
            gravityDir,
            out hit,
            groundDistance,
            groundLayer,
            QueryTriggerInteraction.Ignore
        );

        // Ampliar la deteccion en los bordes

        if (!foundGround)
        {
            float castRadius = Mathf.Max(
                0.01f,
                groundRadius
            );

            float castDistance = Mathf.Max(
                0.01f,
                groundDistance - castRadius
            );

            foundGround = Physics.SphereCast(
                rb.position,
                castRadius,
                gravityDir,
                out hit,
                castDistance,
                groundLayer,
                QueryTriggerInteraction.Ignore
            );
        }

        if (!foundGround)
            return;

        // Comprobar inclinacion del terreno

        float slopeAngle = Vector3.Angle(
            hit.normal,
            up
        );

        if (slopeAngle > maxSlopeAngle)
            return;

        // Evitar cancelar el impulso de salto

        float separationSpeed = Vector3.Dot(
            relativeVelocity,
            hit.normal
        );

        if (separationSpeed > groundDetachSpeed)
            return;

        groundNormal = hit.normal.normalized;
        IsGrounded = true;
    }

    // Movimiento sobre el terreno

    private Vector3 CalculateGroundMovement(
        Vector3 moveDirection,
        Vector3 relativeVelocity,
        Vector3 up)
    {
        // Adaptar movimiento a la pendiente

        Vector3 slopeDirection =
            Vector3.ProjectOnPlane(
                moveDirection,
                groundNormal
            );

        if (slopeDirection.sqrMagnitude > 0.001f)
        {
            slopeDirection =
                slopeDirection.normalized *
                moveDirection.magnitude;
        }

        Vector3 targetVelocity =
            slopeDirection * speed;

        Vector3 surfaceVelocity =
            Vector3.ProjectOnPlane(
                relativeVelocity,
                groundNormal
            );

        float smoothSpeed =
            MoveAmount > 0.01f
                ? acceleration
                : deceleration;

        surfaceVelocity = Vector3.MoveTowards(
            surfaceVelocity,
            targetVelocity,
            smoothSpeed * Time.fixedDeltaTime
        );

        // Conservar comportamiento de plataformas

        if (planetGravity.IsOnPlatform)
        {
            Vector3 verticalVelocity =
                Vector3.Project(
                    relativeVelocity,
                    up
                );

            return surfaceVelocity +
                   verticalVelocity;
        }

        // Mantener contacto con el suelo

        Vector3 stickVelocity =
            -groundNormal * groundStickForce;

        return surfaceVelocity + stickVelocity;
    }

    // Movimiento en el aire

    private Vector3 CalculateAirMovement(
        Vector3 moveDirection,
        Vector3 relativeVelocity,
        Vector3 up)
    {
        Vector3 verticalVelocity =
            Vector3.Project(
                relativeVelocity,
                up
            );

        Vector3 horizontalVelocity =
            Vector3.ProjectOnPlane(
                relativeVelocity,
                up
            );

        if (MoveAmount > 0.01f)
        {
            Vector3 targetVelocity =
                moveDirection * speed;

            horizontalVelocity =
                Vector3.MoveTowards(
                    horizontalVelocity,
                    targetVelocity,
                    airAcceleration *
                    Time.fixedDeltaTime
                );
        }

        return verticalVelocity +
               horizontalVelocity;
    }

    // Rotacion visual

    private void LateUpdate()
    {
        if (MovementLocked)
            return;

        RotateModel();
    }

    private void RotateModel()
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

    // Visualizar deteccion del suelo

    private void OnDrawGizmosSelected()
    {
        Vector3 direction =
            Application.isPlaying &&
            planetGravity != null
                ? planetGravity.GravityDirection
                : -transform.up;

        Vector3 checkPosition =
            transform.position +
            direction * Mathf.Max(
                0f,
                groundDistance - groundRadius
            );

        Gizmos.color =
            IsGrounded ? Color.green : Color.red;

        Gizmos.DrawLine(
            transform.position,
            transform.position +
            direction * groundDistance
        );

        Gizmos.DrawWireSphere(
            checkPosition,
            groundRadius
        );

        if (Application.isPlaying && IsGrounded)
        {
            Gizmos.color = Color.cyan;

            Gizmos.DrawRay(
                checkPosition,
                groundNormal
            );
        }
    }

    private void OnDestroy()
    {
        if (inputs != null)
        {
            inputs.Disable();
            inputs.Dispose();
        }
    }
}
