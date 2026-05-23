using UnityEngine;

[RequireComponent(typeof(Collider))]
public class FurnaceCircuitLockedDoorInteractable : MonoBehaviour, IWorldInteractable
{
    [Header("Requirement")]
    [SerializeField] private FurnaceCircuitRepairInteractable requiredFurnaceCircuit;

    [Header("Prompt")]
    [SerializeField] private string lockedPromptText = "检查门锁";
    [SerializeField] private string openPromptText = "打开门";
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.35f, 0f);

    [Header("Messages")]
    [SerializeField] [TextArea(2, 5)] private string lockedMessage = "熔炉电路尚未修复，这扇门仍然锁着。";
    [SerializeField] [TextArea(2, 5)] private string openMessage = "随着熔炉电路恢复，这扇门也开启了。";
    [SerializeField] private float messageDuration = 2f;

    [Header("Behavior")]
    [SerializeField] private bool autoOpenWhenRepaired = true;

    private Collider cachedCollider;
    private bool isOpen;

    private void Awake()
    {
        cachedCollider = GetComponent<Collider>();

        if (requiredFurnaceCircuit == null)
        {
            requiredFurnaceCircuit = FindObjectOfType<FurnaceCircuitRepairInteractable>();
        }
    }

    private void Update()
    {
        if (isOpen || !autoOpenWhenRepaired)
        {
            return;
        }

        if (requiredFurnaceCircuit != null && requiredFurnaceCircuit.IsRepaired)
        {
            OpenDoor(false);
        }
    }

    public void Interact()
    {
        if (isOpen)
        {
            return;
        }

        bool isRepaired = requiredFurnaceCircuit != null && requiredFurnaceCircuit.IsRepaired;
        if (!isRepaired)
        {
            ShowInteractionMessage(lockedMessage);
            return;
        }

        OpenDoor(true);
    }

    public string GetPromptText(KeyCode interactKey)
    {
        if (isOpen)
        {
            return string.Empty;
        }

        bool isRepaired = requiredFurnaceCircuit != null && requiredFurnaceCircuit.IsRepaired;
        string actionText = isRepaired ? openPromptText : lockedPromptText;
        return $"按[{interactKey}]{actionText}";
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

    private void OpenDoor(bool showMessage)
    {
        if (isOpen)
        {
            return;
        }

        isOpen = true;

        if (showMessage)
        {
            ShowInteractionMessage(openMessage);
        }

        gameObject.SetActive(false);
    }

    private void ShowInteractionMessage(string message)
    {
        InteractionMessageController messageController = InteractionMessageController.ActiveInstance ?? FindObjectOfType<InteractionMessageController>();
        if (messageController != null)
        {
            messageController.ShowMessage(message, messageDuration);
            return;
        }

        Debug.Log(message, this);
    }
}
