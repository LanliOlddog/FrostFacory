using UnityEngine;

[RequireComponent(typeof(Collider))]
public class InteractableObject : MonoBehaviour, IWorldInteractable
{
    [Header("Interaction")]
    [SerializeField] private string interactMessage = "Interacted with object.";
    [SerializeField] private GameObject objectToShow;
    [SerializeField] private string showPromptText = "Open";
    [SerializeField] private string hidePromptText = "Close";

    [Header("Prompt")]
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.3f, 0f);

    private Collider cachedCollider;

    private void Awake()
    {
        cachedCollider = GetComponent<Collider>();
    }

    public void Interact()
    {
        Debug.Log($"{name}: {interactMessage}", this);

        if (objectToShow != null)
        {
            objectToShow.SetActive(!objectToShow.activeSelf);
        }
    }

    public string GetPromptText(KeyCode interactKey)
    {
        string actionText = "Interact";

        if (objectToShow != null)
        {
            actionText = objectToShow.activeSelf ? hidePromptText : showPromptText;
        }

        return $"按下 [{interactKey}] 来 {actionText}";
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
