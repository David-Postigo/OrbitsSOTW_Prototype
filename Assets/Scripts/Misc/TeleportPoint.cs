
using UnityEngine;

public class TeleportPoint : MonoBehaviour
{
    [Header("Destino")]
    public Transform destination;

    [Header("Planeta de destino")]
    public PlanetSurface destinationPlanet;

    [Header("Requisitos de acceso")]
    [Min(0)]
    public int requiredCrystals = 3;

    [Header("Configuracion")]
    public bool updateCheckpoint = true;

    private void OnTriggerEnter(Collider other)
    {
        PlanetGravity player =
            other.GetComponentInParent<PlanetGravity>();

        if (player == null)
            return;

        if (destination == null || destinationPlanet == null)
        {
            Debug.LogWarning(
                "TeleportPoint sin destino o planeta asignado: " + name
            );

            return;
        }

        // Obtener el inventario del jugador.
        PlayerInventory inventory =
            player.GetComponent<PlayerInventory>();

        int currentCrystals = inventory != null
            ? inventory.Collectibles
            : 0;

        // Comprobar los cristales necesarios.
        if (currentCrystals < requiredCrystals)
        {
            int missingCrystals =
                requiredCrystals - currentCrystals;

            Debug.Log(
                "Acceso bloqueado. Te faltan " +
                missingCrystals + " cristales."
            );

            return;
        }

        // Teletransportar al jugador.
        player.TeleportTo(
            destination,
            destinationPlanet
        );

        // Actualizar el checkpoint.
        if (updateCheckpoint)
        {
            PlayerCheckpoint checkpoint =
                player.GetComponent<PlayerCheckpoint>();

            if (checkpoint != null)
            {
                checkpoint.SetCheckpoint(
                    destination.position,
                    destination.rotation,
                    destinationPlanet
                );
            }
        }

        Debug.Log("Portal desbloqueado.");
    }
}
