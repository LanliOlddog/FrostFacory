using UnityEngine;

public class PlayerInteractor : MonoBehaviour
{
    [Header("Interaction")]
    [SerializeField] private float interactionRadius = 2.5f;
    [SerializeField] [Range(0f, 180f)] private float interactionAngle = 90f;
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private Vector3 overlapOffset = new Vector3(0f, 1f, 0f);
    [SerializeField] private LayerMask interactableLayers = ~0;
    [SerializeField] private float ladderInteractBlockDuration = 0.2f;

    private IWorldInteractable currentInteractable;
    private Camera mainCamera;

    public bool HasActiveInteractable => currentInteractable != null;

    private void Awake()
    {
        mainCamera = Camera.main;
    }

    private void Update()
    {
        if (mainCamera == null && Camera.main != null)
        {
            mainCamera = Camera.main;
        }

        FindNearestInteractable();

        if (InteractionMessageController.HideWorldPrompts)
        {
            return;
        }

        if (currentInteractable != null && Input.GetKeyDown(interactKey))
        {
            currentInteractable.Interact();
            InteractionInputBlocker.BlockForSeconds(ladderInteractBlockDuration);
        }
    }

    private void FindNearestInteractable()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position + overlapOffset, interactionRadius, interactableLayers);

        float nearestDistance = float.MaxValue;
        IWorldInteractable nearestInteractable = null;

        foreach (Collider hit in hits)
        {
            IWorldInteractable interactable = ResolveInteractable(hit);

            if (interactable == null)
            {
                continue;
            }

            Vector3 interactablePosition = interactable.GetPromptWorldPosition();
            float distance = Vector3.Distance(transform.position, interactablePosition);
            Vector3 directionToTarget = interactablePosition - transform.position;
            directionToTarget.y = 0f;

            if (directionToTarget.sqrMagnitude <= 0.001f)
            {
                continue;
            }

            float angleToTarget = Vector3.Angle(transform.forward, directionToTarget.normalized);
            if (angleToTarget > interactionAngle * 0.5f)
            {
                continue;
            }

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestInteractable = interactable;
            }
        }

        currentInteractable = nearestInteractable;
    }

    private IWorldInteractable ResolveInteractable(Collider hit)
    {
        MonoBehaviour[] components = hit.GetComponentsInParent<MonoBehaviour>();
        foreach (MonoBehaviour component in components)
        {
            if (component is IWorldInteractable interactable)
            {
                return interactable;
            }
        }

        return null;
    }

    private void OnGUI()
    {
        if (InteractionMessageController.HideWorldPrompts || GateStartupCutsceneDirector.HideWorldPrompts || currentInteractable == null || mainCamera == null)
        {
            return;
        }

        Vector3 worldPosition = currentInteractable.GetPromptWorldPosition();
        Vector3 screenPosition = mainCamera.WorldToScreenPoint(worldPosition);

        if (screenPosition.z <= 0f)
        {
            return;
        }

        string prompt = currentInteractable.GetPromptText(interactKey);
        GUIStyle style = new GUIStyle(GUI.skin.box)
        {
            fontSize = 20,
            alignment = TextAnchor.MiddleCenter
        };

        float width = 240f;
        float height = 40f;
        float screenX = screenPosition.x - width * 0.5f;
        float screenY = Screen.height - screenPosition.y - height;
        Rect rect = new Rect(screenX, screenY, width, height);
        GUI.Box(rect, prompt, style);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position + overlapOffset, interactionRadius);

        Vector3 origin = transform.position + overlapOffset;
        Vector3 leftBoundary = Quaternion.Euler(0f, -interactionAngle * 0.5f, 0f) * transform.forward;
        Vector3 rightBoundary = Quaternion.Euler(0f, interactionAngle * 0.5f, 0f) * transform.forward;

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(origin, origin + leftBoundary.normalized * interactionRadius);
        Gizmos.DrawLine(origin, origin + rightBoundary.normalized * interactionRadius);
        Gizmos.DrawLine(origin, origin + transform.forward.normalized * interactionRadius);
    }
}
