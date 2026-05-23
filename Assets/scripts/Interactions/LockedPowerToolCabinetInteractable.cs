using UnityEngine;

[RequireComponent(typeof(Collider))]
public class LockedPowerToolCabinetInteractable : MonoBehaviour, IWorldInteractable
{
    [Header("Required Key")]
    [SerializeField] private string cabinetKeyId = "tool_cabinet_key";

    [Header("Reward")]
    [SerializeField] private string rewardItemId = "emergency_power";
    [SerializeField] private string rewardDisplayName = "应急电源";
    [SerializeField] private string rewardItemType = "QuestItem";
    [SerializeField] private string rewardDetailTitle = "应急电源";
    [SerializeField] [TextArea(3, 10)] private string rewardDetailText = "一组还能工作的应急电源，足够让临时设备恢复供电。";
    [SerializeField] private int rewardAmount = 1;

    [Header("Prompt")]
    [SerializeField] private string promptText = "打开工具柜";
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.35f, 0f);

    [Header("State")]
    [SerializeField] private GameObject openedCabinetVisual;
    [SerializeField] private bool canOnlyOpenOnce = true;

    [Header("Messages")]
    [SerializeField] private string missingKeyMessage = "工具柜锁住了，缺少工具柜钥匙。";
    [SerializeField] private string rewardMessage = "你打开了工具柜，获得了应急电源。";
    [SerializeField] private string alreadyOpenedMessage = "工具柜已经被打开过了。";
    [SerializeField] private float messageDuration = 1.8f;

    private Collider cachedCollider;
    private bool hasOpened;

    private void Awake()
    {
        cachedCollider = GetComponent<Collider>();
    }

    public void Interact()
    {
        if (hasOpened && canOnlyOpenOnce)
        {
            ShowMessage(alreadyOpenedMessage, false);
            return;
        }

        CollectibleInventory inventory = CollectibleInventory.ActiveInstance;
        bool hasCabinetKey = inventory != null && inventory.HasCollectible(cabinetKeyId);
        if (!hasCabinetKey)
        {
            ShowMessage(missingKeyMessage, false);
            return;
        }

        if (inventory != null)
        {
            inventory.AddCollectible(rewardItemId, rewardAmount);
        }

        if (BackpackContentsNode.ActiveInstance != null)
        {
            BackpackContentsNode.ActiveInstance.AddRuntimeItem(new BackpackItemConfig
            {
                id = rewardItemId,
                displayName = rewardDisplayName,
                itemType = rewardItemType,
                detailTitle = string.IsNullOrWhiteSpace(rewardDetailTitle) ? rewardDisplayName : rewardDetailTitle,
                contentText = rewardDetailText
            });
        }

        if (openedCabinetVisual != null)
        {
            openedCabinetVisual.SetActive(true);
        }

        hasOpened = true;
        ShowMessage(rewardMessage, true);
    }

    public string GetPromptText(KeyCode interactKey)
    {
        return $"按[{interactKey}]{promptText}";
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

    private void ShowMessage(string message, bool lockPlayer)
    {
        InteractionMessageController messageController = InteractionMessageController.ActiveInstance;
        if (messageController != null)
        {
            messageController.ShowMessage(message, messageDuration, lockPlayer);
            return;
        }

        Debug.Log(message, this);
    }
}
