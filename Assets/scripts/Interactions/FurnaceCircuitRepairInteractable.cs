using StarterAssets;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class FurnaceCircuitRepairInteractable : MonoBehaviour, IWorldInteractable
{
    [Header("Prompt")]
    [SerializeField] private string promptText = "修复熔炉电路";
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.35f, 0f);

    [Header("Success Feedback")]
    [SerializeField] private Renderer targetIndicatorRenderer;
    [SerializeField] private Renderer[] targetIndicatorRenderers;
    [SerializeField] private Color repairedIndicatorColor = new Color(0.25f, 0.95f, 0.55f, 1f);
    [SerializeField] private Light targetIndicatorLight;
    [SerializeField] private Light[] targetIndicatorLights;
    [SerializeField] private Color repairedLightColor = new Color(1f, 0.9f, 0.45f, 1f);

    [Header("Prompt")]
    [SerializeField] private string successMessage = "熔炉电路已修复";
    [SerializeField] private float successMessageDuration = 2f;

    [Header("Placeholder UI")]
    [SerializeField] private string puzzleTitle = "修复熔炉电路";
    [SerializeField] [TextArea(3, 8)] private string puzzleDescription = "这里将放置熔炉电路修复谜题。当前先保留为占位界面，后续可以替换成接线、拼板、旋钮或回路校准玩法。";
    [SerializeField] private bool showDebugCompleteButton = true;
    [SerializeField] private bool allowCloseWithEscape = true;

    [Header("Visual")]
    [SerializeField] private Color dimColor = new Color(0f, 0f, 0f, 0.78f);
    [SerializeField] private Color panelColor = new Color(0.12f, 0.14f, 0.18f, 0.96f);
    [SerializeField] private Color titleColor = new Color(0.95f, 0.97f, 1f, 1f);
    [SerializeField] private Color bodyColor = new Color(0.86f, 0.9f, 0.96f, 1f);

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private Collider cachedCollider;
    private ThirdPersonController playerController;
    private InteractionMessageController messageController;
    private StarterAssetsInputs playerInputs;
    private CursorLockMode previousCursorLockMode;
    private bool previousCursorVisible;
    private bool previousCursorInputForLook;
    private bool isPuzzleOpen;
    private bool isRepaired;
    private Color initialIndicatorColor;
    private Color[] initialIndicatorColors;
    private Color initialLightColor;
    private Color[] initialLightColors;

    public bool IsRepaired => isRepaired;

    private void Awake()
    {
        cachedCollider = GetComponent<Collider>();
        playerController = FindObjectOfType<ThirdPersonController>();
        if (playerController != null)
        {
            playerInputs = playerController.GetComponent<StarterAssetsInputs>();
        }

        messageController = InteractionMessageController.ActiveInstance ?? FindObjectOfType<InteractionMessageController>();
        CacheInitialVisualState();
    }

    private void Update()
    {
        if (!isPuzzleOpen)
        {
            return;
        }

        if (allowCloseWithEscape && Input.GetKeyDown(KeyCode.Escape))
        {
            ClosePuzzle();
        }
    }

    private void OnGUI()
    {
        if (!isPuzzleOpen)
        {
            return;
        }

        DrawPuzzleUI();
    }

    public void Interact()
    {
        if (isRepaired || isPuzzleOpen)
        {
            return;
        }

        OpenPuzzle();
    }

    public string GetPromptText(KeyCode interactKey)
    {
        if (isRepaired)
        {
            return string.Empty;
        }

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

    public void CompleteRepair()
    {
        if (isRepaired)
        {
            return;
        }

        isRepaired = true;
        ApplyRepairVisuals();
        ClosePuzzle();
        ShowMessage(successMessage, false);
    }

    public void ResetRepairState()
    {
        isRepaired = false;
        if (isPuzzleOpen)
        {
            ClosePuzzle();
        }
    }

    private void OpenPuzzle()
    {
        isPuzzleOpen = true;
        SetPlayerLocked(true);
        SetCursorState(true);
    }

    private void ClosePuzzle()
    {
        isPuzzleOpen = false;
        SetPlayerLocked(false);
        SetCursorState(false);
    }

    private void DrawPuzzleUI()
    {
        Color previousColor = GUI.color;
        GUI.color = dimColor;
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);

        Rect panelRect = new Rect(Screen.width * 0.2f, Screen.height * 0.18f, Screen.width * 0.6f, Screen.height * 0.64f);
        GUI.color = panelColor;
        GUI.Box(panelRect, GUIContent.none);
        GUI.color = previousColor;

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 30,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperCenter,
            wordWrap = true
        };
        titleStyle.normal.textColor = titleColor;

        GUIStyle bodyStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 20,
            alignment = TextAnchor.UpperLeft,
            wordWrap = true
        };
        bodyStyle.normal.textColor = bodyColor;

        GUI.Label(new Rect(panelRect.x + 24f, panelRect.y + 24f, panelRect.width - 48f, 42f), puzzleTitle, titleStyle);
        GUI.Label(new Rect(panelRect.x + 42f, panelRect.y + 92f, panelRect.width - 84f, panelRect.height - 180f), puzzleDescription, bodyStyle);

        GUIStyle hintStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16,
            alignment = TextAnchor.LowerCenter,
            wordWrap = true
        };
        hintStyle.normal.textColor = new Color(0.88f, 0.91f, 0.96f, 0.9f);
        GUI.Label(new Rect(panelRect.x + 20f, panelRect.y + panelRect.height - 48f, panelRect.width - 40f, 24f), "按 Esc 退出", hintStyle);

        if (showDebugCompleteButton)
        {
            Rect completeButtonRect = new Rect(panelRect.x + panelRect.width - 196f, panelRect.y + panelRect.height - 84f, 154f, 38f);
            if (GUI.Button(completeButtonRect, "完成修复(调试)"))
            {
                CompleteRepair();
            }
        }

        Rect closeButtonRect = new Rect(panelRect.x + 32f, panelRect.y + panelRect.height - 84f, 120f, 38f);
        if (GUI.Button(closeButtonRect, "关闭"))
        {
            ClosePuzzle();
        }
    }

    private void ShowMessage(string message, bool lockPlayer)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        if (messageController == null)
        {
            messageController = InteractionMessageController.ActiveInstance ?? FindObjectOfType<InteractionMessageController>();
        }

        if (messageController != null)
        {
            messageController.ShowMessage(message, successMessageDuration, lockPlayer);
            return;
        }

        Debug.Log(message, this);
    }

    private void CacheInitialVisualState()
    {
        initialIndicatorColor = GetRendererColor(targetIndicatorRenderer);
        initialLightColor = targetIndicatorLight != null ? targetIndicatorLight.color : Color.white;

        if (targetIndicatorRenderers != null)
        {
            initialIndicatorColors = new Color[targetIndicatorRenderers.Length];
            for (int i = 0; i < targetIndicatorRenderers.Length; i++)
            {
                initialIndicatorColors[i] = GetRendererColor(targetIndicatorRenderers[i]);
            }
        }
        else
        {
            initialIndicatorColors = System.Array.Empty<Color>();
        }

        if (targetIndicatorLights != null)
        {
            initialLightColors = new Color[targetIndicatorLights.Length];
            for (int i = 0; i < targetIndicatorLights.Length; i++)
            {
                initialLightColors[i] = targetIndicatorLights[i] != null ? targetIndicatorLights[i].color : Color.white;
            }
        }
        else
        {
            initialLightColors = System.Array.Empty<Color>();
        }
    }

    private void ApplyRepairVisuals()
    {
        ApplyRendererColor(targetIndicatorRenderer, repairedIndicatorColor);

        if (targetIndicatorRenderers != null)
        {
            for (int i = 0; i < targetIndicatorRenderers.Length; i++)
            {
                ApplyRendererColor(targetIndicatorRenderers[i], repairedIndicatorColor);
            }
        }

        if (targetIndicatorLight != null)
        {
            targetIndicatorLight.color = repairedLightColor;
        }

        if (targetIndicatorLights != null)
        {
            for (int i = 0; i < targetIndicatorLights.Length; i++)
            {
                Light lightComponent = targetIndicatorLights[i];
                if (lightComponent == null)
                {
                    continue;
                }

                lightComponent.color = repairedLightColor;
            }
        }
    }

    private void ApplyRendererColor(Renderer rendererComponent, Color targetColor)
    {
        if (rendererComponent == null)
        {
            return;
        }

        Material[] materials = rendererComponent.materials;
        for (int i = 0; i < materials.Length; i++)
        {
            Material material = materials[i];
            if (material == null)
            {
                continue;
            }

            if (material.HasProperty(BaseColorId))
            {
                material.SetColor(BaseColorId, targetColor);
            }

            if (material.HasProperty(ColorId))
            {
                material.SetColor(ColorId, targetColor);
            }
        }
    }

    private Color GetRendererColor(Renderer rendererComponent)
    {
        if (rendererComponent == null)
        {
            return Color.white;
        }

        Material[] materials = rendererComponent.materials;
        for (int i = 0; i < materials.Length; i++)
        {
            Material material = materials[i];
            if (material == null)
            {
                continue;
            }

            if (material.HasProperty(BaseColorId))
            {
                return material.GetColor(BaseColorId);
            }

            if (material.HasProperty(ColorId))
            {
                return material.GetColor(ColorId);
            }
        }

        return Color.white;
    }

    private void SetPlayerLocked(bool locked)
    {
        if (playerController == null)
        {
            return;
        }

        playerController.SetExternalMovementLock(locked);
        playerController.SetExternalCameraLock(locked);
    }

    private void SetCursorState(bool puzzleOpen)
    {
        if (playerInputs != null)
        {
            if (puzzleOpen)
            {
                previousCursorInputForLook = playerInputs.cursorInputForLook;
                playerInputs.cursorInputForLook = false;
            }
            else
            {
                playerInputs.cursorInputForLook = previousCursorInputForLook;
            }
        }

        if (puzzleOpen)
        {
            previousCursorLockMode = Cursor.lockState;
            previousCursorVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }

        Cursor.lockState = previousCursorLockMode;
        Cursor.visible = previousCursorVisible;
    }
}
