
using UnityEngine;
using UnityEngine.Audio;

[RequireComponent(typeof(Collider))]
public class Collectible : MonoBehaviour
{
    [Header("Coleccionable")]
    [Min(1)]
    public int amount = 1;

    [Header("Modelo visual")]
    public Transform visual;

    [Header("Animacion")]
    public float rotationSpeed = 90f;
    public float floatAmplitude = 0.15f;
    public float floatSpeed = 2f;

    [Header("Efectos")]
    public GameObject collectEffect;
    public AudioClip collectSound;

    [Header("Audio Mixer")]
    public AudioMixerGroup sfxMixerGroup;

    [Range(0f, 1f)]
    public float soundVolume = 1f;

    private Vector3 initialVisualPosition;
    private bool collected;

    void Awake()
    {
        GetComponent<Collider>().isTrigger = true;

        if (visual != null)
        {
            initialVisualPosition =
                visual.localPosition;
        }
    }

    void Update()
    {
        if (visual == null || collected)
            return;

        visual.Rotate(
            Vector3.up,
            rotationSpeed * Time.deltaTime,
            Space.Self
        );

        float offset = Mathf.Sin(
            Time.time * floatSpeed
        ) * floatAmplitude;

        visual.localPosition =
            initialVisualPosition +
            Vector3.up * offset;
    }

    void OnTriggerEnter(Collider other)
    {
        if (collected)
            return;

        PlayerInventory inventory =
            other.GetComponentInParent<PlayerInventory>();

        if (inventory == null)
            return;

        collected = true;

        inventory.AddCollectible(amount);

        if (collectEffect != null)
        {
            Instantiate(
                collectEffect,
                transform.position,
                transform.rotation
            );
        }

        PlayCollectSound();

        Destroy(gameObject);
    }

    // ========================================
    // SONIDO DE RECOGIDA
    // ========================================

    void PlayCollectSound()
    {
        if (collectSound == null)
            return;

        GameObject soundObject =
            new GameObject("CollectSound");

        soundObject.transform.position =
            transform.position;

        AudioSource source =
            soundObject.AddComponent<AudioSource>();

        source.clip = collectSound;

        source.outputAudioMixerGroup =
            sfxMixerGroup;

        source.volume = soundVolume;
        source.spatialBlend = 0f;
        source.playOnAwake = false;

        source.Play();

        Destroy(
            soundObject,
            collectSound.length + 0.1f
        );
    }
}
