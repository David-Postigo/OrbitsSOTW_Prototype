
using UnityEngine;
using TMPro;

public class CollectibleUI : MonoBehaviour
{
    [Header("Referencias")]
    public PlayerInventory inventory;
    public TMP_Text collectibleText;

    [Header("Contador")]
    public bool showTotal = true;

    [Min(1)]
    public int totalCollectibles = 10;

    [Header("Animacion de la UI")]
    public float popScale = 1.25f;
    public float popSmoothSpeed = 8f;

    private Vector3 initialScale;

    void Awake()
    {
        if (collectibleText != null)
        {
            initialScale =
                collectibleText.transform.localScale;
        }
    }

    void OnEnable()
    {
        if (inventory != null)
        {
            inventory.OnCollectiblesChanged +=
                UpdateCounter;

            RefreshText(inventory.Collectibles);
        }
    }

    void OnDisable()
    {
        if (inventory != null)
        {
            inventory.OnCollectiblesChanged -=
                UpdateCounter;
        }
    }

    void Update()
    {
        if (collectibleText == null)
            return;

        collectibleText.transform.localScale =
            Vector3.MoveTowards(
                collectibleText.transform.localScale,
                initialScale,
                popSmoothSpeed * Time.unscaledDeltaTime
            );
    }

    void UpdateCounter(int amount)
    {
        RefreshText(amount);

        if (collectibleText != null)
        {
            collectibleText.transform.localScale =
                initialScale * popScale;
        }
    }

    void RefreshText(int amount)
    {
        if (collectibleText == null)
            return;

        if (showTotal)
        {
            collectibleText.text =
                amount + " / " + totalCollectibles;
        }
        else
        {
            collectibleText.text =
                amount.ToString();
        }
    }
}
