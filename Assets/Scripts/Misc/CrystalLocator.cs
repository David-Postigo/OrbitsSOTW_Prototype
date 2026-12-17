
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlanetGravity))]
public class CrystalLocator : MonoBehaviour
{
    [Header("Referencias")]
    public Transform arrow;

    [Header("Configuracion")]
    public Key locatorKey = Key.Q;
    public float displayDuration = 5f;
    public float arrowHeight = 1.8f;
    public float rotationSpeed = 15f;
    public float searchInterval = 0.15f;

    [Header("Busqueda")]
    public bool onlyCurrentPlanet = true;
    public bool useSurfaceDistance = true;

    [Header("Cristal detectado")]
    public Collectible currentTarget;

    private PlanetGravity planetGravity;

    private float remainingTime;
    private float searchTimer;

    public bool IsActive { get; private set; }
    public int ActivationCount { get; private set; }

    private void Awake()
    {
        planetGravity = GetComponent<PlanetGravity>();

        HideArrow();
    }

    // Detectar input

    private void Update()
    {
        if (PauseMenu.IsPaused)
        {
            HideArrow();
            return;
        }

        if (Keyboard.current != null &&
            Keyboard.current[locatorKey].wasPressedThisFrame)
        {
            ActivateLocator();
        }

        if (!IsActive)
            return;

        remainingTime -= Time.deltaTime;

        if (remainingTime <= 0f)
        {
            HideArrow();
            return;
        }

        searchTimer -= Time.deltaTime;

        if (searchTimer <= 0f || currentTarget == null)
        {
            currentTarget = FindClosestCrystal();

            searchTimer = searchInterval;

            if (currentTarget == null)
            {
                HideArrow();
                return;
            }
        }
    }

    // Activar localizador

    public void ActivateLocator()
    {
        if (PauseMenu.IsPaused || arrow == null)
            return;

        currentTarget = FindClosestCrystal();

        if (currentTarget == null)
        {
            HideArrow();
            return;
        }

        remainingTime = displayDuration;
        searchTimer = searchInterval;

        IsActive = true;
        ActivationCount++;

        arrow.gameObject.SetActive(true);

        UpdateArrow(true);
    }

    // Buscar cristal mas cercano

    private Collectible FindClosestCrystal()
    {
        Collectible[] crystals =
            FindObjectsByType<Collectible>(
                FindObjectsSortMode.None
            );

        Collectible closestCrystal = null;

        float closestDistance = float.MaxValue;

        foreach (Collectible crystal in crystals)
        {
            if (crystal == null ||
                !crystal.isActiveAndEnabled)
            {
                continue;
            }

            if (onlyCurrentPlanet &&
                !BelongsToCurrentPlanet(crystal))
            {
                continue;
            }

            float distance = CalculateDistance(
                crystal.transform.position
            );

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestCrystal = crystal;
            }
        }

        return closestCrystal;
    }

    // Comprobar planeta del cristal

    private bool BelongsToCurrentPlanet(
        Collectible crystal)
    {
        PlanetSurface currentPlanet =
            planetGravity.currentPlanet;

        if (currentPlanet == null)
            return false;

        PlanetSurface crystalPlanet =
            crystal.GetComponentInParent<PlanetSurface>();

        if (crystalPlanet != null)
            return crystalPlanet == currentPlanet;

        float distance = Vector3.Distance(
            crystal.transform.position,
            currentPlanet.transform.position
        );

        return distance <= currentPlanet.gravityRadius;
    }

    // Calcular distancia al cristal

    private float CalculateDistance(
        Vector3 crystalPosition)
    {
        if (!useSurfaceDistance ||
            !onlyCurrentPlanet ||
            planetGravity.currentPlanet == null)
        {
            return Vector3.Distance(
                transform.position,
                crystalPosition
            );
        }

        Vector3 center =
            planetGravity.currentPlanet.transform.position;

        Vector3 playerOffset =
            transform.position - center;

        Vector3 crystalOffset =
            crystalPosition - center;

        float playerRadius = playerOffset.magnitude;
        float crystalRadius = crystalOffset.magnitude;

        float angle = Vector3.Angle(
            playerOffset,
            crystalOffset
        ) * Mathf.Deg2Rad;

        float surfaceDistance =
            angle * playerRadius;

        float heightDifference =
            crystalRadius - playerRadius;

        return Mathf.Sqrt(
            surfaceDistance * surfaceDistance +
            heightDifference * heightDifference
        );
    }

    // Actualizar flecha

    private void LateUpdate()
    {
        if (!IsActive || currentTarget == null)
            return;

        UpdateArrow(false);
    }

    private void UpdateArrow(bool instant)
    {
        Vector3 up = planetGravity.GravityUp;

        arrow.position =
            transform.position + up * arrowHeight;

        Vector3 direction =
            GetTargetDirection();

        if (direction.sqrMagnitude < 0.001f)
            return;

        direction.Normalize();

        Vector3 rotationUp = up;

        if (Mathf.Abs(Vector3.Dot(direction, up)) > 0.98f)
        {
            rotationUp = transform.forward;

            if (Mathf.Abs(Vector3.Dot(
                direction, rotationUp)) > 0.98f)
            {
                rotationUp = transform.right;
            }
        }

        Quaternion targetRotation =
            Quaternion.LookRotation(
                direction,
                rotationUp
            );

        if (instant)
        {
            arrow.rotation = targetRotation;
        }
        else
        {
            arrow.rotation = Quaternion.Slerp(
                arrow.rotation,
                targetRotation,
                1f - Mathf.Exp(
                    -rotationSpeed * Time.deltaTime
                )
            );
        }
    }

    // Calcular direccion hacia el cristal

    private Vector3 GetTargetDirection()
    {
        Vector3 targetPosition =
            currentTarget.transform.position;

        Vector3 directDirection =
            targetPosition - arrow.position;

        if (!useSurfaceDistance ||
            !onlyCurrentPlanet ||
            planetGravity.currentPlanet == null)
        {
            return directDirection;
        }

        Vector3 center =
            planetGravity.currentPlanet.transform.position;

        Vector3 playerOffset =
            transform.position - center;

        Vector3 targetOffset =
            targetPosition - center;

        Vector3 radialUp =
            playerOffset.normalized;

        Vector3 tangentDirection =
            Vector3.ProjectOnPlane(
                targetOffset.normalized,
                radialUp
            );

        float angle = Vector3.Angle(
            playerOffset,
            targetOffset
        ) * Mathf.Deg2Rad;

        float surfaceDistance =
            angle * playerOffset.magnitude;

        float heightDifference =
            targetOffset.magnitude -
            playerOffset.magnitude;

        if (tangentDirection.sqrMagnitude < 0.0001f)
            return directDirection;

        return tangentDirection.normalized *
               surfaceDistance +
               radialUp * heightDifference;
    }

    // Ocultar flecha

    private void HideArrow()
    {
        IsActive = false;
        currentTarget = null;
        remainingTime = 0f;

        if (arrow != null)
            arrow.gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        HideArrow();
    }
}
