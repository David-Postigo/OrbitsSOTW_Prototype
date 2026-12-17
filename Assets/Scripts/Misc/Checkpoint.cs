using UnityEngine;

public class Checkpoint : MonoBehaviour
{
    [Header("Planeta de este checkpoint")]
    public PlanetSurface planet;

    [Header("Punto de respawn")]
    public Transform respawnPoint;

    [Header("Debug")]
    public bool enableDebug = false;
    public bool healPlayer = true;

    public PlanetGravity player;
    public Checkpoint[] checkpoints;

    [SerializeField]
    private int currentCheckpointIndex = -1;

    private InputSystem_Actions inputActions;

    private static Checkpoint debugOwner;

    private void OnEnable()
    {
        if (!enableDebug)
            return;

        // Evitar que varios checkpoints lean el input

        if (debugOwner != null && debugOwner != this)
        {
            Debug.LogWarning(
                "Ya existe un checkpoint de debug"
            );

            return;
        }

        debugOwner = this;

        inputActions = new InputSystem_Actions();
        inputActions.Enable();
    }

    private void OnDisable()
    {
        if (debugOwner == this)
            debugOwner = null;

        if (inputActions != null)
        {
            inputActions.Disable();
            inputActions.Dispose();
            inputActions = null;
        }
    }

    // Detectar input de debug

    private void Update()
    {
        if (!enableDebug ||
            inputActions == null ||
            PauseMenu.IsPaused)
        {
            return;
        }

        if (inputActions.Player.SkipLvl
            .WasPressedThisFrame())
        {
            GoToNextCheckpoint();
        }
    }

    // Activar checkpoint normal

    private void OnTriggerEnter(Collider other)
    {
        PlayerCheckpoint playerCheckpoint =
            other.GetComponentInParent<PlayerCheckpoint>();

        if (playerCheckpoint == null)
            return;

        if (planet == null)
        {
            Debug.LogWarning(
                "Checkpoint sin planeta asignado: " +
                name
            );

            return;
        }

        Transform point = respawnPoint != null
            ? respawnPoint
            : transform;

        playerCheckpoint.SetCheckpoint(
            point.position,
            point.rotation,
            planet
        );

        // Actualizar progreso de debug

        if (debugOwner != null)
        {
            debugOwner.UpdateCheckpointIndex(this);
        }
    }

    // Actualizar indice del checkpoint

    private void UpdateCheckpointIndex(
        Checkpoint checkpoint)
    {
        if (checkpoints == null)
            return;

        for (int i = 0; i < checkpoints.Length; i++)
        {
            if (checkpoints[i] == checkpoint)
            {
                currentCheckpointIndex = i;
                return;
            }
        }
    }

    // Buscar checkpoint del planeta actual

    private void SynchronizeCheckpoint()
    {
        if (currentCheckpointIndex >= 0 &&
            currentCheckpointIndex < checkpoints.Length)
        {
            Checkpoint current =
                checkpoints[currentCheckpointIndex];

            if (current != null &&
                current.planet == player.currentPlanet)
            {
                return;
            }
        }

        currentCheckpointIndex = -1;

        for (int i = 0; i < checkpoints.Length; i++)
        {
            if (checkpoints[i] == null)
                continue;

            if (checkpoints[i].planet ==
                player.currentPlanet)
            {
                currentCheckpointIndex = i;
                return;
            }
        }
    }

    // Ir al siguiente checkpoint

    private void GoToNextCheckpoint()
    {
        if (player == null)
        {
            player =
                FindFirstObjectByType<PlanetGravity>();
        }

        if (player == null ||
            checkpoints == null ||
            checkpoints.Length == 0)
        {
            return;
        }

        PlayerHealth health =
            player.GetComponent<PlayerHealth>();

        if (health != null && health.IsDead)
            return;

        SynchronizeCheckpoint();

        int nextIndex = currentCheckpointIndex + 1;

        // Ignorar checkpoints sin asignar

        while (nextIndex < checkpoints.Length &&
            (
                checkpoints[nextIndex] == null ||
                checkpoints[nextIndex].planet == null
            ))
        {
            nextIndex++;
        }

        if (nextIndex >= checkpoints.Length)
        {
            Debug.Log("No quedan mas checkpoints");
            return;
        }

        Checkpoint nextCheckpoint =
            checkpoints[nextIndex];

        Transform destination =
            nextCheckpoint.respawnPoint != null
                ? nextCheckpoint.respawnPoint
                : nextCheckpoint.transform;

        // Teletransportar al jugador

        player.TeleportTo(
            destination,
            nextCheckpoint.planet
        );

        // Guardar checkpoint

        PlayerCheckpoint playerCheckpoint =
            player.GetComponent<PlayerCheckpoint>();

        if (playerCheckpoint != null)
        {
            playerCheckpoint.SetCheckpoint(
                destination.position,
                destination.rotation,
                nextCheckpoint.planet
            );
        }

        // Recuperar vida y cancelar retroceso

        if (health != null)
        {
            health.CancelKnockback();

            if (healPlayer)
            {
                health.Heal(
                    health.MaxHealth -
                    health.CurrentHealth
                );
            }
        }

        currentCheckpointIndex = nextIndex;

        Debug.Log(
            "Debug: " + nextCheckpoint.name
        );
    }
}