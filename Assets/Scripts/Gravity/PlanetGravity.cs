
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
[DefaultExecutionOrder(-100)]
public class PlanetGravity : MonoBehaviour
{
    [Header("Planeta inicial")]
    public PlanetSurface currentPlanet;

    [Header("Rotacion")]
    public float rotationSpeed = 12f;

    [Header("Deteccion de planetas")]
    public float detectionRadius = 250f;
    public float searchInterval = 0.1f;
    public LayerMask planetLayer;
    public float switchDistanceMargin = 2f;

    [Header("Plataformas orbitales")]
    public float platformGravity = 20f;
    public float platformGroundDistance = 1.4f;
    public float returnImpulse = 3f;
    public float platformReleaseCooldown = 0.4f;

    private Rigidbody rb;
    private InputSystem_Actions inputActions;
    private PlayerCheckpoint playerCheckpoint;
    private PlayerHealth playerHealth;

    private bool invertedGravity;
    private bool resetting;
    private bool waitingForDestinationGravity;
    private bool returningToPlanet;
    private bool gravityRequested;

    private float searchTimer;
    private float releaseTimer;

    private Vector3 initialPosition;
    private Quaternion initialRotation;
    private PlanetSurface initialPlanet;

    private OrbitalPlatform currentPlatform;
    private Collider platformCollider;
    private Vector3 platformLocalNormal;

    public bool IsOnPlatform =>
        currentPlatform != null;

    public bool IsGravityInverted =>
        invertedGravity;

    public bool IsReturningToPlanet =>
        returningToPlanet;

    // ========================================
    // RADIO GRAVITATORIO
    // ========================================

    public bool IsInsideGravityRadius
    {
        get
        {
            if (currentPlanet == null)
                return false;

            return Vector3.Distance(
                rb.position,
                currentPlanet.transform.position
            ) <= currentPlanet.gravityRadius;
        }
    }

    public bool HasActiveGravity
    {
        get
        {
            if (IsOnPlatform)
                return true;

            if (currentPlanet == null)
                return false;

            return returningToPlanet ||
                IsInsideGravityRadius;
        }
    }

    // Solo invertir dentro de la atmosfera
    // o estando sobre una plataforma.

    public bool CanInvertGravity =>
        IsOnPlatform || IsInsideGravityRadius;

    public bool CanControlMovement =>
        HasActiveGravity;

    // ========================================
    // DIRECCION GRAVITATORIA
    // ========================================

    public Vector3 GravityDirection
    {
        get
        {
            if (IsOnPlatform)
            {
                return -currentPlatform.transform
                    .TransformDirection(
                        platformLocalNormal
                    ).normalized;
            }

            // En el espacio conservar la orientacion.
            if (currentPlanet == null ||
                !HasActiveGravity)
            {
                return -(rb.rotation * Vector3.up);
            }

            Vector3 direction =
                currentPlanet.transform.position -
                rb.position;

            if (direction.sqrMagnitude < 0.0001f)
                return -(rb.rotation * Vector3.up);

            direction.Normalize();

            if (returningToPlanet)
                return direction;

            return invertedGravity
                ? -direction
                : direction;
        }
    }

    public Vector3 GravityUp => -GravityDirection;

    // ========================================
    // VELOCIDAD DE PLATAFORMAS
    // ========================================

    public Vector3 PlatformVelocity
    {
        get
        {
            if (!IsOnPlatform ||
                currentPlatform.planet == null)
            {
                return Vector3.zero;
            }

            Vector3 axis =
                currentPlatform.orbitAxis;

            if (axis.sqrMagnitude < 0.001f)
                axis = Vector3.up;

            axis.Normalize();

            Vector3 angularVelocity =
                axis *
                currentPlatform.orbitSpeed *
                Mathf.Deg2Rad;

            Vector3 center =
                currentPlatform.planet.transform.position;

            Vector3 point =
                currentPlatform.alignToPlanet
                    ? rb.position
                    : currentPlatform.transform.position;

            return Vector3.Cross(
                angularVelocity,
                point - center
            );
        }
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;

        inputActions = new InputSystem_Actions();

        playerCheckpoint =
            GetComponent<PlayerCheckpoint>();

        playerHealth =
            GetComponent<PlayerHealth>();

        initialPosition = rb.position;
        initialRotation = rb.rotation;
        initialPlanet = currentPlanet;
    }

