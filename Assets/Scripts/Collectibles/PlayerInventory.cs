
using UnityEngine;
using System;

public class PlayerInventory : MonoBehaviour
{
    [Header("Coleccionables")]
    [SerializeField]
    private int collectibles = 0;

    public int Collectibles => collectibles;

    public event Action<int> OnCollectiblesChanged;

    public void AddCollectible(int amount = 1)
    {
        if (amount <= 0)
            return;

        collectibles += amount;

        OnCollectiblesChanged?.Invoke(collectibles);

        Debug.Log(
            "Coleccionables recogidos: " + collectibles
        );
    }

    public void ResetInventory()
    {
        collectibles = 0;

        OnCollectiblesChanged?.Invoke(collectibles);
    }
}
