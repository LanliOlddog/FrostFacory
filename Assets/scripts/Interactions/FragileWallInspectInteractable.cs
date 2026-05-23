using UnityEngine;

[RequireComponent(typeof(Collider))]
public class FragileWallInspectInteractable : MonoBehaviour, IWorldInteractable
{
    [Header("Prompt")]
    [SerializeField] private string inspectPromptText = "查看墙体";
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.35f, 0f);

    [Header("Message")]
    [SerializeField] [TextArea(2, 5)] private string inspectMessage = "冰暴席卷下急速降温的墙体，似乎快达到脆弱的阈值";
    [SerializeField] private float messageDuration = 2.5f;
    [SerializeField] private bool lockPlayerWhileShowing = true;

    private Collider cachedCollider;

    private void Awake()
    {
        cachedCollider = GetComponent<Collider>();
    }

    public void Interact()
    {
        InteractionMessageController messageController = InteractionMessageController.ActiveInstance ?? FindObjectOfType<InteractionMessageController>();
        if (messageController != null)
        {
            messageController.ShowMessage(inspectMessage, messageDuration, lockPlayerWhileShowing);
            return;
        }

        Debug.Log(inspectMessage, this);
    }

    public string GetPromptText(KeyCode interactKey)
    {
        return $"按[{interactKey}]{inspectPromptText}";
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
}
