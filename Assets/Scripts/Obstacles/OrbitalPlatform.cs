
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class OrbitalPlatform : MonoBehaviour
{
    [Header("Planeta")]
    public PlanetSurface planet;

    [Header("Configuracion orbital")]
    [Min(0.1f)]
    public float orbitRadius = 15f;

    public float orbitSpeed = 20f;

    public Vector3 orbitAxis = Vector3.up;

    public float initialAngle = 0f;

    [Header("Orientacion")]
    public bool alignToPlanet = true;

    [Header("Visualizacion")]
    public bool showOrbit = true;

    private Rigidbody rb;

    private float currentAngle;

    private Vector3 axis;
    private Vector3 orbitDirection;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();

        rb.useGravity = false;
        rb.isKinematic = true;

        rb.interpolation =
            RigidbodyInterpolation.Interpolate;

        rb.collisionDetectionMode =
            CollisionDetectionMode.ContinuousSpeculative;
    }

    void Start()
    {
        if (planet == null)
        {
            Debug.LogError(
                "No has asignado el planeta."
            );

            enabled = false;
            return;
        }

        axis = orbitAxis.sqrMagnitude > 0.001f
            ? orbitAxis.normalized
            : Vector3.up;

        // Obtener una direccion perpendicular al eje.
        orbitDirection = GetOrbitDirection(axis);

        currentAngle = initialAngle;

        CalculateOrbit(
            out Vector3 position,
            out Quaternion rotation
        );

        rb.position = position;

        if (alignToPlanet)
            rb.rotation = rotation;
    }

    void FixedUpdate()
    {
        if (planet == null)
            return;

        // Avanzar alrededor del planeta.
        currentAngle +=
            orbitSpeed * Time.fixedDeltaTime;

        currentAngle = Mathf.Repeat(
            currentAngle,
            360f
        );

        CalculateOrbit(
            out Vector3 position,
            out Quaternion rotation
        );

        // Movimiento mediante fisicas.
        rb.MovePosition(position);

        if (alignToPlanet)
        {
            rb.MoveRotation(rotation);
        }
    }

    void CalculateOrbit(
        out Vector3 position,
        out Quaternion rotation)
    {
        Quaternion orbitRotation =
            Quaternion.AngleAxis(
                currentAngle,
                axis
            );

        Vector3 radialDirection =
            orbitRotation * orbitDirection;

        // Posicion alrededor del planeta.
        position =
            planet.transform.position +
            radialDirection * orbitRadius;

        // La parte superior apunta hacia fuera.
        Vector3 up = radialDirection.normalized;

        // Direccion tangencial a la orbita.
        Vector3 forward = Vector3.Cross(
            axis,
            up
        ).normalized;

        rotation = Quaternion.LookRotation(
            forward,
            up
        );
    }

    Vector3 GetOrbitDirection(Vector3 normal)
    {
        Vector3 reference =
            Mathf.Abs(Vector3.Dot(
                normal,
                Vector3.forward
            )) > 0.99f
                ? Vector3.right
                : Vector3.forward;

        return Vector3.ProjectOnPlane(
            reference,
            normal
        ).normalized;
    }

    void OnDrawGizmosSelected()
    {
        if (!showOrbit || planet == null)
            return;

        Vector3 normal =
            orbitAxis.sqrMagnitude > 0.001f
                ? orbitAxis.normalized
                : Vector3.up;

        Vector3 direction =
            GetOrbitDirection(normal);

        Vector3 center =
            planet.transform.position;

        Gizmos.color = Color.yellow;

        Vector3 previousPoint =
            center + direction * orbitRadius;

        int segments = 100;

        for (int i = 1; i <= segments; i++)
        {
            float angle =
                360f * i / segments;

            Vector3 nextPoint =
                center +
                Quaternion.AngleAxis(
                    angle,
                    normal
                ) * direction * orbitRadius;

            Gizmos.DrawLine(
                previousPoint,
                nextPoint
            );

            previousPoint = nextPoint;
        }

        // Visualizar el eje orbital.
        Gizmos.color = Color.cyan;

        Gizmos.DrawLine(
            center - normal * orbitRadius,
            center + normal * orbitRadius
        );
    }
}
