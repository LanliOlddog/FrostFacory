using UnityEngine;

[RequireComponent(typeof(Collider))]
public class PowerBoxInteractable : MonoBehaviour, IWorldInteractable
{
    [Header("Required Collectible")]
    [SerializeField] private string emergencyPowerId = "emergency_power";

    [Header("Prompt")]
    [SerializeField] private string promptText = "安装应急电源";
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.35f, 0f);

    [Header("Activation")]
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private Renderer[] targetRenderers;
    [SerializeField] private Color installedRendererColor = new Color(0.25f, 0.95f, 0.55f, 1f);
    [SerializeField] private Light targetLight;
    [SerializeField] private Light[] targetLights;
    [SerializeField] private Color installedLightColor = new Color(1f, 0.87f, 0.5f, 1f);
    [SerializeField] private bool activateOnlyOnce = true;

    [Header("Story Output")]
    [SerializeField] [TextArea(2, 5)] private string missingPowerMessage = "配电箱缺少应急电源，暂时无法恢复供电。";
    [SerializeField] [TextArea(2, 5)] private string activateMessage = "玩家安装了应急电源，配电箱恢复运作。";
    [SerializeField] private float messageDuration = 2.5f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private Collider cachedCollider;
    private bool hasActivated;
    private Color initialRendererColor;
    private Color initialLightColor;
    private Color[] initialRendererColors;
    private Color[] initialLightColors;

    public bool IsActivated => hasActivated;

    private void Awake()
    {
        cachedCollider = GetComponent<Collider>();
        initialRendererColor = GetRendererColor(targetRenderer);
        initialLightColor = targetLight != null ? targetLight.color : Color.white;
        CacheInitialVisualState();
    }

    public void Interact()
    {
        if (hasActivated && activateOnlyOnce)
        {
            ShowInteractionMessage(activateMessage);
            return;
        }

        CollectibleInventory inventory = CollectibleInventory.ActiveInstance;
        bool hasEmergencyPower = inventory != null && inventory.HasCollectible(emergencyPowerId);

        if (!hasEmergencyPower)
        {
            ShowInteractionMessage(missingPowerMessage);
            return;
        }

        inventory.RemoveCollectible(emergencyPowerId);
        if (BackpackContentsNode.ActiveInstance != null)
        {
            BackpackContentsNode.ActiveInstance.RemoveRuntimeItem(emergencyPowerId);
        }

        ApplyActivatedVisuals();
        hasActivated = true;
        ShowInteractionMessage(activateMessage);
    }

    public void DebugSetActivated(bool activated)
    {
        hasActivated = activated;
        ApplyVisualState(hasActivated);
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

    private void ApplyActivatedVisuals()
    {
        ApplyVisualState(true);
    }

    private void ApplyVisualState(bool activated)
    {
        if (targetRenderer != null)
        {
            Material[] materials = targetRenderer.materials;
            for (int i = 0; i < materials.Length; i++)
            {
                Material material = materials[i];
                if (material == null)
                {
                    continue;
                }

                if (material.HasProperty(BaseColorId))
                {
                    material.SetColor(BaseColorId, activated ? installedRendererColor : initialRendererColor);
                }

                if (material.HasProperty(ColorId))
                {
                    material.SetColor(ColorId, activated ? installedRendererColor : initialRendererColor);
                }
            }
        }

        if (targetLight != null)
        {
            targetLight.color = activated ? installedLightColor : initialLightColor;
        }

        if (targetRenderers != null)
        {
            for (int i = 0; i < targetRenderers.Length; i++)
            {
                Renderer rendererComponent = targetRenderers[i];
                if (rendererComponent == null)
                {
                    continue;
                }

                Color fallbackColor = i < initialRendererColors.Length ? initialRendererColors[i] : Color.white;
                Material[] materials = rendererComponent.materials;
                for (int j = 0; j < materials.Length; j++)
                {
                    Material material = materials[j];
                    if (material == null)
                    {
                        continue;
                    }

                    if (material.HasProperty(BaseColorId))
                    {
                        material.SetColor(BaseColorId, activated ? installedRendererColor : fallbackColor);
                    }

                    if (material.HasProperty(ColorId))
                    {
                        material.SetColor(ColorId, activated ? installedRendererColor : fallbackColor);
                    }
                }
            }
        }

        if (targetLights != null)
        {
            for (int i = 0; i < targetLights.Length; i++)
            {
                Light lightComponent = targetLights[i];
                if (lightComponent == null)
                {
                    continue;
                }

                Color fallbackColor = i < initialLightColors.Length ? initialLightColors[i] : Color.white;
                lightComponent.color = activated ? installedLightColor : fallbackColor;
            }
        }
    }

    private void CacheInitialVisualState()
    {
        if (targetRenderers != null)
        {
            initialRendererColors = new Color[targetRenderers.Length];
            for (int i = 0; i < targetRenderers.Length; i++)
            {
                initialRendererColors[i] = GetRendererColor(targetRenderers[i]);
            }
        }
        else
        {
            initialRendererColors = System.Array.Empty<Color>();
        }

        if (targetLights != null)
        {
            initialLightColors = new Color[targetLights.Length];
            for (int i = 0; i < targetLights.Length; i++)
            {
                initialLightColors[i] = targetLights[i] != null ? targetLights[i].color : Color.white;
            }
        }
        else
        {
            initialLightColors = System.Array.Empty<Color>();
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
