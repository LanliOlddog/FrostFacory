using UnityEngine;

[RequireComponent(typeof(Collider))]
public class GateConsoleInteractable : MonoBehaviour, IWorldInteractable
{
    [Header("Required Collectible")]
    [SerializeField] private string spareMainboardId = "temporary_mainboard";

    [Header("Repair Progress")]
    [SerializeField] private Renderer[] indicatorRenderers = new Renderer[3];

    [Header("Prompt")]
    [SerializeField] private string inspectConsolePromptText = "查看大门控制台";
    [SerializeField] private string inspectProgressPromptText = "查看维修进度";
    [SerializeField] private string insertMainboardPromptText = "插入备用主板";
    [SerializeField] private string startGatePromptText = "尝试启动大门";
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.35f, 0f);

    [Header("Mainboard Activation")]
    [SerializeField] private Renderer mainboardInstalledRenderer;
    [SerializeField] private Color mainboardInstalledRendererColor = new Color(0.25f, 0.95f, 0.55f, 1f);
    [SerializeField] private Light mainboardInstalledLight;
    [SerializeField] private Color mainboardInstalledLightColor = new Color(1f, 0.87f, 0.5f, 1f);
    [SerializeField] private GateStartupCutsceneDirector gateStartupCutsceneDirector;

    [Header("Messages")]
    [SerializeField] [TextArea(2, 5)] private string inspectConsoleMessage = "因为冰暴的缘故，大门控制台需要修复重启";
    [SerializeField] [TextArea(2, 5)] private string insertMainboardMessage = "你将备用主板插入了大门控制台";
    [SerializeField] [TextArea(2, 5)] private string startGateMessage = "你尝试启动大门";
    [SerializeField] [TextArea(2, 5)] private string damagedAgainMessage = "因为不知名的力量，控制台又损坏了，找找别的路吧";
    [SerializeField] private float messageDuration = 2.5f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private Collider cachedCollider;
    private Color[] indicatorInitialColors;
    private bool hasInsertedMainboard;
    private bool hasAttemptedGateStartup;
    private bool hasBrokenAgain;

    private void Awake()
    {
        cachedCollider = GetComponent<Collider>();
        CacheIndicatorInitialColors();
        if (gateStartupCutsceneDirector == null)
        {
            gateStartupCutsceneDirector = FindObjectOfType<GateStartupCutsceneDirector>();
        }

        CollectibleInventory inventory = CollectibleInventory.ActiveInstance;
        if (inventory != null && inventory.HasCollectible(spareMainboardId))
        {
            hasInsertedMainboard = false;
        }
    }

    public void Interact()
    {
        if (hasBrokenAgain)
        {
            ShowInteractionMessage(damagedAgainMessage);
            return;
        }

        int repairedCount = GetChangedIndicatorCount();
        bool allIndicatorsChanged = indicatorRenderers != null &&
                                    indicatorRenderers.Length > 0 &&
                                    repairedCount >= indicatorRenderers.Length;

        CollectibleInventory inventory = CollectibleInventory.ActiveInstance;
        bool hasSpareMainboard = inventory != null && inventory.HasCollectible(spareMainboardId);

        if (allIndicatorsChanged)
        {
            if (hasAttemptedGateStartup)
            {
                hasBrokenAgain = true;
                hasInsertedMainboard = false;
                RestoreIndicatorInitialColors();
                ShowInteractionMessage(damagedAgainMessage);
                return;
            }

            hasAttemptedGateStartup = true;
            ShowInteractionMessage(startGateMessage);
            if (gateStartupCutsceneDirector != null)
            {
                gateStartupCutsceneDirector.PlaySequenceAfterCurrentMessage();
            }
            else
            {
                Debug.LogWarning("GateStartupCutsceneDirector is not assigned or found in the scene.", this);
            }
            return;
        }

        if (!hasInsertedMainboard && hasSpareMainboard)
        {
            inventory.RemoveCollectible(spareMainboardId);
            if (BackpackContentsNode.ActiveInstance != null)
            {
                BackpackContentsNode.ActiveInstance.RemoveRuntimeItem(spareMainboardId);
            }

            hasInsertedMainboard = true;
            ApplyMainboardInstalledVisuals();
            ShowInteractionMessage(insertMainboardMessage);
            return;
        }

        if (!hasSpareMainboard && repairedCount <= 0)
        {
            ShowInteractionMessage(inspectConsoleMessage);
            return;
        }

        ShowInteractionMessage($"维修进度 {repairedCount}/{indicatorRenderers.Length}");
    }

    public string GetPromptText(KeyCode interactKey)
    {
        if (hasBrokenAgain)
        {
            return $"按[{interactKey}]{inspectConsolePromptText}";
        }

        int repairedCount = GetChangedIndicatorCount();
        bool allIndicatorsChanged = indicatorRenderers != null &&
                                    indicatorRenderers.Length > 0 &&
                                    repairedCount >= indicatorRenderers.Length;

        CollectibleInventory inventory = CollectibleInventory.ActiveInstance;
        bool hasSpareMainboard = inventory != null && inventory.HasCollectible(spareMainboardId);

        string actionText;
        if (allIndicatorsChanged)
        {
            actionText = hasBrokenAgain ? inspectConsolePromptText : startGatePromptText;
        }
        else if (!hasInsertedMainboard && hasSpareMainboard)
        {
            actionText = insertMainboardPromptText;
        }
        else if (!hasSpareMainboard && repairedCount > 0)
        {
            actionText = inspectProgressPromptText;
        }
        else
        {
            actionText = inspectConsolePromptText;
        }

        return $"按[{interactKey}]{actionText}";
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

    private void CacheIndicatorInitialColors()
    {
        if (indicatorRenderers == null)
        {
            indicatorInitialColors = System.Array.Empty<Color>();
            return;
        }

        indicatorInitialColors = new Color[indicatorRenderers.Length];
        for (int i = 0; i < indicatorRenderers.Length; i++)
        {
            indicatorInitialColors[i] = GetRendererColor(indicatorRenderers[i]);
        }
    }

    private int GetChangedIndicatorCount()
    {
        if (indicatorRenderers == null || indicatorInitialColors == null)
        {
            return 0;
        }

        int changedCount = 0;
        for (int i = 0; i < indicatorRenderers.Length && i < indicatorInitialColors.Length; i++)
        {
            Renderer indicatorRenderer = indicatorRenderers[i];
            if (indicatorRenderer == null)
            {
                continue;
            }

            Color currentColor = GetRendererColor(indicatorRenderer);
            if (!ApproximatelyEqualColor(currentColor, indicatorInitialColors[i]))
            {
                changedCount++;
            }
        }

        return changedCount;
    }

    private Color GetRendererColor(Renderer rendererComponent)
    {
        if (rendererComponent == null)
        {
            return Color.black;
        }

        Material material = rendererComponent.sharedMaterial;
        if (material == null)
        {
            return Color.black;
        }

        if (material.HasProperty(BaseColorId))
        {
            return material.GetColor(BaseColorId);
        }

        if (material.HasProperty(ColorId))
        {
            return material.GetColor(ColorId);
        }

        return Color.black;
    }

    private bool ApproximatelyEqualColor(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) <= 0.01f &&
               Mathf.Abs(a.g - b.g) <= 0.01f &&
               Mathf.Abs(a.b - b.b) <= 0.01f &&
               Mathf.Abs(a.a - b.a) <= 0.01f;
    }

    private void ApplyMainboardInstalledVisuals()
    {
        if (mainboardInstalledRenderer != null)
        {
            Material[] materials = mainboardInstalledRenderer.materials;
            for (int i = 0; i < materials.Length; i++)
            {
                Material material = materials[i];
                if (material == null)
                {
                    continue;
                }

                if (material.HasProperty(BaseColorId))
                {
                    material.SetColor(BaseColorId, mainboardInstalledRendererColor);
                }

                if (material.HasProperty(ColorId))
                {
                    material.SetColor(ColorId, mainboardInstalledRendererColor);
                }
            }
        }

        if (mainboardInstalledLight != null)
        {
            mainboardInstalledLight.color = mainboardInstalledLightColor;
        }
    }

    private void RestoreIndicatorInitialColors()
    {
        if (indicatorRenderers == null || indicatorInitialColors == null)
        {
            return;
        }

        for (int i = 0; i < indicatorRenderers.Length && i < indicatorInitialColors.Length; i++)
        {
            Renderer indicatorRenderer = indicatorRenderers[i];
            if (indicatorRenderer == null)
            {
                continue;
            }

            Material[] materials = indicatorRenderer.materials;
            for (int j = 0; j < materials.Length; j++)
            {
                Material material = materials[j];
                if (material == null)
                {
                    continue;
                }

                if (material.HasProperty(BaseColorId))
                {
                    material.SetColor(BaseColorId, indicatorInitialColors[i]);
                }

                if (material.HasProperty(ColorId))
                {
                    material.SetColor(ColorId, indicatorInitialColors[i]);
                }
            }
        }
    }

    private void ShowInteractionMessage(string message)
    {
        InteractionMessageController messageController = InteractionMessageController.ActiveInstance ?? FindObjectOfType<InteractionMessageController>();
        if (messageController != null)
        {
            messageController.ShowMessage(message, messageDuration);
            return;
        }

        Debug.Log(message, this);
    }
}
