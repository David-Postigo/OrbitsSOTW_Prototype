
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class AudioSettings : MonoBehaviour
{
    [Header("Audio Mixer")]
    public AudioMixer audioMixer;

    [Header("Sliders")]
    public Slider musicSlider;
    public Slider sfxSlider;

    private const string MusicKey = "MusicVolume";
    private const string SFXKey = "SFXVolume";

    void Start()
    {
        LoadSettings();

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
    }

    // ========================================
    // CARGAR AJUSTES
    // ========================================

    public void LoadSettings()
    {
        float musicVolume = PlayerPrefs.GetFloat(
            MusicKey,
            0.8f
        );

        float sfxVolume = PlayerPrefs.GetFloat(
            SFXKey,
            1f
        );

        if (musicSlider != null)
        {
            musicSlider.SetValueWithoutNotify(
                musicVolume
            );
        }

        if (sfxSlider != null)
        {
            sfxSlider.SetValueWithoutNotify(
                sfxVolume
            );
        }

        ApplyVolume(MusicKey, musicVolume);
        ApplyVolume(SFXKey, sfxVolume);
    }

    // ========================================
    // VOLUMEN DE MUSICA
    // ========================================

    public void SetMusicVolume(float volume)
    {
        volume = Mathf.Clamp01(volume);

        ApplyVolume(MusicKey, volume);

        PlayerPrefs.SetFloat(
            MusicKey,
            volume
        );
    }

    // ========================================
    // VOLUMEN DE EFECTOS
    // ========================================

    public void SetSFXVolume(float volume)
    {
        volume = Mathf.Clamp01(volume);

        ApplyVolume(SFXKey, volume);

        PlayerPrefs.SetFloat(
            SFXKey,
            volume
        );
    }

    // ========================================
    // CONVERTIR VOLUMEN A DECIBELIOS
    // ========================================

    void ApplyVolume(string parameter, float volume)
    {
        if (audioMixer == null)
            return;

        float decibels = volume <= 0.0001f
            ? -80f
            : Mathf.Log10(volume) * 20f;

        if (!audioMixer.SetFloat(parameter, decibels))
        {
            Debug.LogWarning(
                "Parametro de audio no encontrado: " +
                parameter
            );
        }
    }

    public void SaveSettings()
    {
        PlayerPrefs.Save();
    }

    public void RestoreDefaults()
    {
        SetMusicVolume(0.8f);
        SetSFXVolume(1f);

        if (musicSlider != null)
            musicSlider.SetValueWithoutNotify(0.8f);

        if (sfxSlider != null)
            sfxSlider.SetValueWithoutNotify(1f);

        SaveSettings();
    }

    void OnApplicationQuit()
    {
        SaveSettings();
    }

    void OnDestroy()
    {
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

        SaveSettings();
    }
}
