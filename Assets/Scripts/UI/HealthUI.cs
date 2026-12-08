using UnityEngine;
using UnityEngine.UI;

public class HealthUI : MonoBehaviour
{
    [Header("Referencias")]
    public PlayerHealth playerHealth;

    public Image[] hearts;

    [Header("Visualizacion")]
    public bool hideEmptyHearts = true;

    public Sprite fullHeart;
    public Sprite emptyHeart;

    [Header("Animacion")]
    public float popScale = 1.3f;
    public float animationSpeed = 8f;

    private Vector3[] originalScales;
    private int previousHealth;

    void Awake()
    {
        originalScales = new Vector3[hearts.Length];

        for (int i = 0; i < hearts.Length; i++)
        {
            if (hearts[i] != null)
            {
                originalScales[i] =
                    hearts[i].transform.localScale;
            }
        }
    }

    void OnEnable()
    {
        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged +=
                UpdateHearts;
        }
    }

    void Start()
    {
        if (playerHealth != null)
        {
            previousHealth =
                playerHealth.CurrentHealth;

            UpdateHearts(previousHealth);
        }
    }

    void OnDisable()
    {
        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged -=
                UpdateHearts;
        }
    }

    void Update()
    {
        for (int i = 0; i < hearts.Length; i++)
        {
            if (hearts[i] == null)
                continue;

            hearts[i].transform.localScale =
                Vector3.MoveTowards(
                    hearts[i].transform.localScale,
                    originalScales[i],
                    animationSpeed *
                    Time.unscaledDeltaTime
                );
        }
    }

    public void UpdateHearts(int health)
    {
        for (int i = 0; i < hearts.Length; i++)
        {
            if (hearts[i] == null)
                continue;

            bool hasHeart = i < health;

            if (hideEmptyHearts)
            {
                hearts[i].enabled = hasHeart;
            }
            else
            {
                hearts[i].enabled = true;

                hearts[i].sprite = hasHeart
                    ? fullHeart
                    : emptyHeart;
            }

            if (hasHeart && fullHeart != null)
            {
                hearts[i].sprite = fullHeart;
            }

            if (health != previousHealth && hasHeart)
            {
                hearts[i].transform.localScale =
                    originalScales[i] * popScale;
            }
        }

        previousHealth = health;
    }
}