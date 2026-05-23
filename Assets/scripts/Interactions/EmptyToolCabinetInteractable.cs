using UnityEngine;

[RequireComponent(typeof(Collider))]
public class EmptyToolCabinetInteractable : MonoBehaviour, IWorldInteractable
{
    [Header("Prompt")]
    [SerializeField] private string promptText = "打开工具柜";
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.35f, 0f);

    [Header("Message")]
    [SerializeField] private string emptyMessage = "什么也没有";
    [SerializeField] private float messageDuration = 0.6f;

    private Collider cachedCollider;

    private void Awake()
    {
        cachedCollider = GetComponent<Collider>();
    }

    public void Interact()
    {
        InteractionMessageController messageController = InteractionMessageController.ActiveInstance;
        if (messageController != null)
        {
            messageController.ShowMessage(emptyMessage, messageDuration, false);
            return;
        }

        Debug.Log(emptyMessage, this);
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
}
