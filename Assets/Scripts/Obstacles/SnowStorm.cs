using UnityEngine;
using UnityEngine.Audio;
using TMPro;

[RequireComponent(typeof(AudioSource))]
public class SnowStorm : MonoBehaviour
{
    [Header("Referencias")]
    public PlanetSurface planet;
    public PlanetGravity player;
    public Transform safeRing;

    [Header("Configuracion")]
    public bool startAutomatically = true;

    [Min(0f)]
    public float initialDelay = 30f;

    [Min(0.1f)]
    public float calmDuration = 5f;

    [Min(0.1f)]
    public float warningDuration = 3f;

    [Min(0.1f)]
    public float stormDuration = 3f;

    [Header("Damage")]
    [Min(1)]
    public int damage = 1;

    [Header("Particulas")]
    public ParticleSystem warningParticles;
    public ParticleSystem stormParticles;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioMixerGroup sfxMixerGroup;
    public AudioClip warningSound;
    public AudioClip stormSound;

    [Range(0f, 1f)]
    public float warningVolume = 0.7f;

    [Range(0f, 1f)]
    public float stormVolume = 0.8f;

    [Header("Interfaz")]
    public TMP_Text stormText;

    public Color calmColor = Color.white;
    public Color warningColor = Color.yellow;
    public Color stormColor = Color.red;
    public Color safeColor = Color.cyan;

    private enum StormPhase
    {
        Calm,
        Warning,
        Storm
    }

    private StormPhase currentPhase;

    private PlayerHealth playerHealth;
    private Collider[] safeColliders;

    private float timer;

    private bool cycleRequested;
    private bool cycleRunning;
    private bool damageApplied;

    public bool IsStormActive =>
        cycleRunning &&
        currentPhase == StormPhase.Storm;

    public bool IsPlayerSafe =>
        CheckSafeRing();

    private void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
        audioSource.ignoreListenerPause = false;

        if (sfxMixerGroup != null)
        {
            audioSource.outputAudioMixerGroup =
                sfxMixerGroup;
        }

        cycleRequested = startAutomatically;