    void OnEnable()
    {
        inputActions.Enable();
    }

    void OnDisable()
    {
        inputActions.Disable();
        gravityRequested = false;
    }

    // ========================================
    // INPUT
    // ========================================

    void Update()
    {
        if (inputActions.Player.Gravity
            .WasPressedThisFrame())
        {
            // Fuera de la atmosfera ignorar el input.
            if (CanInvertGravity)
            {
                gravityRequested = true;
            }
        }
    }

    // ========================================
    // FISICAS
    // ========================================

    void FixedUpdate()
    {
        if (resetting)
            return;

        if (playerHealth != null &&
            playerHealth.IsDead)
        {
            return;
        }

        releaseTimer = Mathf.Max(
            0f,
            releaseTimer - Time.fixedDeltaTime
        );

        if (gravityRequested)
        {
            gravityRequested = false;
            HandleGravityInput();
        }

        // MODO PLATAFORMA

        if (IsOnPlatform)
        {
            if (CheckPlatformGround())
            {
                rb.AddForce(
                    GravityDirection * platformGravity,
                    ForceMode.Acceleration
                );

                AlignPlayer();
                return;
            }

            ReleasePlatform(false);
        }

        if (currentPlanet == null)
        {
            DetectPlanet();
            return;
        }

        float distance = Vector3.Distance(
            rb.position,
            currentPlanet.transform.position
        );

        // LIMITE DE SUPERVIVENCIA

        if (distance > currentPlanet.maxDistance)
        {
            // Comprobar si hay otro planeta
            // antes de perder una vida.
            DetectPlanet();

            distance = Vector3.Distance(
                rb.position,
                currentPlanet.transform.position
            );

            if (distance > currentPlanet.maxDistance)
            {
                LoseLife();
                return;
            }
        }

        // REGRESO DESDE UNA PLATAFORMA

        if (returningToPlanet)
        {
            if (IsInsideGravityRadius)
            {
                returningToPlanet = false;
            }
            else
            {
                ApplyPlanetGravity();
                AlignPlayer();
                return;
            }
        }

        // ESPERA TRAS TELETRANSPORTE

        if (waitingForDestinationGravity)
        {
            if (IsInsideGravityRadius)
            {
                waitingForDestinationGravity = false;
            }
            else
            {
                return;
            }
        }

        // DETECTAR OTROS PLANETAS

        searchTimer += Time.fixedDeltaTime;

        if (searchTimer >= searchInterval)
        {
            searchTimer = 0f;
            DetectPlanet();
        }

        if (currentPlanet == null)
            return;

        // ====================================
        // FUERA DE LA ATMOSFERA
        // ====================================

        if (!IsInsideGravityRadius)
        {
            gravityRequested = false;

            // No aplicar ninguna fuerza gravitatoria.
            // No rotar al jugador.
            // Conservar la velocidad actual.

            rb.angularVelocity = Vector3.zero;

            return;
        }

        // DENTRO DE LA ATMOSFERA

        ApplyPlanetGravity();
        AlignPlayer();
    }

    // ========================================
    // INVERTIR GRAVEDAD
    // ========================================

    void HandleGravityInput()
    {
        if (!CanInvertGravity)
            return;

        if (IsOnPlatform)
        {
            ReleasePlatform(true);
            return;
        }

        if (!IsInsideGravityRadius)
            return;

        returningToPlanet = false;

        invertedGravity = !invertedGravity;
    }

