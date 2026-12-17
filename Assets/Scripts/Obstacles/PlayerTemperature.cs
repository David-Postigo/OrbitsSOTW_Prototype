using UnityEngine;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(PlanetGravity))]
[RequireComponent(typeof(PlayerHealth))]
public class PlayerTemperature : MonoBehaviour
{
    [Header("Planeta volcanico")]
    public PlanetSurface hotPlanet;
    public LayerMask hotLayer;

    [Header("Temperatura")]
    [Min(0.1f)]
    public float timeToOverheat = 12f;

    [Min(0.1f)]
    public float timeToCoolDown = 4f;

    [Min(0f)]
    public float coolingDelay = 0.8f;

    [Min(0f)]
    public float contactGraceTime = 0.08f;

    [Header("Damage")]
    public int burnDamage = 1;

    [Range(0f, 99f)]
    public float temperatureAfterBurn = 50f;

    [Header("Interfaz")]
    public GameObject temperaturePanel;
    public Slider temperatureSlider;
    public TMP_Text temperatureText;
    public Image temperatureFill;

    [Header("Colores")]
    public Color normalColor = Color.yellow;
    public Color warningColor =
        new Color(1f, 0.5f, 0f);

    public Color dangerColor = Color.red;

    [Header("Audio (no tengo aun)")]
    public AudioSource audioSource;
    public AudioClip burnSound;

    [Range(0f, 1f)]
    public float burnVolume = 0.7f;

    private PlanetGravity planetGravity;
    private PlayerHealth playerHealth;

    private float temperature;

    private float lastHotContact =
        float.NegativeInfinity;

    public float Temperature => temperature;

    public bool IsOverheating =>
        temperature >= 85f;

    private void Awake()
    {
        planetGravity = GetComponent<PlanetGravity>();
        playerHealth = GetComponent<PlayerHealth>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (temperatureSlider != null)
        {
            temperatureSlider.minValue = 0f;
            temperatureSlider.maxValue = 100f;
            temperatureSlider.interactable = false;
        }

        ResetTemperature();
        SetPanelVisible(false);
    }

    private void FixedUpdate()
    {
        if (PauseMenu.IsPaused)
            return;

        if (playerHealth.IsDead ||
            !IsOnHotPlanet())
        {
            ResetTemperature();
            SetPanelVisible(false);
            return;
        }

        SetPanelVisible(true);

        float timeWithoutContact =
            Time.fixedTime - lastHotContact;

        float contactTolerance = Mathf.Max(
            contactGraceTime,
            Time.fixedDeltaTime * 1.5f
        );

        bool touchingHotSurface =
            !planetGravity.IsOnPlatform &&
            timeWithoutContact <= contactTolerance;

        if (touchingHotSurface)
        {
            IncreaseTemperature();
        }
        else if (timeWithoutContact >= coolingDelay)
        {
            DecreaseTemperature();
        }

        UpdateUI();
    }

    // Comprobar planeta actual

    private bool IsOnHotPlanet()
    {
        return hotPlanet != null &&
            planetGravity.currentPlanet == hotPlanet;
    }

    // Detectar contacto con superficies calientes

    private void OnCollisionEnter(Collision collision)
    {
        CheckHotSurface(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
        CheckHotSurface(collision);
    }

    private void CheckHotSurface(Collision collision)
    {
        if (!IsOnHotPlanet() ||
            planetGravity.IsOnPlatform ||
            playerHealth.IsDead)
        {
            return;
        }

        int layer =
            collision.collider.gameObject.layer;

        if ((hotLayer.value & (1 << layer)) == 0)
            return;

        Vector3 up = planetGravity.GravityUp;

        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint contact =
                collision.GetContact(i);

            float alignment = Vector3.Dot(
                contact.normal,
                up
            );

            if (alignment > 0.5f)
            {
                lastHotContact = Time.fixedTime;
                return;
            }
        }
    }

    // Aumentar temperatura

    private void IncreaseTemperature()
    {
        float heatSpeed = 100f /
            Mathf.Max(0.1f, timeToOverheat);

        temperature = Mathf.MoveTowards(
            temperature,
            100f,
            heatSpeed * Time.fixedDeltaTime
        );

        if (temperature >= 100f)
        {
            BurnPlayer();
        }
    }

    // Reducir temperatura

    private void DecreaseTemperature()
    {
        float coolSpeed = 100f /
            Mathf.Max(0.1f, timeToCoolDown);

        temperature = Mathf.MoveTowards(
            temperature,
            0f,
            coolSpeed * Time.fixedDeltaTime
        );
    }

    // Quemar al jugador

    private void BurnPlayer()
    {
        if (playerHealth.IsDead ||
            playerHealth.IsInvulnerable)
        {
            return;
        }

        int previousHealth =
            playerHealth.CurrentHealth;

        playerHealth.TakeDamage(
            burnDamage,
            hotPlanet.transform.position
        );

        if (playerHealth.CurrentHealth <
            previousHealth)
        {
            temperature = temperatureAfterBurn;

            PlayBurnSound();
        }
    }

    // Reproducir sonido de quemadura

    private void PlayBurnSound()
    {
        if (audioSource != null &&
            burnSound != null)
        {
            audioSource.PlayOneShot(
                burnSound,
                burnVolume
            );
        }
    }

    // Actualizar interfaz

    private void UpdateUI()
    {
        if (temperatureSlider != null)
        {
            temperatureSlider.value = temperature;
        }

        Color currentColor;

        if (temperature < 50f)
        {
            currentColor = Color.Lerp(
                normalColor,
                warningColor,
                temperature / 50f
            );
        }
        else
        {
            currentColor = Color.Lerp(
                warningColor,
                dangerColor,
                (temperature - 50f) / 50f
            );
        }

        if (temperatureFill != null)
        {
            temperatureFill.color = currentColor;
        }

        if (temperatureText != null)
        {
            int percentage =
                Mathf.FloorToInt(temperature);

            temperatureText.text =
                "Temperatura: " + percentage + "%";

            temperatureText.color = currentColor;

            if (temperature >= 85f)
            {
                temperatureText.text +=
                    " - PELIGRO";
            }
        }
    }

    // Mostrar u ocultar interfaz

    private void SetPanelVisible(bool visible)
    {
        if (temperaturePanel == null)
            return;

        if (temperaturePanel.activeSelf != visible)
        {
            temperaturePanel.SetActive(visible);
        }
    }

    // Reiniciar temperatura

    private void ResetTemperature()
    {
        temperature = 0f;

        lastHotContact =
            float.NegativeInfinity;

        UpdateUI();
    }

    private void OnDisable()
    {
        ResetTemperature();
        SetPanelVisible(false);
    }
}