        StopEffects();
        HideText();
    }

    private void Start()
    {
        if (player == null)
        {
            player =
                FindFirstObjectByType<PlanetGravity>();
        }

        if (player != null)
        {
            playerHealth =
                player.GetComponent<PlayerHealth>();
        }

        if (planet == null ||
            player == null ||
            playerHealth == null ||
            safeRing == null)
        {
            Debug.LogError(
                "SnowStorm tiene referencias sin asignar"
            );

            enabled = false;
            return;
        }

        safeColliders =
            safeRing.GetComponentsInChildren<Collider>(
                true
            );

        if (safeColliders.Length == 0)
        {
            Debug.LogError(
                "El anillo no tiene colliders"
            );

            enabled = false;
        }
    }

    // Actualizar ciclo de tormenta

    private void Update()
    {
        if (PauseMenu.IsPaused)
        {
            HideText();
            return;
        }

        if (player == null ||
            playerHealth == null ||
            playerHealth.IsDead ||
            player.currentPlanet != planet ||
            !cycleRequested)
        {
            if (cycleRunning)
                ResetCycle();

            return;
        }

        if (!cycleRunning)
        {
            BeginCycle();
            return;
        }

        timer -= Time.deltaTime;

        if (timer <= 0f)
        {
            switch (currentPhase)
            {
                case StormPhase.Calm:
                    BeginWarning();
                    break;

                case StormPhase.Warning:
                    BeginStorm();
                    break;

                case StormPhase.Storm:
                    EndStorm();
                    break;
            }
        }

        if (IsStormActive)
        {
            CheckDamage();
        }

        UpdateHUD();
    }

    // Activar sistema de tormentas

    public void StartStormCycle()
    {
        cycleRequested = true;
    }

    // Comenzar primer ciclo

    private void BeginCycle()
    {
        cycleRunning = true;

        currentPhase = StormPhase.Calm;

        timer = initialDelay;

        damageApplied = false;

        StopEffects();
        UpdateHUD();
    }

    // Avisar de la tormenta

    private void BeginWarning()
    {
        currentPhase = StormPhase.Warning;

        timer = warningDuration;

        StopEffects();

        if (warningParticles != null)
        {
            warningParticles.Play(true);
        }

        if (audioSource != null &&
            warningSound != null)
        {
            audioSource.volume = 1f;

            audioSource.PlayOneShot(
                warningSound,
                warningVolume
            );
        }

        Debug.Log("Tormenta de nieve inminente");
    }

    // Activar tormenta

    private void BeginStorm()
    {
        currentPhase = StormPhase.Storm;

        timer = stormDuration;

        damageApplied = false;

        StopEffects();

        if (stormParticles != null)
        {
            stormParticles.Play(true);
        }

        if (audioSource != null &&
            stormSound != null)
        {
            audioSource.clip = stormSound;

            audioSource.volume = stormVolume;

            audioSource.loop = true;

            audioSource.Play();
        }

        Debug.Log("Tormenta de nieve activa");
    }

    // Comprobar si el jugador esta protegido

    private bool CheckSafeRing()
    {
        if (player == null ||
            player.currentPlanet != planet ||
            !player.IsOnPlatform ||
            safeColliders == null)
        {
            return false;
        }

        foreach (Collider col in safeColliders)
        {
            if (col == null ||
                !col.enabled ||
                col.isTrigger ||
                !col.gameObject.activeInHierarchy)
            {
                continue;
            }

            if (player.IsCurrentPlatformCollider(col))
            {
                return true;
            }
        }

        return false;
    }

    // Aplicar dano durante la tormenta

    private void CheckDamage()
    {
        if (damageApplied ||
            playerHealth.IsDead ||
            playerHealth.IsInvulnerable ||
            CheckSafeRing())
        {
            return;
        }

        int previousHealth =
            playerHealth.CurrentHealth;

        playerHealth.TakeDamage(
            damage,
            planet.transform.position
        );

        if (playerHealth.CurrentHealth <
            previousHealth)
        {
            damageApplied = true;

            Debug.Log("Dano por tormenta de nieve");
        }
    }

    // Finalizar tormenta

    private void EndStorm()
    {
        currentPhase = StormPhase.Calm;

        timer = calmDuration;

        StopEffects();

        Debug.Log("Tormenta finalizada");
    }

    // Actualizar interfaz

    private void UpdateHUD()
    {
        if (stormText == null)
            return;

        stormText.gameObject.SetActive(true);

        int seconds = Mathf.CeilToInt(
            Mathf.Max(0f, timer)
        );

        switch (currentPhase)
        {
            case StormPhase.Calm:

                stormText.color = calmColor;

                stormText.text =
                    "Proxima tormenta: " +
                    seconds + " s";

                break;

            case StormPhase.Warning:

                stormText.color = warningColor;

                stormText.text =
                    "TORMENTA INMINENTE\n" +
                    "Refugiate en el anillo: " +
                    seconds + " s";

                break;

            case StormPhase.Storm:

                if (CheckSafeRing())
                {
                    stormText.color = safeColor;

                    stormText.text =
                        "ZONA SEGURA\n" +
                        "Fin de tormenta: " +
                        seconds + " s";
                }
                else
                {
                    stormText.color = stormColor;

                    stormText.text =
                        "TORMENTA DE NIEVE\n" +
                        "Busca refugio";
                }

                break;
        }
    }

    // Detener particulas y sonidos

    private void StopEffects()
    {
        if (warningParticles != null)
        {
            warningParticles.Stop(
                true,
                ParticleSystemStopBehavior
                    .StopEmittingAndClear
            );
        }

        if (stormParticles != null)
        {
            stormParticles.Stop(
                true,
                ParticleSystemStopBehavior
                    .StopEmittingAndClear
            );
        }

        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.loop = false;
            audioSource.clip = null;
        }
    }

    private void HideText()
    {
        if (stormText != null)
        {
            stormText.gameObject.SetActive(false);
        }
    }

    // Reiniciar al abandonar el planeta

    private void ResetCycle()
    {
        cycleRunning = false;

        damageApplied = false;

        timer = initialDelay;

        currentPhase = StormPhase.Calm;

        StopEffects();
        HideText();
    }

    private void OnDisable()
    {
        ResetCycle();
    }
}