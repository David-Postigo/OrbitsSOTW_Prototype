using System.Collections;
using UnityEngine;

public class MeteoriteManager : MonoBehaviour
{
    [Header("Referencias")]
    public PlanetSurface planet;
    public PlanetGravity player;

    [Header("Prefabs")]
    public GameObject meteoritePrefab;
    public GameObject warningPrefab;

    [Header("Puntos de impacto")]
    public Transform[] impactPoints;

    [Header("Tiempos")]
    [Min(0.1f)]
    public float spawnInterval = 5f;

    [Min(0.1f)]
    public float warningDuration = 3f;

    [Min(0.1f)]
    public float fallDuration = 1.5f;

    [Header("Meteorito")]
    public float spawnHeight = 20f;
    public float meteoriteRadius = 1f;
    public float rotationSpeed = 100f;

    [Header("Damage")]
    public int damage = 1;
    public float damageRadius = 3f;
    public float damageHeight = 3f;

    [Header("Audio (no tengo aun)")]
    public AudioSource audioSource;
    public AudioClip warningSound;
    public AudioClip impactSound;

    private PlayerHealth playerHealth;
    private GameObject currentMeteorite;
    private GameObject currentWarning;
    private Coroutine meteoriteRoutine;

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
            meteoritePrefab == null ||
            warningPrefab == null ||
            impactPoints == null ||
            impactPoints.Length == 0)
        {
            Debug.LogError(
                "Faltan referencias en MeteoriteManager"
            );

            enabled = false;
        }
    }

    private void Update()
    {
        if (PauseMenu.IsPaused)
            return;

        if (!IsPlayerOnPlanet())
        {
            StopMeteorites();
            return;
        }

        if (meteoriteRoutine == null)
        {
            meteoriteRoutine =
                StartCoroutine(MeteoriteCycle());
        }
    }

    // Comprobar planeta actual

    private bool IsPlayerOnPlanet()
    {
        return player != null &&
            player.currentPlanet == planet &&
            (
                playerHealth == null ||
                !playerHealth.IsDead
            );
    }

    // Ciclo de meteoritos

    private IEnumerator MeteoriteCycle()
    {
        while (IsPlayerOnPlanet())
        {
            yield return new WaitForSeconds(
                spawnInterval
            );

            if (!IsPlayerOnPlanet())
                break;

            Transform point = GetImpactPoint();

            if (point == null)
                continue;

            Vector3 impactPosition = point.position;

            Vector3 up =
                impactPosition -
                planet.transform.position;

            if (up.sqrMagnitude < 0.001f)
                continue;

            up.Normalize();

            Quaternion rotation =
                Quaternion.FromToRotation(
                    Vector3.up,
                    up
                );

            // Crear aviso

            currentWarning = Instantiate(
                warningPrefab,
                impactPosition + up * 0.05f,
                rotation
            );

            Vector3 warningScale =
                currentWarning.transform.localScale;

            warningScale.x = damageRadius * 2f;
            warningScale.z = damageRadius * 2f;

            currentWarning.transform.localScale =
                warningScale;

            PlaySound(warningSound);

            yield return new WaitForSeconds(
                warningDuration
            );

            if (!IsPlayerOnPlanet())
                break;

            // Crear meteorito

            Vector3 startPosition =
                impactPosition +
                up * (spawnHeight + meteoriteRadius);

            Vector3 endPosition =
                impactPosition +
                up * meteoriteRadius;

            currentMeteorite = Instantiate(
                meteoritePrefab,
                startPosition,
                Random.rotation
            );

            float elapsed = 0f;

            // Mover meteorito hacia el planeta

            while (elapsed < fallDuration &&
                   IsPlayerOnPlanet())
            {
                elapsed += Time.deltaTime;

                float t = Mathf.Clamp01(
                    elapsed / fallDuration
                );

                t = t * t;

                currentMeteorite.transform.position =
                    Vector3.Lerp(
                        startPosition,
                        endPosition,
                        t
                    );

                currentMeteorite.transform.Rotate(
                    rotationSpeed * Time.deltaTime,
                    rotationSpeed * 0.5f * Time.deltaTime,
                    0f
                );

                yield return null;
            }

            if (!IsPlayerOnPlanet())
                break;

            ApplyImpactDamage(
                impactPosition,
                up
            );

            PlaySound(impactSound);

            ClearObjects();
        }

        ClearObjects();
        meteoriteRoutine = null;
    }

    // Elegir punto de impacto

    private Transform GetImpactPoint()
    {
        int start = Random.Range(
            0,
            impactPoints.Length
        );

        for (int i = 0; i < impactPoints.Length; i++)
        {
            int index =
                (start + i) % impactPoints.Length;

            if (impactPoints[index] != null)
                return impactPoints[index];
        }

        return null;
    }

    // Aplicar dano al jugador

    private void ApplyImpactDamage(
        Vector3 impactPosition,
        Vector3 up)
    {
        if (!IsPlayerOnPlanet() ||
            playerHealth == null)
        {
            return;
        }

        Vector3 offset =
            player.transform.position -
            impactPosition;

        float height =
            Vector3.Dot(offset, up);

        Vector3 horizontal =
            Vector3.ProjectOnPlane(
                offset,
                up
            );

        if (horizontal.magnitude <= damageRadius &&
            height >= -1f &&
            height <= damageHeight)
        {
            playerHealth.TakeDamage(
                damage,
                impactPosition
            );
        }
    }

    // Reproducir sonido

    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }

    // Eliminar objetos temporales

    private void ClearObjects()
    {
        if (currentMeteorite != null)
            Destroy(currentMeteorite);

        if (currentWarning != null)
            Destroy(currentWarning);

        currentMeteorite = null;
        currentWarning = null;
    }

    private void StopMeteorites()
    {
        if (meteoriteRoutine != null)
        {
            StopCoroutine(meteoriteRoutine);
            meteoriteRoutine = null;
        }

        ClearObjects();

        if (audioSource != null)
            audioSource.Stop();
    }

    private void OnDisable()
    {
        StopMeteorites();
    }
}