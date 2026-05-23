using UnityEngine;
using StarterAssets;

[RequireComponent(typeof(Collider))]
public class ElectricDoorInteractable : MonoBehaviour, IWorldInteractable
{
    [Header("References")]
    [SerializeField] private PowerBoxInteractable requiredPowerBox;

    [Header("Prompt")]
    [SerializeField] private string lockedPromptText = "检查电控门";
    [SerializeField] private string openPromptText = "打开电控门";
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private Transform[] promptAnchors;
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.35f, 0f);

    [Header("Messages")]
    [SerializeField] [TextArea(2, 5)] private string noPowerMessage = "电控门没有通电，暂时无法打开。";
    [SerializeField] [TextArea(2, 5)] private string openDoorMessage = "电控门通电后开启。";
    [SerializeField] private float messageDuration = 2f;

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
        if (requiredPowerBox == null || !requiredPowerBox.IsActivated)
        {
            ShowInteractionMessage(noPowerMessage);
            return;
        }

        ShowInteractionMessage(openDoorMessage);
        gameObject.SetActive(false);
    }

    public string GetPromptText(KeyCode interactKey)
    {
        string actionText = requiredPowerBox != null && requiredPowerBox.IsActivated ? openPromptText : lockedPromptText;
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
