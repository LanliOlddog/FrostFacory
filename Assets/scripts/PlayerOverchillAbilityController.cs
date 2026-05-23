using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PlayerOverchillAbilityController : MonoBehaviour
{
    [Header("Ability")]
    [SerializeField] private bool isUnlocked;
    [SerializeField] private float detectionRange = 14f;
    [SerializeField] private float overchillHoldDuration = 2.2f;
    [SerializeField] private LayerMask abilityLayers = ~0;
    [SerializeField] private Color promptColor = new Color(0.88f, 0.97f, 1f, 1f);

    private Camera mainCamera;
    private PlayerConcentrationController concentrationController;
    private SimpleAttackController attackController;
    private OverchillableEnemy currentTarget;
    private float overchillHoldTimer;
    private int overchillCastCount;

    public bool IsUnlocked => isUnlocked;
    public OverchillableEnemy CurrentTarget => currentTarget;
    public int OverchillCastCount => overchillCastCount;

    private void Awake()
    {
        mainCamera = Camera.main;
        concentrationController = GetComponent<PlayerConcentrationController>();
        attackController = GetComponent<SimpleAttackController>();
    }

    private void Update()
    {
        if (mainCamera == null && Camera.main != null)
        {
            mainCamera = Camera.main;
        }

        bool canUseAbility = isUnlocked &&
                             concentrationController != null &&
                             concentrationController.Concentrate;

        if (!canUseAbility)
        {
            ClearCurrentTarget();
            if (attackController != null)
            {
                attackController.SetAttackLocked(false);
            }

            return;
        }

        FindCurrentTarget();

        bool hasValidTarget = currentTarget != null && !currentTarget.IsOverchilled;
        if (attackController != null)
        {
            attackController.SetAttackLocked(hasValidTarget);
        }

        if (!hasValidTarget)
        {
            overchillHoldTimer = 0f;
            return;
        }

        if (IsAbilityHeld())
        {
            overchillHoldTimer += Time.deltaTime;
            if (overchillHoldTimer >= overchillHoldDuration)
            {
                currentTarget.ApplyOverchill();
                overchillCastCount++;
                overchillHoldTimer = 0f;
                ClearCurrentTarget();

                if (attackController != null)
                {
                    attackController.SetAttackLocked(false);
                }
            }
        }
        else
        {
            overchillHoldTimer = 0f;
        }
    }

    private void FindCurrentTarget()
    {
        if (mainCamera == null)
        {
            ClearCurrentTarget();
            return;
        }

        Ray centerRay = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (Physics.Raycast(centerRay, out RaycastHit hit, detectionRange, abilityLayers, QueryTriggerInteraction.Collide))
        {
            OverchillableEnemy newTarget = hit.collider.GetComponentInParent<OverchillableEnemy>();
            SetCurrentTarget(newTarget);
            return;
        }

        ClearCurrentTarget();
    }

    private void SetCurrentTarget(OverchillableEnemy target)
    {
        if (currentTarget == target)
        {
            if (currentTarget != null)
            {
                currentTarget.SetHighlighted(!currentTarget.IsOverchilled);
            }

            return;
        }

        if (currentTarget != null)
        {
            currentTarget.SetHighlighted(false);
        }

        currentTarget = target;

        if (currentTarget != null)
        {
            currentTarget.SetHighlighted(!currentTarget.IsOverchilled);
        }
    }

    private void ClearCurrentTarget()
    {
        if (currentTarget != null)
        {
            currentTarget.SetHighlighted(false);
        }

        currentTarget = null;
        overchillHoldTimer = 0f;
    }

    private void OnGUI()
    {
        if (currentTarget == null || currentTarget.IsOverchilled || mainCamera == null)
        {
            return;
        }

        Vector3 screenPosition = mainCamera.WorldToScreenPoint(currentTarget.GetPromptWorldPosition());
        if (screenPosition.z <= 0f)
        {
            return;
        }

        GUIStyle style = new GUIStyle(GUI.skin.box)
        {
            fontSize = 20,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = promptColor }
        };

        float width = 220f;
        float height = 40f;
        float screenX = screenPosition.x - width * 0.5f;
        float screenY = Screen.height - screenPosition.y - height;
        GUI.Box(new Rect(screenX, screenY, width, height), currentTarget.GetPromptText(), style);

        float progress = Mathf.Clamp01(overchillHoldTimer / Mathf.Max(0.001f, overchillHoldDuration));
        string progressText = $"Hold LMB {overchillHoldTimer:0.0}/{overchillHoldDuration:0.0}s";
        GUI.Box(new Rect(screenX, screenY + height + 6f, width, height - 8f), progressText);

        Rect barBackground = new Rect(screenX, screenY + height + 42f, width, 10f);
        GUI.Box(barBackground, GUIContent.none);
        Color previousColor = GUI.color;
        GUI.color = promptColor;
        GUI.DrawTexture(new Rect(barBackground.x + 2f, barBackground.y + 2f, (barBackground.width - 4f) * progress, barBackground.height - 4f), Texture2D.whiteTexture);
        GUI.color = previousColor;
    }

    public void UnlockOverchill()
    {
        isUnlocked = true;
    }

    public void SetOverchillUnlocked(bool unlocked)
    {
        isUnlocked = unlocked;
        if (!isUnlocked)
        {
            ClearCurrentTarget();
        }
    }

    private bool IsAbilityHeld()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null && Mouse.current.leftButton.isPressed)
        {
            return true;
        }
#endif
        return Input.GetMouseButton(0);
    }
}
