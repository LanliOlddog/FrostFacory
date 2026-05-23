using UnityEngine;

[RequireComponent(typeof(Collider))]
public class BZoneKeyCabinetInteractable : MonoBehaviour, IWorldInteractable
{
    [Header("Reward")]
    [SerializeField] private string rewardItemId = "b_zone_key";
    [SerializeField] private string rewardDisplayName = "B区钥匙";
    [SerializeField] private string rewardItemType = "QuestItem";
    [SerializeField] private string rewardDetailTitle = "B区钥匙";
    [SerializeField] [TextArea(2, 5)] private string rewardDetailText = "一把标记着 B 区的钥匙，也许能打开那里的门锁。";

    [Header("Prompt")]
    [SerializeField] private string openPromptText = "打开储物柜";
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.35f, 0f);

    [Header("Message")]
    [SerializeField] [TextArea(2, 5)] private string rewardMessage = "获得B区钥匙";
    [SerializeField] private float messageDuration = 1.8f;

    [Header("State")]
    [SerializeField] private bool interactOnlyOnce = true;

    private Collider cachedCollider;
    private bool hasCollected;

    private void Awake()
    {
        cachedCollider = GetComponent<Collider>();

        CollectibleInventory inventory = CollectibleInventory.ActiveInstance;
        if (inventory != null && inventory.HasCollectible(rewardItemId))
        {
            hasCollected = true;
        }
    }

    public void Interact()
    {
        if (hasCollected && interactOnlyOnce)
        {
            return;
        }

        CollectibleInventory inventory = CollectibleInventory.ActiveInstance;
        if (inventory != null)
        {
            inventory.AddCollectible(rewardItemId);
        }

        if (BackpackContentsNode.ActiveInstance != null)
        {
            BackpackContentsNode.ActiveInstance.AddRuntimeItem(new BackpackItemConfig
            {
                id = rewardItemId,
                displayName = rewardDisplayName,
                itemType = rewardItemType,
                detailTitle = rewardDetailTitle,
                contentText = rewardDetailText
            });
        }

        hasCollected = true;
        ShowInteractionMessage(rewardMessage);

        if (interactOnlyOnce)
        {
            gameObject.SetActive(false);
        }
    }

    public string GetPromptText(KeyCode interactKey)
    {
        if (hasCollected && interactOnlyOnce)
        {
            return string.Empty;
        }

        return $"按[{interactKey}]{openPromptText}";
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

    private void ShowInteractionMessage(string message)
    {
        InteractionMessageController messageController = InteractionMessageController.ActiveInstance ?? FindObjectOfType<InteractionMessageController>();
        if (messageController != null)
        {
            messageController.ShowMessage(message, messageDuration, false);
            return;
        }

        Debug.Log(message, this);
    }
}
