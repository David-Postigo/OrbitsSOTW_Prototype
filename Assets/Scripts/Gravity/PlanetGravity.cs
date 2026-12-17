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
    public float platformRecoveryGravity = 20f;
    public float platformRecoveryDamping = 2f;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip gravitySound;

    [Range(0f, 1f)]
    public float gravityVolume = 1f;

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
    private Vector3 platformLocalNormal;
    private Vector3 platformSafeLocalPosition;
    private Vector3 previousPlatformVelocity;

    private Collider[] platformColliders;

    public bool IsCurrentPlatformCollider(Collider col)
    {
        return IsOnPlatform &&
            col != null &&
            col.GetComponentInParent<OrbitalPlatform>()
                == currentPlatform;
    }

    // Estado de la gravedad de la plataforma

    public bool IsOnPlatform =>
        currentPlatform != null;

    public bool IsGravityInverted =>
        invertedGravity;

    public bool IsReturningToPlanet =>
        returningToPlanet;

    // Radio gravitatorio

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

    public bool CanInvertGravity =>
        IsOnPlatform || IsInsideGravityRadius;

    public bool CanControlMovement =>
        HasActiveGravity;

    // Direccion gravitatoria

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

            // Conservar orientacion en el espacio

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

    // Velocidad de plataformas

    public Vector3 PlatformVelocity
    {
        get
        {
            if (!IsOnPlatform ||
                currentPlatform.planet == null)
            {
                return Vector3.zero;
            }

            Vector3 axis = currentPlatform.orbitAxis;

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

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;

        inputActions = new InputSystem_Actions();

        playerCheckpoint =
            GetComponent<PlayerCheckpoint>();

        playerHealth =
            GetComponent<PlayerHealth>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        initialPosition = rb.position;
        initialRotation = rb.rotation;
        initialPlanet = currentPlanet;
    }

    private void OnEnable()
    {
        inputActions.Enable();
    }

    private void OnDisable()
    {
        inputActions.Disable();

        gravityRequested = false;
    }

    // Leer input

    private void Update()
    {
        if (inputActions.Player.Gravity
            .WasPressedThisFrame())
        {
            if (CanInvertGravity)
            {
                gravityRequested = true;
            }
        }
    }

    // Fisicas

    private void FixedUpdate()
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

        // Mantener gravedad durante el salto en plataformas

        if (IsOnPlatform)
        {
            Vector3 frameVelocity =
                PlatformVelocity;

            rb.linearVelocity +=
                frameVelocity - previousPlatformVelocity;

            previousPlatformVelocity = frameVelocity;

            Vector3 force =
                GravityDirection * platformGravity;

            // Recuperar al jugador si sale por un borde

            if (!HasPlatformBelow())
            {
                Vector3 safePosition =
                    currentPlatform.transform.TransformPoint(
                        platformSafeLocalPosition
                    );

                Vector3 offset =
                    safePosition - rb.position;

                if (offset.sqrMagnitude > 0.01f)
                {
                    force =
                        offset.normalized *
                        platformRecoveryGravity;

                    force -=
                        (rb.linearVelocity - frameVelocity) *
                        platformRecoveryDamping;
                }
            }

            rb.AddForce(
                force,
                ForceMode.Acceleration
            );

            AlignPlayer();

            return;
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

        // Limite de supervivencia

        if (distance > currentPlanet.maxDistance)
        {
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

        // Regreso desde una plataforma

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

        // Esperar gravedad tras teletransporte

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

        // Detectar otros planetas

        searchTimer += Time.fixedDeltaTime;

        if (searchTimer >= searchInterval)
        {
            searchTimer = 0f;

            DetectPlanet();
        }

        if (currentPlanet == null)
            return;

        // Conservar inercia fuera de la atmosfera

        if (!IsInsideGravityRadius)
        {
            gravityRequested = false;
            rb.angularVelocity = Vector3.zero;

            return;
        }

        // Aplicar gravedad dentro de la atmosfera

        ApplyPlanetGravity();
        AlignPlayer();
    }

    // Invertir gravedad

    private void HandleGravityInput()
    {
        if (!CanInvertGravity)
            return;

        if (IsOnPlatform)
        {
            ReleasePlatform(true);

            PlayGravitySound();

            return;
        }

        if (!IsInsideGravityRadius)
            return;

        returningToPlanet = false;

        invertedGravity = !invertedGravity;

        PlayGravitySound();
    }

    // Reproducir sonido de gravedad

    private void PlayGravitySound()
    {
        if (audioSource == null ||
            gravitySound == null)
        {
            return;
        }

        audioSource.PlayOneShot(
            gravitySound,
            gravityVolume
        );
    }

    // Aplicar gravedad planetaria

    private void ApplyPlanetGravity()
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

    // Detectar plataformas

    private void OnCollisionEnter(Collision collision)
    {
        TryAttachPlatform(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
        TryAttachPlatform(collision);

        RememberPlatformContact(collision);
    }

    private void TryAttachPlatform(Collision collision)
    {
        if (resetting ||
            IsOnPlatform ||
            releaseTimer > 0f ||
            returningToPlanet)
        {
            return;
        }

        if (playerHealth != null &&
            (
                playerHealth.IsDead ||
                playerHealth.IsKnockedBack
            ))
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

            platformColliders =
                platform.GetComponentsInChildren<Collider>();

            platformSafeLocalPosition =
                platform.transform.InverseTransformPoint(
                    rb.position
                );

            previousPlatformVelocity =
                PlatformVelocity;

            rb.linearVelocity =
                previousPlatformVelocity;

            rb.angularVelocity = Vector3.zero;

            return;
        }
    }

    // Comprobar plataforma durante el salto

    private bool HasPlatformBelow()
    {
        if (platformColliders == null)
            return false;

        Ray ray = new Ray(
            rb.position,
            GravityDirection
        );

        float distance = Mathf.Max(
            platformGroundDistance,
            Vector3.Distance(
                rb.position,
                currentPlatform.transform.position
            ) + 2f
        );

        foreach (Collider col in platformColliders)
        {
            if (col != null &&
                col.enabled &&
                !col.isTrigger &&
                col.gameObject.activeInHierarchy &&
                col.Raycast(ray, out _, distance))
            {
                return true;
            }
        }

        return false;
    }

    // Guardar una posicion segura sobre la plataforma

    private void RememberPlatformContact(
        Collision collision)
    {
        if (!IsCurrentPlatformCollider(collision.collider))
            return;

        for (int i = 0; i < collision.contactCount; i++)
        {
            float alignment = Vector3.Dot(
                collision.GetContact(i).normal,
                GravityUp
            );

            if (alignment > 0.5f)
            {
                platformSafeLocalPosition =
                    currentPlatform.transform.InverseTransformPoint(
                        rb.position
                    );

                return;
            }
        }
    }

    // Abandonar plataforma al invertir gravedad

    private void ReleasePlatform(bool impulse)
    {
        if (!IsOnPlatform)
            return;

        currentPlatform = null;
        platformColliders = null;

        previousPlatformVelocity = Vector3.zero;

        invertedGravity = false;

        returningToPlanet = true;

        releaseTimer = platformReleaseCooldown;

        if (impulse && currentPlanet != null)
        {
            Vector3 returnDirection =
                (
                    currentPlanet.transform.position -
                    rb.position
                ).normalized;

            rb.AddForce(
                returnDirection * returnImpulse,
                ForceMode.VelocityChange
            );
        }
    }

    // Rotacion del jugador

    private void AlignPlayer()
    {
        if (!HasActiveGravity)
            return;

        Vector3 currentUp =
            rb.rotation * Vector3.up;

        Vector3 targetUp = GravityUp;

        Quaternion correction;

        if (Vector3.Dot(
            currentUp,
            targetUp
        ) < -0.999f)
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

    // Deteccion de planetas

    private void DetectPlanet()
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

    // Cambiar planeta actual

    public void ChangePlanet(PlanetSurface newPlanet)
    {
        if (newPlanet == null)
            return;

        currentPlatform = null;
        platformColliders = null;
        previousPlatformVelocity = Vector3.zero;

        currentPlanet = newPlanet;

        invertedGravity = false;
        returningToPlanet = false;
        waitingForDestinationGravity = false;

        searchTimer = 0f;

        Debug.Log("Planeta actual: " + newPlanet.name);
    }

    // Perder vida

    private void LoseLife()
    {
        if (playerHealth != null)
        {
            if (playerHealth.IsDead)
                return;

            if (playerHealth.IsInvulnerable)
            {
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

    // Teletransporte

    public void TeleportTo(
        Transform destination,
        PlanetSurface newPlanet)
    {
        if (destination == null ||
            newPlanet == null)
        {
            return;
        }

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

    // Reiniciar jugador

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

    // Limpiar estado de plataformas

    private void ClearPlatformState()
    {
        currentPlatform = null;
        platformColliders = null;

        previousPlatformVelocity = Vector3.zero;

        returningToPlanet = false;
        gravityRequested = false;

        releaseTimer = platformReleaseCooldown;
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