using System.Collections.Generic;
using UnityEngine;

public class CollectibleInventory : MonoBehaviour
{
    private readonly Dictionary<string, int> collectedCounts = new Dictionary<string, int>();

    public static CollectibleInventory ActiveInstance { get; private set; }

    private void Awake()
    {
        if (ActiveInstance == null)
        {
            ActiveInstance = this;
            return;
        }

        if (ActiveInstance != this)
        {
            Debug.LogWarning("Multiple CollectibleInventory instances found. Using the first active instance.", this);
        }
    }

    private void OnDestroy()
    {
        if (ActiveInstance == this)
        {
            ActiveInstance = null;
        }
    }

    public void AddCollectible(string collectibleId, int amount = 1)
    {
        if (string.IsNullOrWhiteSpace(collectibleId) || amount <= 0)
        {
            return;
        }

        if (!collectedCounts.ContainsKey(collectibleId))
        {
            collectedCounts.Add(collectibleId, amount);
            return;
        }

        collectedCounts[collectibleId] += amount;
    }

    public bool HasCollectible(string collectibleId, int requiredAmount = 1)
    {
        if (string.IsNullOrWhiteSpace(collectibleId) || requiredAmount <= 0)
        {
            return false;
        }

        return collectedCounts.TryGetValue(collectibleId, out int currentAmount) && currentAmount >= requiredAmount;
    }

    public int GetCollectibleCount(string collectibleId)
    {
        if (string.IsNullOrWhiteSpace(collectibleId))
        {
            return 0;
        }

        return collectedCounts.TryGetValue(collectibleId, out int currentAmount) ? currentAmount : 0;
    }

    public bool HasAllCollectibles(params string[] collectibleIds)
    {
        if (collectibleIds == null || collectibleIds.Length == 0)
        {
            return false;
        }

        for (int i = 0; i < collectibleIds.Length; i++)
        {
            if (!HasCollectible(collectibleIds[i]))
            {
                return false;
            }
        }

        return true;
    }

    public bool RemoveCollectible(string collectibleId, int amount = 1)
    {
        if (string.IsNullOrWhiteSpace(collectibleId) || amount <= 0)
        {
            return false;
        }

        if (!collectedCounts.TryGetValue(collectibleId, out int currentAmount) || currentAmount < amount)
        {
            return false;
        }

        currentAmount -= amount;
        if (currentAmount <= 0)
        {
            collectedCounts.Remove(collectibleId);
            return true;
        }

        collectedCounts[collectibleId] = currentAmount;
        return true;
    }

    public void SetCollectibleCount(string collectibleId, int amount)
    {
        if (string.IsNullOrWhiteSpace(collectibleId))
        {
            return;
        }

        if (amount <= 0)
        {
            collectedCounts.Remove(collectibleId);
            return;
        }

        collectedCounts[collectibleId] = amount;
    }
}
