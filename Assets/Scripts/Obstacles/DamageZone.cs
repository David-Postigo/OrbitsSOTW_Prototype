
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class DamageZone : MonoBehaviour
{
    [Header("Daño")]
    [Min(1)]
    public int damage = 1;

    private Collider damageCollider;

    void Awake()
    {
        damageCollider = GetComponent<Collider>();

        damageCollider.isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        DamagePlayer(other);
    }

    void OnTriggerStay(Collider other)
    {
        DamagePlayer(other);
    }

    private void DamagePlayer(Collider other)
    {
        PlayerHealth health =
            other.GetComponentInParent<PlayerHealth>();

        if (health == null)
            return;

        Vector3 playerPosition =
            health.transform.position;

        Vector3 damageSource =
            damageCollider.ClosestPoint(
                playerPosition
            );

        // Si el jugador esta dentro del trigger,
        // utilizar el centro del obstaculo.
        if ((playerPosition - damageSource)
            .sqrMagnitude < 0.001f)
        {
            damageSource =
                damageCollider.bounds.center;
        }

        health.TakeDamage(
            damage,
            damageSource
        );
    }
}
