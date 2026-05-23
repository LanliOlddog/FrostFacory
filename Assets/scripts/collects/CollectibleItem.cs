using UnityEngine;

[RequireComponent(typeof(Collider))]
public class CollectibleItem : MonoBehaviour, IWorldInteractable
{
    [Header("Identity")]
    [SerializeField] private string collectibleId = "key_001";
    [SerializeField] private string displayName = "钥匙";
    [SerializeField] private int amount = 1;
    [SerializeField] private string backpackItemType = "QuestItem";
    [SerializeField] private string detailTitle = "钥匙";
    [SerializeField] [TextArea(3, 10)] private string detailText = "一把关键的通行钥匙。";

    [Header("Prompt")]
    [SerializeField] private string promptText = "拾取";
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.4f, 0f);

    [Header("Collect Result")]
    [SerializeField] private GameObject[] objectsToEnableOnCollect;
    [SerializeField] private bool destroyOnCollect = false;

    private Collider cachedCollider;
    private bool isCollected;

    public string CollectibleId => collectibleId;
    public bool IsCollected => isCollected;

    private void Awake()
    {
        cachedCollider = GetComponent<Collider>();
        TryHideIfAlreadyCollected();
    }

    public void Interact()
    {
        if (isCollected)
        {
            return;
        }

        CollectibleInventory inventory = CollectibleInventory.ActiveInstance;
        if (inventory != null)
        {
            inventory.AddCollectible(collectibleId, amount);
        }

        BackpackContentsNode contentsNode = BackpackContentsNode.ActiveInstance;
        if (contentsNode != null)
        {
            contentsNode.AddRuntimeItem(new BackpackItemConfig
            {
                id = collectibleId,
                displayName = displayName,
                itemType = backpackItemType,
                detailTitle = string.IsNullOrWhiteSpace(detailTitle) ? displayName : detailTitle,
                contentText = detailText
            });
        }

        for (int i = 0; i < objectsToEnableOnCollect.Length; i++)
        {
            if (objectsToEnableOnCollect[i] != null)
            {
                objectsToEnableOnCollect[i].SetActive(true);
            }
        }

        isCollected = true;
        Debug.Log($"Collected {displayName} ({collectibleId}) x{amount}.", this);

        if (destroyOnCollect)
        {
            Destroy(gameObject);
            return;
        }

        SetCollectedState(true);
    }

    public string GetPromptText(KeyCode interactKey)
    {
        if (isCollected)
        {
            return string.Empty;
        }

        return $"{promptText} {displayName}";
    }

    public Vector3 GetPromptWorldPosition()
    {
        if (promptAnchor != null)
        {
            return promptAnchor.position;
        }

        if (cachedCollider == null)
        {
            cachedCollider = GetComponent<Collider>();
        }

        Bounds bounds = cachedCollider.bounds;
        return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z) + promptOffset;
    }

    private void TryHideIfAlreadyCollected()
    {
        CollectibleInventory inventory = CollectibleInventory.ActiveInstance;
        if (inventory == null || !inventory.HasCollectible(collectibleId, amount))
        {
            return;
        }

        isCollected = true;
        SetCollectedState(true);
    }

    private void SetCollectedState(bool collected)
    {
        if (cachedCollider != null)
        {
            cachedCollider.enabled = !collected;
        }

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
            {
                renderers[i].enabled = !collected;
            }
        }
    }
}
