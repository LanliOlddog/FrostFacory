using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PlayerFrostAbilityController : MonoBehaviour
{
    [Header("Ability")]
    [SerializeField] private float detectionRange = 12f;
    [SerializeField] private float freezeHoldDuration = 3f;
    [SerializeField] private LayerMask abilityLayers = ~0;
    [SerializeField] private Color promptColor = new Color(0.85f, 0.98f, 1f, 1f);

    private Camera mainCamera;
    private PlayerConcentrationController concentrationController;
    private SimpleAttackController attackController;
    private FreezableObject currentTarget;
    private float freezeHoldTimer;
    private int freezeCastCount;
    private FreezableObject[] cachedFreezables = System.Array.Empty<FreezableObject>();
    private float freezableRefreshTimer;

    private const float FreezableRefreshInterval = 1f;

    public FreezableObject CurrentTarget => currentTarget;
    public int FreezeCastCount => freezeCastCount;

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

        bool canUseAbility = concentrationController != null && concentrationController.Concentrate;
        if (!canUseAbility)
        {
            SetAllFreezablesHighlighted(false);
            ClearCurrentTarget();

            if (attackController != null)
            {
                attackController.SetAttackLocked(false);
            }

            return;
        }

        RefreshFreezableCacheIfNeeded();
        SetAllFreezablesHighlighted(true);
        FindCurrentTarget();

        bool hasFreezableTarget = currentTarget != null && !currentTarget.IsFrozen && !currentTarget.IsBroken;
        if (attackController != null)
        {
            attackController.SetAttackLocked(hasFreezableTarget);
        }

        if (!hasFreezableTarget)
        {
            freezeHoldTimer = 0f;
            return;
        }

        if (IsAbilityHeld())
        {
            freezeHoldTimer += Time.deltaTime;
            if (freezeHoldTimer >= freezeHoldDuration)
            {
                currentTarget.ApplyFreeze();
                freezeCastCount++;
                freezeHoldTimer = 0f;
                ClearCurrentTarget();

                if (attackController != null)
                {
                    attackController.SetAttackLocked(false);
                }
            }
        }
        else
        {
            freezeHoldTimer = 0f;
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
            FreezableObject newTarget = hit.collider.GetComponentInParent<FreezableObject>();
            SetCurrentTarget(newTarget);
            return;
        }

        ClearCurrentTarget();
    }

    private void SetCurrentTarget(FreezableObject target)
    {
        if (currentTarget == target)
        {
            if (currentTarget != null)
            {
                currentTarget.SetHighlighted(!currentTarget.IsFrozen && !currentTarget.IsBroken);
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
            currentTarget.SetHighlighted(!currentTarget.IsFrozen && !currentTarget.IsBroken);
        }
    }

    private void ClearCurrentTarget()
    {
        currentTarget = null;
        freezeHoldTimer = 0f;
    }

    private void RefreshFreezableCacheIfNeeded()
    {
        freezableRefreshTimer -= Time.deltaTime;
        if (freezableRefreshTimer > 0f && cachedFreezables != null && cachedFreezables.Length > 0)
        {
            return;
        }

        cachedFreezables = FindObjectsOfType<FreezableObject>(true);
        freezableRefreshTimer = FreezableRefreshInterval;
    }

    private void SetAllFreezablesHighlighted(bool highlighted)
    {
        RefreshFreezableCacheIfNeeded();

        if (cachedFreezables == null)
        {
            return;
        }

        for (int i = 0; i < cachedFreezables.Length; i++)
        {
            FreezableObject freezable = cachedFreezables[i];
            if (freezable == null)
            {
                continue;
            }

            freezable.SetHighlighted(highlighted);
        }
    }

    private void OnGUI()
    {
        if (currentTarget == null || currentTarget.IsFrozen || currentTarget.IsBroken || mainCamera == null)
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
        GUI.Box(new Rect(screenX, screenY, width, height), currentTarget.GetConcentrationPromptText(), style);

        if (freezeHoldDuration > 0.001f)
        {
            float progress = Mathf.Clamp01(freezeHoldTimer / freezeHoldDuration);
            string progressText = $"Hold LMB {freezeHoldTimer:0.0}/{freezeHoldDuration:0.0}s";
            GUI.Box(new Rect(screenX, screenY + height + 6f, width, height - 8f), progressText);

            Rect barBackground = new Rect(screenX, screenY + height + 42f, width, 10f);
            GUI.Box(barBackground, GUIContent.none);
            Color previousColor = GUI.color;
            GUI.color = promptColor;
            GUI.DrawTexture(new Rect(barBackground.x + 2f, barBackground.y + 2f, (barBackground.width - 4f) * progress, barBackground.height - 4f), Texture2D.whiteTexture);
            GUI.color = previousColor;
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