    void ApplyPlanetGravity()
    {
        if (!HasActiveGravity ||
            currentPlanet == null)
        {
            return;
        }

        rb.AddForce(
            GravityDirection *
            currentPlanet.planetGravity,
            ForceMode.Acceleration
        );
    }

    // ========================================
    // PLATAFORMAS
    // ========================================

    void OnCollisionEnter(Collision collision)
    {
        TryAttachPlatform(collision);
    }

    void OnCollisionStay(Collision collision)
    {
        TryAttachPlatform(collision);
    }

    void TryAttachPlatform(Collision collision)
    {
        if (resetting ||
            IsOnPlatform ||
            releaseTimer > 0f ||
            returningToPlanet)
        {
            return;
        }

        if (playerHealth != null &&
            (playerHealth.IsDead ||
             playerHealth.IsKnockedBack))
        {
            return;
        }

        OrbitalPlatform platform =
            collision.collider
                .GetComponentInParent<OrbitalPlatform>();

        if (platform == null ||
            platform.planet == null)
        {
            return;
        }

        foreach (ContactPoint contact in collision.contacts)
        {
            float alignment = Vector3.Dot(
                contact.normal,
                GravityUp
            );

            if (alignment < 0.5f)
                continue;

            currentPlatform = platform;
            platformCollider = collision.collider;

            currentPlanet = platform.planet;

            platformLocalNormal =
                platform.transform.InverseTransformDirection(
                    contact.normal
                ).normalized;

            invertedGravity = Vector3.Dot(
                GravityDirection,
                currentPlanet.transform.position -
                rb.position
            ) < 0f;

            returningToPlanet = false;
            waitingForDestinationGravity = false;

            rb.linearVelocity = PlatformVelocity;
            rb.angularVelocity = Vector3.zero;

            return;
        }
    }

    bool CheckPlatformGround()
    {
        if (platformCollider == null)
            return false;

        Ray ray = new Ray(
            rb.position,
            GravityDirection
        );

        return platformCollider.Raycast(
            ray,
            out RaycastHit hit,
            platformGroundDistance
        );
    }

    void ReleasePlatform(bool impulse)
    {
        if (!IsOnPlatform)
            return;

        currentPlatform = null;
        platformCollider = null;

        invertedGravity = false;

        // Excepcion: podemos regresar desde
        // una plataforma fuera de la atmosfera.

        returningToPlanet = true;

        releaseTimer = platformReleaseCooldown;

        if (impulse && currentPlanet != null)
        {
            Vector3 returnDirection =
                (currentPlanet.transform.position -
                rb.position).normalized;

            rb.AddForce(
                returnDirection * returnImpulse,
                ForceMode.VelocityChange
            );
        }
    }

    // ========================================
    // ROTACION
    // ========================================

    void AlignPlayer()
    {
        if (!HasActiveGravity)
            return;

        Vector3 currentUp =
            rb.rotation * Vector3.up;

        Vector3 targetUp = GravityUp;

        Quaternion correction;

        if (Vector3.Dot(currentUp, targetUp) < -0.999f)
        {
            correction = Quaternion.AngleAxis(
                180f,
                rb.rotation * Vector3.forward
            );
        }
        else
        {
            correction = Quaternion.FromToRotation(
                currentUp,
                targetUp
            );
        }

        Quaternion targetRotation =
            correction * rb.rotation;

        Quaternion smoothRotation =
            Quaternion.Slerp(
                rb.rotation,
                targetRotation,
                1f - Mathf.Exp(
                    -rotationSpeed * Time.fixedDeltaTime
                )
            );

        rb.angularVelocity = Vector3.zero;
        rb.MoveRotation(smoothRotation);
    }

    // ========================================
    // DETECCION DE PLANETAS
    // ========================================

