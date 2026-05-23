using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class BackpackItemConfig
{
    public string id;
    public string displayName;
    public string itemType;
    public string detailTitle;
    [TextArea(3, 10)] public string contentText;
}

[Serializable]
public class BackpackItemConfigCollection
{
    public BackpackItemConfig[] items;
}

public class BackpackContentsNode : MonoBehaviour
{
    [Header("Config")]
    [SerializeField] private TextAsset itemsConfigJson;

    [Header("Defaults")]
    [SerializeField] private Texture2D defaultLetterIcon;

    private BackpackItemConfigCollection cachedCollection;
    private readonly List<BackpackItemConfig> runtimeItems = new List<BackpackItemConfig>();

    public static BackpackContentsNode ActiveInstance { get; private set; }

    public Texture2D DefaultLetterIcon => defaultLetterIcon;

    private void Awake()
    {
        if (ActiveInstance == null)
        {
            ActiveInstance = this;
        }
        else if (ActiveInstance != this)
        {
            Debug.LogWarning("Multiple BackpackContentsNode instances found. Using the first active instance.", this);
        }

        Reload();
    }

    private void OnDestroy()
    {
        if (ActiveInstance == this)
        {
            ActiveInstance = null;
        }
    }

    private void OnValidate()
    {
        Reload();
    }

    public void Reload()
    {
        if (itemsConfigJson == null || string.IsNullOrWhiteSpace(itemsConfigJson.text))
        {
            cachedCollection = new BackpackItemConfigCollection
            {
                items = Array.Empty<BackpackItemConfig>()
            };
            return;
        }

        cachedCollection = JsonUtility.FromJson<BackpackItemConfigCollection>(itemsConfigJson.text);
        if (cachedCollection == null || cachedCollection.items == null)
        {
            cachedCollection = new BackpackItemConfigCollection
            {
                items = Array.Empty<BackpackItemConfig>()
            };
        }
    }

    public BackpackItemConfig[] GetItems()
    {
        if (cachedCollection == null)
        {
            Reload();
        }

        BackpackItemConfig[] configItems = cachedCollection.items ?? Array.Empty<BackpackItemConfig>();
        if (runtimeItems.Count == 0)
        {
            return configItems;
        }

        BackpackItemConfig[] combinedItems = new BackpackItemConfig[configItems.Length + runtimeItems.Count];
        Array.Copy(configItems, combinedItems, configItems.Length);
        runtimeItems.CopyTo(combinedItems, configItems.Length);
        return combinedItems;
    }

    public void AddRuntimeItem(BackpackItemConfig item)
    {
        if (item == null || string.IsNullOrWhiteSpace(item.id))
        {
            return;
        }

        BackpackItemConfig[] currentItems = GetItems();
        for (int i = 0; i < currentItems.Length; i++)
        {
            if (string.Equals(currentItems[i].id, item.id, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
        }

        runtimeItems.Add(item);
    }

    public void RemoveRuntimeItem(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
        {
            return;
        }

        for (int i = runtimeItems.Count - 1; i >= 0; i--)
        {
            if (string.Equals(runtimeItems[i].id, itemId, StringComparison.OrdinalIgnoreCase))
            {
                runtimeItems.RemoveAt(i);
            }
        }
    }
}
