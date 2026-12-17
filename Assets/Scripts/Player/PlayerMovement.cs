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
    public float acceleration = 60f;
    public float deceleration = 55f;
    public float rotationSpeed = 720f;

    [Header("Control aereo")]
    public float airAcceleration = 0.8f;
    public float wallAcceleration = 25f;

    [Header("Deteccion de suelo")]
    public float groundDistance = 1.2f;
    public float groundRadius = 0.3f;
    public LayerMask groundLayer;
    public float groundProbeTolerance = 0.12f;
    public float coyoteTime = 0.15f;

    [Header("Pendientes")]
    [Range(0f, 89f)]
    public float maxSlopeAngle = 80f;
    public float groundStickForce = 0.15f;
    public float groundDetachSpeed = 2.5f;

    [Header("Ground Snap")]
    public bool enableGroundSnap = true;
    public float groundSnapDistance = 0.45f;
    public float groundSnapSpeed = 5f;
    public float groundSnapTime = 0.2f;
    public float maxSnapUpSpeed = 4f;

    [Header("Input")]
    public float deadZone = 0.1f;

    private Rigidbody rb;
    private CapsuleCollider capsule;
    private PlanetGravity planetGravity;
    private PlayerHealth playerHealth;
    private InputSystem_Actions inputs;

    private Vector2 moveInput;
    private Vector3 cameraForward;

    private Vector3 groundNormal;
    private Vector3 contactNormal;

    private float contactAlignment = -1f;

    private bool touchingSurface;
    private bool actualGroundContact;

    private float lastGroundedTime =
        float.NegativeInfinity;

    private float ignoreGroundUntil;

    private PlanetSurface previousPlanet;
    private bool previousPlatformMode;
    private bool previousInversion;
    private Vector3 previousUp;

    private readonly RaycastHit[] hits =
        new RaycastHit[32];

    public bool IsGrounded { get; private set; }
    public float MoveAmount { get; private set; }
    public float CurrentSpeed { get; private set; }
    public float VerticalSpeed { get; private set; }

    public float MoveX => moveInput.x;
    public float MoveY => moveInput.y;

    public bool CanUseGroundJump =>
        Time.time >= ignoreGroundUntil &&
        (
            IsGrounded ||
            Time.time - lastGroundedTime <= coyoteTime
        );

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
        capsule = GetComponent<CapsuleCollider>();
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
        ResetGroundState();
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

    // Detectar contactos fisicos

    private void OnCollisionEnter(Collision collision)
    {
        ReadContacts(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
        ReadContacts(collision);
    }

    private bool IsGroundCollider(Collider col)
    {
        if (col == null ||
            col.isTrigger ||
            col.attachedRigidbody == rb)
        {
            return false;
        }

        if (planetGravity.IsOnPlatform)
        {
            return planetGravity
                .IsCurrentPlatformCollider(col);
        }

        return (
            groundLayer.value &
            (1 << col.gameObject.layer)
        ) != 0;
    }

    private void ReadContacts(Collision collision)
    {
        if (!isActiveAndEnabled ||
            !IsGroundCollider(collision.collider))
        {
            return;
        }

        Vector3 up = planetGravity.GravityUp;

        for (int i = 0; i < collision.contactCount; i++)
        {
            Vector3 normal =
                collision.GetContact(i).normal;

            float alignment = Vector3.Dot(normal, up);

            touchingSurface = true;

            if (alignment > contactAlignment)
            {
                contactAlignment = alignment;
                contactNormal = normal;
            }
        }
    }

    private void ResetGroundState()
    {
        IsGrounded = false;
        actualGroundContact = false;

        lastGroundedTime = float.NegativeInfinity;

        contactAlignment = -1f;
        touchingSurface = false;
    }

    // Proteger el impulso del salto

    public void NotifyJump()
    {
        ResetGroundState();

        ignoreGroundUntil = Time.time + 0.18f;
    }

    // Movimiento fisico

    private void FixedUpdate()
    {
        Vector3 up = planetGravity.GravityUp;

        if (!planetGravity.HasActiveGravity ||
            planetGravity.currentPlanet == null)
        {
            ResetGroundState();
            ClearMovementInput();

            CurrentSpeed =
                rb.linearVelocity.magnitude;

            VerticalSpeed = Vector3.Dot(
                rb.linearVelocity,
                up
            );

            return;
        }

        // Detectar cambios de gravedad

        bool changedMode =
            previousPlanet != planetGravity.currentPlanet ||
            previousPlatformMode != planetGravity.IsOnPlatform ||
            previousInversion != planetGravity.IsGravityInverted ||
            (
                previousUp.sqrMagnitude > 0.1f &&
                Vector3.Dot(previousUp, up) < 0.5f
            );

        if (changedMode)
        {
            ResetGroundState();

            ignoreGroundUntil =
                Time.time + 0.08f;
        }

        previousPlanet = planetGravity.currentPlanet;
        previousPlatformMode = planetGravity.IsOnPlatform;
        previousInversion = planetGravity.IsGravityInverted;
        previousUp = up;

        Vector3 platformVelocity =
            planetGravity.PlatformVelocity;

        Vector3 relativeVelocity =
            rb.linearVelocity - platformVelocity;

        CurrentSpeed = Vector3.ProjectOnPlane(
            relativeVelocity,
            up
        ).magnitude;

        VerticalSpeed = Vector3.Dot(
            relativeVelocity,
            up
        );

        if (MovementLocked)
        {
            ResetGroundState();
            ClearMovementInput();
            return;
        }

        bool nearWall = touchingSurface;

        // Detectar suelo y distancia al terreno

        DetectGround(
            up,
            relativeVelocity,
            out bool foundGround,
            out float groundGap
        );

        contactAlignment = -1f;
        touchingSurface = false;

        Vector3 direction =
            GetMovementDirection(up);

        Vector3 finalVelocity;

        if (actualGroundContact)
        {
            finalVelocity = CalculateGroundMovement(
                direction,
                relativeVelocity
            );
        }
        else
        {
            bool canSnap =
                enableGroundSnap &&
                !planetGravity.IsOnPlatform &&
                foundGround &&
                Time.time >= ignoreGroundUntil &&
                Time.time - lastGroundedTime
                    <= groundSnapTime &&
                Vector3.Dot(relativeVelocity, up)
                    <= maxSnapUpSpeed &&
                groundGap <= groundSnapDistance;

            finalVelocity = CalculateAirMovement(
                direction,
                relativeVelocity,
                up,
                nearWall,
                canSnap
            );

            if (canSnap)
            {
                finalVelocity = ApplyGroundSnap(
                    finalVelocity,
                    up,
                    groundGap
                );
            }
        }

        rb.linearVelocity =
            finalVelocity + platformVelocity;

        CurrentSpeed = Vector3.ProjectOnPlane(
            finalVelocity,
            actualGroundContact ? groundNormal : up
        ).magnitude;

        VerticalSpeed = Vector3.Dot(
            finalVelocity,
            up
        );
    }

    // Calcular direccion respecto a la camara

    private Vector3 GetMovementDirection(Vector3 up)
    {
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

        return Vector3.ClampMagnitude(
            forward * moveInput.y +
            right * moveInput.x,
            1f
        );
    }

    // Movimiento sobre pendientes

    private Vector3 CalculateGroundMovement(
        Vector3 direction,
        Vector3 velocity)
    {
        Vector3 tangent = Vector3.ProjectOnPlane(
            direction,
            groundNormal
        );

        if (tangent.sqrMagnitude > 0.0001f)
        {
            tangent =
                tangent.normalized *
                direction.magnitude;
        }

        Vector3 targetVelocity =
            tangent * speed;

        Vector3 surfaceVelocity =
            Vector3.ProjectOnPlane(
                velocity,
                groundNormal
            );

        float control =
            MoveAmount > 0.01f
                ? acceleration
                : deceleration;

        surfaceVelocity = Vector3.MoveTowards(
            surfaceVelocity,
            targetVelocity,
            control * Time.fixedDeltaTime
        );

        // Evitar rebotes entre poligonos

        float normalSpeed = Vector3.Dot(
            velocity,
            groundNormal
        );

        normalSpeed = Mathf.Clamp(
            normalSpeed,
            -groundStickForce,
            0f
        );

        return surfaceVelocity +
               groundNormal * normalSpeed;
    }

    // Movimiento en el aire

    private Vector3 CalculateAirMovement(
        Vector3 direction,
        Vector3 velocity,
        Vector3 up,
        bool nearWall,
        bool snapping)
    {
        Vector3 vertical = Vector3.Project(
            velocity,
            up
        );

        Vector3 horizontal = Vector3.ProjectOnPlane(
            velocity,
            up
        );

        if (MoveAmount > 0.01f)
        {
            float control = airAcceleration;

            if (IsGrounded || snapping)
            {
                control = acceleration;
            }
            else if (nearWall &&
                     Time.time >= ignoreGroundUntil)
            {
                control = wallAcceleration;
            }

            horizontal = Vector3.MoveTowards(
                horizontal,
                direction * speed,
                control * Time.fixedDeltaTime
            );
        }
        else if (IsGrounded || snapping)
        {
            horizontal = Vector3.MoveTowards(
                horizontal,
                Vector3.zero,
                deceleration * Time.fixedDeltaTime
            );
        }

        return vertical + horizontal;
    }

    // Recuperar contacto con el terreno

    private Vector3 ApplyGroundSnap(
        Vector3 velocity,
        Vector3 up,
        float gap)
    {
        float verticalSpeed = Vector3.Dot(
            velocity,
            up
        );

        float desiredFallSpeed = Mathf.Min(
            groundSnapSpeed,
            Mathf.Max(
                0f,
                gap / Time.fixedDeltaTime
            )
        );

        float correctedSpeed = Mathf.Min(
            verticalSpeed,
            -desiredFallSpeed
        );

        return velocity +
               up * (correctedSpeed - verticalSpeed);
    }

    // Detectar suelo

    private void DetectGround(
        Vector3 up,
        Vector3 velocity,
        out bool foundGround,
        out float groundGap)
    {
        IsGrounded = false;
        actualGroundContact = false;

        foundGround = false;
        groundGap = float.PositiveInfinity;

        groundNormal = up;

        if (Time.time < ignoreGroundUntil)
            return;

        float minDot = Mathf.Cos(
            maxSlopeAngle * Mathf.Deg2Rad
        );

        // Priorizar contactos fisicos

        if (contactAlignment >= minDot &&
            Vector3.Dot(
                velocity,
                contactNormal
            ) <= groundDetachSpeed)
        {
            groundNormal =
                contactNormal.normalized;

            IsGrounded = true;
            actualGroundContact = true;

            foundGround = true;
            groundGap = 0f;

            lastGroundedTime = Time.time;

            return;
        }

        // Buscar terreno cerca de la capsula

        GetGroundProbe(
            up,
            out Vector3 origin,
            out float radius,
            out float skin
        );

        float lift = Mathf.Max(
            0.06f,
            groundProbeTolerance
        );

        float searchDistance = Mathf.Max(
            groundProbeTolerance,
            groundSnapDistance
        );

        origin += up * lift;

        int mask =
            planetGravity.IsOnPlatform
                ? ~0
                : groundLayer.value;

        int count = Physics.SphereCastNonAlloc(
            origin,
            radius,
            -up,
            hits,
            lift + searchDistance +
                skin / Mathf.Max(minDot, 0.05f),
            mask,
            QueryTriggerInteraction.Ignore
        );

        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hits[i];

            if (!IsGroundCollider(hit.collider))
                continue;

            float alignment = Vector3.Dot(
                hit.normal,
                up
            );

            if (alignment < minDot)
                continue;

            float gap = Mathf.Max(
                0f,
                hit.distance - lift -
                skin / Mathf.Max(alignment, 0.05f)
            );

            if (gap >= groundGap)
                continue;

            groundGap = gap;
            groundNormal = hit.normal.normalized;
            foundGround = true;
        }

        if (!foundGround)
            return;

        // Permitir salto cerca del suelo

        if (groundGap <= groundProbeTolerance &&
            Vector3.Dot(
                velocity,
                groundNormal
            ) <= groundDetachSpeed)
        {
            IsGrounded = true;

            lastGroundedTime = Time.time;
        }
    }

    // Adaptar deteccion al tamano del jugador

    private void GetGroundProbe(
        Vector3 up,
        out Vector3 origin,
        out float radius,
        out float skin)
    {
        radius = Mathf.Max(
            0.01f,
            groundRadius
        );

        skin = 0f;

        origin =
            rb.position -
            up * Mathf.Max(
                0f,
                groundDistance - radius
            );

        if (capsule == null ||
            !capsule.enabled)
        {
            return;
        }

        Vector3 scale =
            capsule.transform.lossyScale;

        Vector3 absoluteScale = new Vector3(
            Mathf.Abs(scale.x),
            Mathf.Abs(scale.y),
            Mathf.Abs(scale.z)
        );

        Vector3 localAxis =
            capsule.direction == 0
                ? Vector3.right
                : capsule.direction == 1
                    ? Vector3.up
                    : Vector3.forward;

        Vector3 axis =
            rb.rotation * localAxis;

        float axisScale =
            capsule.direction == 0
                ? absoluteScale.x
                : capsule.direction == 1
                    ? absoluteScale.y
                    : absoluteScale.z;

        float radialScale =
            capsule.direction == 0
                ? Mathf.Max(
                    absoluteScale.y,
                    absoluteScale.z
                )
                : capsule.direction == 1
                    ? Mathf.Max(
                        absoluteScale.x,
                        absoluteScale.z
                    )
                    : Mathf.Max(
                        absoluteScale.x,
                        absoluteScale.y
                    );

        float capsuleRadius =
            capsule.radius * radialScale;

        float halfSegment = Mathf.Max(
            0f,
            capsule.height * axisScale * 0.5f -
            capsuleRadius
        );

        Vector3 center =
            rb.position +
            rb.rotation * Vector3.Scale(
                capsule.center,
                scale
            );

        float alignment = Vector3.Dot(
            axis,
            up
        );

        origin = center -
                 axis *
                 halfSegment *
                 Mathf.Sign(alignment);

        skin = Mathf.Min(
            0.025f,
            capsuleRadius * 0.1f
        );

        radius = Mathf.Max(
            0.01f,
            capsuleRadius - skin
        );
    }

    // Rotacion visual

    private void LateUpdate()
    {
        if (MovementLocked ||
            playerModel == null ||
            playerModel == transform ||
            playerModel.parent == null ||
            MoveAmount < 0.01f ||
            cameraForward.sqrMagnitude < 0.001f)
        {
            return;
        }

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

    // Visualizar deteccion de suelo

    private void OnDrawGizmosSelected()
    {
        Vector3 direction =
            Application.isPlaying &&
            planetGravity != null
                ? planetGravity.GravityDirection
                : -transform.up;

        Gizmos.color =
            IsGrounded ? Color.green : Color.red;

        Gizmos.DrawLine(
            transform.position,
            transform.position +
            direction * groundDistance
        );

        Gizmos.DrawWireSphere(
            transform.position +
            direction * Mathf.Max(
                0f,
                groundDistance - groundRadius
            ),
            groundRadius
        );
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