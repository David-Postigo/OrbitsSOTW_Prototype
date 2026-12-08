
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlanetGravity))]
public class PlayerCheckpoint : MonoBehaviour
{
    [Header("Configuracion del reinicio")]
    public Key resetKey = Key.R;

    private PlanetGravity planetGravity;

    private bool hasCheckpoint;

    private Vector3 checkpointPosition;
    private Quaternion checkpointRotation;
    private PlanetSurface checkpointPlanet;

    void Awake()
    {
        planetGravity = GetComponent<PlanetGravity>();
    }

    void Update()
    {
        // Reiniciar al pulsar R.
        if (Keyboard.current != null &&
            Keyboard.current[resetKey].wasPressedThisFrame)
        {
            RestartPlayer();
        }
    }

    // ========================================
    // REINICIAR JUGADOR
    // ========================================

    public void RestartPlayer()
    {
        if (planetGravity == null)
            return;

        planetGravity.ResetPlayer();
    }

    // ========================================
    // COMPROBAR CHECKPOINT
    // ========================================

    public bool HasCheckpoint()
    {
        return hasCheckpoint;
    }

    // ========================================
    // GUARDAR CHECKPOINT
    // ========================================

    public void SetCheckpoint(
        Vector3 position,
        Quaternion rotation,
        PlanetSurface planet)
    {
        if (planet == null)
            return;

        checkpointPosition = position;
        checkpointRotation = rotation;
        checkpointPlanet = planet;

        hasCheckpoint = true;

        Debug.Log(
            "Checkpoint actualizado: " +
            planet.name
        );
    }

    // ========================================
    // REAPARECER EN CHECKPOINT
    // ========================================

    public void Respawn(PlanetGravity player)
    {
        if (!hasCheckpoint ||
            player == null ||
            checkpointPlanet == null)
        {
            return;
        }

        player.TeleportToCheckpoint(
            checkpointPosition,
            checkpointRotation,
            checkpointPlanet
        );

        Debug.Log(
            "Jugador respawneado en: " +
            checkpointPlanet.name
        );
    }
}
