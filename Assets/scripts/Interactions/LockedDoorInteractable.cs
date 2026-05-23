using StarterAssets;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class LockedDoorInteractable : MonoBehaviour, IWorldInteractable
{
    [Header("Required Collectible")]
    [SerializeField] private string requiredCollectibleId = "door_key";
    [SerializeField] private int requiredAmount = 1;

    [Header("Prompt")]
    [SerializeField] private string lockedPromptText = "检查门锁";
    [SerializeField] private string openPromptText = "打开门";
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private Transform[] promptAnchors;
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.35f, 0f);

    [Header("Messages")]
    [SerializeField] [TextArea(2, 5)] private string missingItemMessage = "门锁住了，似乎需要某样东西才能打开。";
    [SerializeField] [TextArea(2, 5)] private string openDoorMessage = "你打开了这扇门。";
    [SerializeField] private float messageDuration = 2f;

    [Header("Behavior")]
    [SerializeField] private bool consumeRequiredItem = false;
    [SerializeField] private bool removeFromBackpackWhenConsumed = true;

    private Collider cachedCollider;
    private Transform playerTransform;

    private void Awake()
    {
        cachedCollider = GetComponent<Collider>();

        ThirdPersonController playerController = FindObjectOfType<ThirdPersonController>();
        if (playerController != null)
        {
            playerTransform = playerController.transform;
        }
    }

    public void Interact()
    {
        CollectibleInventory inventory = CollectibleInventory.ActiveInstance;
        bool hasRequiredItem = inventory != null && inventory.HasCollectible(requiredCollectibleId, requiredAmount);
        if (!hasRequiredItem)
        {
            ShowInteractionMessage(missingItemMessage);
            return;
        }

        if (consumeRequiredItem && inventory != null)
        {
            inventory.RemoveCollectible(requiredCollectibleId, requiredAmount);
            if (removeFromBackpackWhenConsumed && BackpackContentsNode.ActiveInstance != null)
            {
                BackpackContentsNode.ActiveInstance.RemoveRuntimeItem(requiredCollectibleId);
            }
        }

        ShowInteractionMessage(openDoorMessage);
        gameObject.SetActive(false);
    }

    public string GetPromptText(KeyCode interactKey)
    {
        CollectibleInventory inventory = CollectibleInventory.ActiveInstance;
        bool hasRequiredItem = inventory != null && inventory.HasCollectible(requiredCollectibleId, requiredAmount);
        string actionText = hasRequiredItem ? openPromptText : lockedPromptText;
        return $"按[{interactKey}]{actionText}";
    }

    public Vector3 GetPromptWorldPosition()
    {
        Transform resolvedAnchor = GetBestPromptAnchor();
        if (resolvedAnchor != null)
        {
            return resolvedAnchor.position;
        }

        if (cachedCollider == null)
        {
            cachedCollider = GetComponent<Collider>();
        }

        Bounds bounds = cachedCollider.bounds;
        return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z) + promptOffset;
    }

    private Transform GetBestPromptAnchor()
    {
        if (promptAnchors != null && promptAnchors.Length > 0)
        {
            if (playerTransform == null)
            {
                ThirdPersonController playerController = FindObjectOfType<ThirdPersonController>();
                if (playerController != null)
                {
                    playerTransform = playerController.transform;
                }
            }

            if (playerTransform == null)
            {
                for (int i = 0; i < promptAnchors.Length; i++)
                {
                    if (promptAnchors[i] != null)
                    {
                        return promptAnchors[i];
                    }
                }
            }
            else
            {
                Transform nearestAnchor = null;
                float nearestDistance = float.MaxValue;

                for (int i = 0; i < promptAnchors.Length; i++)
                {
                    Transform candidate = promptAnchors[i];
                    if (candidate == null)
                    {
                        continue;
                    }

                    float distance = Vector3.Distance(playerTransform.position, candidate.position);
                    if (distance < nearestDistance)
                    {
                        nearestDistance = distance;
                        nearestAnchor = candidate;
                    }
                }

                if (nearestAnchor != null)
                {
                    return nearestAnchor;
                }
            }
        }

        return promptAnchor;
    }

    private void ShowInteractionMessage(string message)
    {
        InteractionMessageController messageController = InteractionMessageController.ActiveInstance;
        if (messageController != null)
        {
            messageController.ShowMessage(message, messageDuration);
            return;
        }

        Debug.Log(message, this);
    }
}
