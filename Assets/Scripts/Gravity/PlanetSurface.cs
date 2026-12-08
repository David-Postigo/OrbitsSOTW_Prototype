
using UnityEngine;

public class PlanetSurface : MonoBehaviour
{
    [Header("Configuracion del planeta")]
    [Min(0f)]
    public float planetGravity = 9.81f;

    [Min(0f)]
    public float gravityRadius = 100f;

    [Min(0f)]
    public float maxDistance = 150f;

    [Header("Visualizacion")]
    public bool showGravityRadius = true;
    public bool showMaxDistance = true;

    void OnValidate()
    {
        maxDistance = Mathf.Max(
            maxDistance,
            gravityRadius
        );
    }

    void OnDrawGizmosSelected()
    {
        if (showGravityRadius)
        {
            Gizmos.color = Color.cyan;

            Gizmos.DrawWireSphere(
                transform.position,
                gravityRadius
            );
        }

        if (showMaxDistance)
        {
            Gizmos.color = Color.red;

            Gizmos.DrawWireSphere(
                transform.position,
                maxDistance
            );
        }
    }
}
