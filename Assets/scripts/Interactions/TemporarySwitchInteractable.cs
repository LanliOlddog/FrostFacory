using UnityEngine;

[RequireComponent(typeof(Collider))]
public class TemporarySwitchInteractable : MonoBehaviour, IWorldInteractable
{
    [Header("Required Collectible")]
    [SerializeField] private string oldControlLeverId = "old_control_lever";
    [SerializeField] private string oldControlLeverDisplayName = "老旧控制杆";
    [SerializeField] private string oldControlLeverItemType = "QuestItem";
    [SerializeField] private string oldControlLeverDetailTitle = "老旧控制杆";
    [SerializeField] [TextArea(3, 10)] private string oldControlLeverDetailText = "一根还能勉强使用的老旧控制杆，插在某些老式控制台上还能发挥作用。";

    [Header("Prompt")]
    [SerializeField] private string inspectPromptText = "查看临时电闸";
    [SerializeField] private string installPromptText = "安装控制杆";
    [SerializeField] private string removePromptText = "取下控制杆";
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.35f, 0f);

    [Header("Visual Feedback")]
    [SerializeField] private Renderer[] targetRenderers;
    [SerializeField] private Color installedRendererColor = new Color(0.25f, 0.95f, 0.55f, 1f);
    [SerializeField] private Color removedRendererColor = new Color(0.45f, 0.42f, 0.35f, 1f);
    [SerializeField] private Light[] targetLights;
    [SerializeField] private Color installedLightColor = new Color(1f, 0.87f, 0.5f, 1f);
    [SerializeField] private Color removedLightColor = new Color(0.45f, 0.45f, 0.5f, 1f);

    [Header("Messages")]
    [SerializeField] [TextArea(2, 5)] private string inspectMessage = "电闸缺少控制杆，看起来暂时无法操作。";
    [SerializeField] [TextArea(2, 5)] private string installMessage = "你把老旧控制杆装到了临时电闸上。";
    [SerializeField] [TextArea(2, 5)] private string removeMessage = "你从临时电闸上取下了老旧控制杆。";
    [SerializeField] private float messageDuration = 2f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private Collider cachedCollider;
    private bool hasInstalledLever;
    private Color[] initialRendererColors;
    private Color[] initialLightColors;

    public bool HasInstalledLever => hasInstalledLever;

    private void Awake()
    {
        cachedCollider = GetComponent<Collider>();
        CacheInitialVisualState();
        ApplyVisualState(false);
    }

    public void Interact()
    {
        CollectibleInventory inventory = CollectibleInventory.ActiveInstance;
        bool hasLooseLever = inventory != null && inventory.HasCollectible(oldControlLeverId);

        if (hasInstalledLever)
        {
            RetrieveLever(inventory);
            return;
        }

        if (!hasLooseLever)
        {
            ShowInteractionMessage(inspectMessage);
            return;
        }

        InstallLever(inventory);
    }

    public string GetPromptText(KeyCode interactKey)
    {
        string actionText;
        if (hasInstalledLever)
        {
            actionText = removePromptText;
        }
        else
        {
            CollectibleInventory inventory = CollectibleInventory.ActiveInstance;
            bool hasLooseLever = inventory != null && inventory.HasCollectible(oldControlLeverId);
            actionText = hasLooseLever ? installPromptText : inspectPromptText;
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

    private void InstallLever(CollectibleInventory inventory)
    {
        if (inventory != null)
        {
            inventory.RemoveCollectible(oldControlLeverId);
        }

        if (BackpackContentsNode.ActiveInstance != null)
        {
            BackpackContentsNode.ActiveInstance.RemoveRuntimeItem(oldControlLeverId);
        }

        hasInstalledLever = true;
        ApplyVisualState(true);
        ShowInteractionMessage(installMessage);
    }

    private void RetrieveLever(CollectibleInventory inventory)
    {
        if (inventory != null)
        {
            inventory.AddCollectible(oldControlLeverId);
        }

        if (BackpackContentsNode.ActiveInstance != null)
        {
            BackpackContentsNode.ActiveInstance.AddRuntimeItem(new BackpackItemConfig
            {
                id = oldControlLeverId,
                displayName = oldControlLeverDisplayName,
                itemType = oldControlLeverItemType,
                detailTitle = string.IsNullOrWhiteSpace(oldControlLeverDetailTitle) ? oldControlLeverDisplayName : oldControlLeverDetailTitle,
                contentText = oldControlLeverDetailText
            });
        }

        hasInstalledLever = false;
        ApplyVisualState(false);
        ShowInteractionMessage(removeMessage);
    }

    public void DebugSetLeverInstalled(bool installed)
    {
        hasInstalledLever = installed;
        ApplyVisualState(installed);
    }

    private void CacheInitialVisualState()
    {
        initialRendererColors = new Color[targetRenderers.Length];
        for (int i = 0; i < targetRenderers.Length; i++)
        {
            initialRendererColors[i] = GetRendererColor(targetRenderers[i]);
        }

        initialLightColors = new Color[targetLights.Length];
        for (int i = 0; i < targetLights.Length; i++)
        {
            initialLightColors[i] = targetLights[i] != null ? targetLights[i].color : Color.white;
        }
    }

    private void ApplyVisualState(bool installed)
    {
        Color rendererColor = installed ? installedRendererColor : removedRendererColor;
        Color lightColor = installed ? installedLightColor : removedLightColor;

        for (int i = 0; i < targetRenderers.Length; i++)
        {
            Renderer targetRenderer = targetRenderers[i];
            if (targetRenderer == null)
            {
                continue;
            }

            Material[] materials = targetRenderer.materials;
            for (int j = 0; j < materials.Length; j++)
            {
                Material material = materials[j];
                if (material == null)
                {
                    continue;
                }

                Color fallbackColor = (initialRendererColors != null && i < initialRendererColors.Length)
                    ? initialRendererColors[i]
                    : removedRendererColor;
                Color targetColor = installed ? rendererColor : fallbackColor;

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

        for (int i = 0; i < targetLights.Length; i++)
        {
            if (targetLights[i] != null)
            {
                Color fallbackColor = (initialLightColors != null && i < initialLightColors.Length)
                    ? initialLightColors[i]
                    : removedLightColor;
                targetLights[i].color = installed ? lightColor : fallbackColor;
            }
        }
    }

    private Color GetRendererColor(Renderer rendererComponent)
    {
        if (rendererComponent == null)
        {
            return Color.white;
        }

        Material material = rendererComponent.sharedMaterial;
        if (material == null)
        {
            return Color.white;
        }

        if (material.HasProperty(BaseColorId))
        {
            return material.GetColor(BaseColorId);
        }

        if (material.HasProperty(ColorId))
        {
            return material.GetColor(ColorId);
        }

        return Color.white;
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