    void DetectPlanet()
    {
        if (IsOnPlatform || returningToPlanet)
            return;

        float currentDistance = float.MaxValue;

        if (currentPlanet != null)
        {
            currentDistance = Vector3.Distance(
                rb.position,
                currentPlanet.transform.position
            );

            if (!invertedGravity &&
                IsInsideGravityRadius)
            {
                return;
            }
        }

        Collider[] colliders = Physics.OverlapSphere(
            rb.position,
            detectionRadius,
            planetLayer,
            QueryTriggerInteraction.Ignore
        );

        PlanetSurface closestPlanet = null;
        float closestDistance = float.MaxValue;

        foreach (Collider col in colliders)
        {
            PlanetSurface surface =
                col.GetComponentInParent<PlanetSurface>();

            if (surface == null ||
                surface == currentPlanet)
            {
                continue;
            }

            float distance = Vector3.Distance(
                rb.position,
                surface.transform.position
            );

            if (distance > surface.gravityRadius)
                continue;

            if (currentPlanet != null &&
                IsInsideGravityRadius &&
                distance + switchDistanceMargin
                    >= currentDistance)
            {
                continue;
            }

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestPlanet = surface;
            }
        }

        if (closestPlanet != null)
            ChangePlanet(closestPlanet);
    }

    public void ChangePlanet(PlanetSurface newPlanet)
    {
        if (newPlanet == null)
            return;

        currentPlatform = null;
        platformCollider = null;

        currentPlanet = newPlanet;

        invertedGravity = false;
        returningToPlanet = false;
        waitingForDestinationGravity = false;

        searchTimer = 0f;

        Debug.Log("Planeta actual: " + newPlanet.name);
    }

    // ========================================
    // PERDER VIDA
    // ========================================

    private void LoseLife()
    {
        if (playerHealth != null)
        {
            if (playerHealth.IsDead)
                return;

            if (playerHealth.IsInvulnerable)
            {
                // Evitar quedar fuera del limite
                // durante la invulnerabilidad.
                ResetPlayer();
                return;
            }

            playerHealth.TakeDamage(1);
        }
        else
        {
            ResetPlayer();
        }
    }

    // ========================================
    // CHECKPOINTS
    // ========================================

    public void TeleportTo(
        Transform destination,
        PlanetSurface newPlanet)
    {
        if (destination == null || newPlanet == null)
            return;

        TeleportToCheckpoint(
            destination.position,
            destination.rotation,
            newPlanet
        );
    }

    public void TeleportToCheckpoint(
        Vector3 position,
        Quaternion rotation,
        PlanetSurface newPlanet)
    {
        if (newPlanet == null)
            return;

        ClearPlatformState();

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        rb.position = position;
        rb.rotation = rotation;

        currentPlanet = newPlanet;

        invertedGravity = false;
        waitingForDestinationGravity = true;
        searchTimer = 0f;

        Physics.SyncTransforms();
    }

    public void ResetPlayer()
    {
        if (resetting)
            return;

        resetting = true;

        ClearPlatformState();

        if (playerHealth != null)
            playerHealth.CancelKnockback();

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        if (playerCheckpoint != null &&
            playerCheckpoint.HasCheckpoint())
        {
            playerCheckpoint.Respawn(this);
        }
        else
        {
            ResetToInitialPosition();
        }

        invertedGravity = false;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        resetting = false;
    }

    public void ResetToInitialPosition()
    {
        ClearPlatformState();

        rb.position = initialPosition;
        rb.rotation = initialRotation;

        currentPlanet = initialPlanet;

        invertedGravity = false;
        waitingForDestinationGravity = true;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        searchTimer = 0f;

        Physics.SyncTransforms();
    }

    void ClearPlatformState()
    {
        currentPlatform = null;
        platformCollider = null;

        returningToPlanet = false;
        gravityRequested = false;

        releaseTimer = platformReleaseCooldown;
    }

    void OnDestroy()
    {
        if (inputActions != null)
        {
            inputActions.Disable();
            inputActions.Dispose();
        }
    }
}
