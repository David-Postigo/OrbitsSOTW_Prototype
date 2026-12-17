using UnityEngine;
using UnityEngine.Audio;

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
    public bool healPlayer = true;

    [Header("Particulas")]
    public ParticleSystem unlockedParticles;

    [Header("Audio")]
    public AudioClip teleportSound;
    public AudioClip blockedSound;
    public AudioMixerGroup sfxMixerGroup;

    [Range(0f, 1f)]
    public float teleportVolume = 1f;

    [Range(0f, 1f)]
    public float blockedVolume = 0.7f;

    private PlayerInventory playerInventory;

    public bool IsUnlocked { get; private set; }

    private void OnEnable()
    {
        ConnectInventory();
    }

    private void Start()
    {
        ConnectInventory();
    }

    // Conectar inventario del jugador

    private void ConnectInventory()
    {
        if (playerInventory == null)
        {
            playerInventory =
                FindFirstObjectByType<PlayerInventory>();

            if (playerInventory != null)
            {
                playerInventory.OnCollectiblesChanged +=
                    UpdatePortalState;
            }
        }

        int currentCrystals = playerInventory != null
            ? playerInventory.Collectibles
            : 0;

        UpdatePortalState(currentCrystals);
    }

    private void OnDisable()
    {
        if (playerInventory != null)
        {
            playerInventory.OnCollectiblesChanged -=
                UpdatePortalState;
        }

        playerInventory = null;

        if (unlockedParticles != null)
        {
            unlockedParticles.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );
        }
    }

    // Actualizar estado del portal

    private void UpdatePortalState(int currentCrystals)
    {
        IsUnlocked = currentCrystals >= requiredCrystals;

        if (unlockedParticles == null)
            return;

        if (IsUnlocked)
        {
            if (!unlockedParticles.isPlaying)
            {
                unlockedParticles.Play(true);
            }
        }
        else
        {
            unlockedParticles.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );
        }
    }

    // Detectar entrada al portal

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

        PlayerHealth health =
            player.GetComponent<PlayerHealth>();

        if (health != null && health.IsDead)
            return;

        // Obtener inventario del jugador

        PlayerInventory inventory =
            player.GetComponent<PlayerInventory>();

        int currentCrystals = inventory != null
            ? inventory.Collectibles
            : 0;

        UpdatePortalState(currentCrystals);

        // Comprobar cristales necesarios

        if (currentCrystals < requiredCrystals)
        {
            int missingCrystals =
                requiredCrystals - currentCrystals;

            Debug.Log(
                "Acceso bloqueado. Te faltan " +
                missingCrystals + " cristales."
            );

            PlaySound(
                blockedSound,
                blockedVolume
            );

            return;
        }

        // Teletransportar al jugador

        player.TeleportTo(
            destination,
            destinationPlanet
        );

        // Reproducir sonido de teletransporte

        PlaySound(
            teleportSound,
            teleportVolume
        );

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

                Debug.Log("Vida recuperada");
            }
        }

        // Actualizar checkpoint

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

    // Reproducir efectos de sonido

    private void PlaySound(
        AudioClip clip,
        float volume)
    {
        if (clip == null)
            return;

        GameObject soundObject =
            new GameObject("PortalSFX");

        AudioSource audioSource =
            soundObject.AddComponent<AudioSource>();

        audioSource.clip = clip;
        audioSource.volume = volume;
        audioSource.spatialBlend = 0f;
        audioSource.playOnAwake = false;
        audioSource.loop = false;

        audioSource.outputAudioMixerGroup =
            sfxMixerGroup;

        audioSource.Play();

        Destroy(
            soundObject,
            clip.length + 0.1f
        );
    }
}