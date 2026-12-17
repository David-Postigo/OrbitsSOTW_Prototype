using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class AudioSettings : MonoBehaviour
{
    [Header("Audio Mixer")]
    public AudioMixer audioMixer;

    [Header("Sliders de volumen")]
    public Slider masterSlider;
    public Slider musicSlider;
    public Slider sfxSlider;

    [Header("Sensibilidad del raton")]
    public Slider sensitivitySlider;
    public CameraMovement cameraMovement;

    private const string MasterKey = "MasterVolume";
    private const string MusicKey = "MusicVolume";
    private const string SFXKey = "SFXVolume";

    public const string SensitivityKey = "MouseSensitivity";

    private const float DefaultMaster = 1f;
    private const float DefaultMusic = 0.8f;
    private const float DefaultSFX = 1f;

    public const float DefaultSensitivity = 0.15f;
    public const float MinSensitivity = 0.05f;
    public const float MaxSensitivity = 0.5f;

    private void Start()
    {
        FindCamera();
        LoadSettings();

        if (masterSlider != null)
        {
            masterSlider.onValueChanged.AddListener(
                SetMasterVolume
            );
        }

        if (musicSlider != null)
        {
            musicSlider.onValueChanged.AddListener(
                SetMusicVolume
            );
        }

        if (sfxSlider != null)
        {
            sfxSlider.onValueChanged.AddListener(
                SetSFXVolume
            );
        }

        if (sensitivitySlider != null)
        {
            sensitivitySlider.onValueChanged.AddListener(
                SetMouseSensitivity
            );
        }
    }

    // Buscar la camara del jugador

    private void FindCamera()
    {
        if (cameraMovement == null)
        {
            cameraMovement =
                FindFirstObjectByType<CameraMovement>(
                    FindObjectsInactive.Include
                );
        }
    }

    // Cargar ajustes guardados

    public void LoadSettings()
    {
        float masterVolume = Mathf.Clamp01(
            PlayerPrefs.GetFloat(
                MasterKey,
                DefaultMaster
            )
        );

        float musicVolume = Mathf.Clamp01(
            PlayerPrefs.GetFloat(
                MusicKey,
                DefaultMusic
            )
        );

        float sfxVolume = Mathf.Clamp01(
            PlayerPrefs.GetFloat(
                SFXKey,
                DefaultSFX
            )
        );

        float sensitivity = Mathf.Clamp(
            PlayerPrefs.GetFloat(
                SensitivityKey,
                DefaultSensitivity
            ),
            MinSensitivity,
            MaxSensitivity
        );

        UpdateSliders(
            masterVolume,
            musicVolume,
            sfxVolume,
            sensitivity
        );

        ApplyVolume(MasterKey, masterVolume);
        ApplyVolume(MusicKey, musicVolume);
        ApplyVolume(SFXKey, sfxVolume);

        ApplySensitivity(sensitivity);
    }

    // Actualizar sliders sin ejecutar eventos

    private void UpdateSliders(
        float master,
        float music,
        float sfx,
        float sensitivity)
    {
        if (masterSlider != null)
        {
            masterSlider.SetValueWithoutNotify(master);
        }

        if (musicSlider != null)
        {
            musicSlider.SetValueWithoutNotify(music);
        }

        if (sfxSlider != null)
        {
            sfxSlider.SetValueWithoutNotify(sfx);
        }

        if (sensitivitySlider != null)
        {
            sensitivitySlider.SetValueWithoutNotify(
                sensitivity
            );
        }
    }

    // Volumen general

    public void SetMasterVolume(float volume)
    {
        volume = Mathf.Clamp01(volume);

        ApplyVolume(MasterKey, volume);

        PlayerPrefs.SetFloat(
            MasterKey,
            volume
        );
    }

    // Volumen de musica

    public void SetMusicVolume(float volume)
    {
        volume = Mathf.Clamp01(volume);

        ApplyVolume(MusicKey, volume);

        PlayerPrefs.SetFloat(
            MusicKey,
            volume
        );
    }

    // Volumen de efectos

    public void SetSFXVolume(float volume)
    {
        volume = Mathf.Clamp01(volume);

        ApplyVolume(SFXKey, volume);

        PlayerPrefs.SetFloat(
            SFXKey,
            volume
        );
    }

    // Sensibilidad del raton

    public void SetMouseSensitivity(float sensitivity)
    {
        sensitivity = Mathf.Clamp(
            sensitivity,
            MinSensitivity,
            MaxSensitivity
        );

        ApplySensitivity(sensitivity);

        PlayerPrefs.SetFloat(
            SensitivityKey,
            sensitivity
        );
    }

    // Aplicar sensibilidad a la camara

    private void ApplySensitivity(float sensitivity)
    {
        FindCamera();

        if (cameraMovement != null)
        {
            cameraMovement.SetSensitivity(
                sensitivity
            );
        }
    }

    // Convertir volumen a decibelios

    private void ApplyVolume(
        string parameter,
        float volume)
    {
        if (audioMixer == null)
            return;

        volume = Mathf.Clamp01(volume);

        float decibels = volume <= 0.0001f
            ? -80f
            : Mathf.Log10(volume) * 20f;

        if (!audioMixer.SetFloat(
            parameter,
            decibels))
        {
            Debug.LogWarning(
                "Parametro de audio no encontrado: " +
                parameter
            );
        }
    }

    // Guardar ajustes

    public void SaveSettings()
    {
        PlayerPrefs.Save();
    }

    // Restaurar valores predeterminados

    public void RestoreDefaults()
    {
        SetMasterVolume(DefaultMaster);
        SetMusicVolume(DefaultMusic);
        SetSFXVolume(DefaultSFX);
        SetMouseSensitivity(DefaultSensitivity);

        UpdateSliders(
            DefaultMaster,
            DefaultMusic,
            DefaultSFX,
            DefaultSensitivity
        );

        SaveSettings();
    }

    private void OnApplicationQuit()
    {
        SaveSettings();
    }

    // Limpiar eventos

    private void OnDestroy()
    {
        if (masterSlider != null)
        {
            masterSlider.onValueChanged.RemoveListener(
                SetMasterVolume
            );
        }

        if (musicSlider != null)
        {
            musicSlider.onValueChanged.RemoveListener(
                SetMusicVolume
            );
        }

        if (sfxSlider != null)
        {
            sfxSlider.onValueChanged.RemoveListener(
                SetSFXVolume
            );
        }

        if (sensitivitySlider != null)
        {
            sensitivitySlider.onValueChanged.RemoveListener(
                SetMouseSensitivity
            );
        }

        SaveSettings();
    }
}