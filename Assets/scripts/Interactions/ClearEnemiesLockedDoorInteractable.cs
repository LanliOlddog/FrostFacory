using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ClearEnemiesLockedDoorInteractable : MonoBehaviour, IWorldInteractable
{
    [Header("Enemies")]
    [SerializeField] private GameObject[] requiredEnemies;

    [Header("Prompt")]
    [SerializeField] private string lockedPromptText = "检查门锁";
    [SerializeField] private string openPromptText = "打开门";
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.35f, 0f);

    [Header("Messages")]
    [SerializeField] [TextArea(2, 5)] private string lockedMessage = "附近的威胁还没有清除，这扇门现在无法打开。";
    [SerializeField] [TextArea(2, 5)] private string openMessage = "障碍已经扫清，门打开了。";
    [SerializeField] private float messageDuration = 2f;

    [Header("Behavior")]
    [SerializeField] private bool autoOpenWhenAllEnemiesGone = true;

    private Collider cachedCollider;
    private bool isOpen;

    private void Awake()
    {
        cachedCollider = GetComponent<Collider>();
    }

    private void Update()
    {
        if (isOpen || !autoOpenWhenAllEnemiesGone)
        {
            return;
        }

        if (AreAllRequiredEnemiesGone())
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

        if (!AreAllRequiredEnemiesGone())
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

        string actionText = AreAllRequiredEnemiesGone() ? openPromptText : lockedPromptText;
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

    private bool AreAllRequiredEnemiesGone()
    {
        if (requiredEnemies == null || requiredEnemies.Length == 0)
        {
            return true;
        }

        for (int i = 0; i < requiredEnemies.Length; i++)
        {
            GameObject enemy = requiredEnemies[i];
            if (enemy != null && enemy.activeInHierarchy)
            {
                return false;
            }
        }

        return true;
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
