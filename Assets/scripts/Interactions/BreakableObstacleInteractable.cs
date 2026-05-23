using UnityEngine;
using StarterAssets;

[RequireComponent(typeof(Collider))]
public class BreakableObstacleInteractable : MonoBehaviour, IDamageable
{
    [Header("Prompt")]
    [SerializeField] private string nearbyPromptText = "用撬棍攻击以清理道路";
    [SerializeField] private float promptRange = 2.5f;
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.5f, 0f);
    [SerializeField] private Color promptColor = new Color(0.95f, 0.97f, 1f, 1f);

    [Header("Optional")]
    [SerializeField] private GameObject objectToHide;
    [SerializeField] private bool destroyRootObject = false;

    [Header("Debug")]
    [SerializeField] private string breakMessage = "障碍已被清除";

    private bool isBroken;
    private Collider cachedCollider;
    private Transform playerTransform;
    private Camera mainCamera;
    private SimpleAttackController attackController;

    private void Awake()
    {
        cachedCollider = GetComponent<Collider>();

        ThirdPersonController playerController = FindObjectOfType<ThirdPersonController>();
        if (playerController != null)
        {
            playerTransform = playerController.transform;
        }

        attackController = FindObjectOfType<SimpleAttackController>();

        mainCamera = Camera.main;
    }

    private void OnGUI()
    {
        if (isBroken || string.IsNullOrWhiteSpace(nearbyPromptText))
        {
            return;
        }

        if (InteractionMessageController.HideWorldPrompts || GateStartupCutsceneDirector.HideWorldPrompts)
        {
            return;
        }

        if (playerTransform == null)
        {
            ThirdPersonController playerController = FindObjectOfType<ThirdPersonController>();
            if (playerController != null)
            {
                playerTransform = playerController.transform;
            }
        }

        if (mainCamera == null && Camera.main != null)
        {
            mainCamera = Camera.main;
        }

        if (playerTransform == null || mainCamera == null)
        {
            return;
        }

        if (attackController == null)
        {
            attackController = FindObjectOfType<SimpleAttackController>();
        }

        if (attackController == null || !attackController.IsCrowbarEquipped)
        {
            return;
        }

        Vector3 promptWorldPosition = GetPromptWorldPosition();
        Vector3 horizontalToPlayer = playerTransform.position - promptWorldPosition;
        horizontalToPlayer.y = 0f;
        if (horizontalToPlayer.sqrMagnitude > promptRange * promptRange)
        {
            return;
        }

        Vector3 screenPosition = mainCamera.WorldToScreenPoint(promptWorldPosition);
        if (screenPosition.z <= 0f)
        {
            return;
        }

        GUIStyle style = new GUIStyle(GUI.skin.box)
        {
            fontSize = 20,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };
        style.normal.textColor = promptColor;

        float width = 280f;
        float height = 46f;
        float screenX = screenPosition.x - width * 0.5f;
        float screenY = Screen.height - screenPosition.y - height;
        GUI.Box(new Rect(screenX, screenY, width, height), nearbyPromptText, style);
    }

    public void ReceiveHit(int damage, Vector3 hitPoint, Vector3 hitDirection)
    {
        if (isBroken)
        {
            return;
        }

        isBroken = true;

        if (!string.IsNullOrWhiteSpace(breakMessage))
        {
            Debug.Log(breakMessage, this);
        }

        if (destroyRootObject)
        {
            Destroy(gameObject);
            return;
        }

        GameObject target = objectToHide != null ? objectToHide : gameObject;
        target.SetActive(false);
    }

    private Vector3 GetPromptWorldPosition()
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
