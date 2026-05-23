using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ScaffoldBridgeConsoleInteractable : MonoBehaviour, IWorldInteractable
{
    [Header("Required Collectible")]
    [SerializeField] private string oldControlLeverId = "old_control_lever";
    [SerializeField] private string oldControlLeverDisplayName = "老旧控制杆";
    [SerializeField] private string oldControlLeverItemType = "QuestItem";
    [SerializeField] private string oldControlLeverDetailTitle = "老旧控制杆";
    [SerializeField] [TextArea(3, 10)] private string oldControlLeverDetailText = "一根还能勉强使用的老旧控制杆，插在某些老式控制台上还能发挥作用。";

    [Header("Prompt")]
    [SerializeField] private string inspectPromptText = "查看脚手架桥控制台";
    [SerializeField] private string installPromptText = "安装控制杆";
    [SerializeField] private string startBridgePromptText = "启动脚手架桥";
    [SerializeField] private string retrievePromptText = "取回老旧控制杆";
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.35f, 0f);

    [Header("Activation")]
    [SerializeField] private GameObject scaffoldBridgeObject;
    [SerializeField] private float retrieveDelay = 1f;

    [Header("Visual Feedback")]
    [SerializeField] private Renderer[] targetRenderers;
    [SerializeField] private Color activatedRendererColor = new Color(0.25f, 0.95f, 0.55f, 1f);
    [SerializeField] private Color retrievedRendererColor = new Color(0.8f, 0.65f, 0.25f, 1f);
    [SerializeField] private Light[] targetLights;
    [SerializeField] private Color activatedLightColor = new Color(1f, 0.87f, 0.5f, 1f);
    [SerializeField] private Color retrievedLightColor = new Color(0.75f, 0.7f, 0.55f, 1f);

    [Header("Story Output")]
    [SerializeField] [TextArea(2, 5)] private string missingLeverMessage = "控制台缺少老旧控制杆，无法启动脚手架桥。";
    [SerializeField] [TextArea(2, 5)] private string installMessage = "你把老旧控制杆装到了脚手架桥控制台上。";
    [SerializeField] [TextArea(2, 5)] private string activateMessage = "玩家启动了脚手架桥。";
    [SerializeField] [TextArea(2, 5)] private string retrieveMessage = "玩家取回了老旧控制杆。";
    [SerializeField] private float messageDuration = 2.5f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private Collider cachedCollider;
    private bool hasInstalledLever;
    private bool hasBridgeStarted;
    private bool canRetrieveLever;
    private float retrieveUnlockTime;

    private void Awake()
    {
        cachedCollider = GetComponent<Collider>();
    }

    public void Interact()
    {
        if (hasInstalledLever && hasBridgeStarted)
        {
            if (!canRetrieveLever && Time.time >= retrieveUnlockTime)
            {
                canRetrieveLever = true;
            }

            if (!canRetrieveLever)
            {
                ShowInteractionMessage(activateMessage);
                return;
            }

            RetrieveLever();
            return;
        }

        CollectibleInventory inventory = CollectibleInventory.ActiveInstance;
        bool hasOldControlLever = inventory != null && inventory.HasCollectible(oldControlLeverId);

        if (!hasInstalledLever)
        {
            if (!hasOldControlLever)
            {
                ShowInteractionMessage(missingLeverMessage);
                return;
            }

            inventory.RemoveCollectible(oldControlLeverId);
            if (BackpackContentsNode.ActiveInstance != null)
            {
                BackpackContentsNode.ActiveInstance.RemoveRuntimeItem(oldControlLeverId);
            }

            hasInstalledLever = true;
            hasBridgeStarted = false;
            canRetrieveLever = false;
            ApplyVisualState(true);
            ShowInteractionMessage(installMessage);
            return;
        }

        if (!hasBridgeStarted)
        {
            if (scaffoldBridgeObject != null)
            {
                scaffoldBridgeObject.SetActive(true);
            }

            hasBridgeStarted = true;
            retrieveUnlockTime = Time.time + retrieveDelay;
            ApplyVisualState(true);
            ShowInteractionMessage(activateMessage);
            return;
        }

        ShowInteractionMessage(activateMessage);
    }

    public string GetPromptText(KeyCode interactKey)
    {
        if (hasInstalledLever && hasBridgeStarted && !canRetrieveLever && Time.time >= retrieveUnlockTime)
        {
            canRetrieveLever = true;
        }

        string actionText;
        if (hasInstalledLever && hasBridgeStarted && canRetrieveLever)
        {
            actionText = retrievePromptText;
        }
        else if (hasInstalledLever)
        {
            actionText = startBridgePromptText;
        }
        else
        {
            CollectibleInventory inventory = CollectibleInventory.ActiveInstance;
            bool hasOldControlLever = inventory != null && inventory.HasCollectible(oldControlLeverId);
            actionText = hasOldControlLever ? installPromptText : inspectPromptText;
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

    private void RetrieveLever()
    {
        CollectibleInventory inventory = CollectibleInventory.ActiveInstance;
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
        hasBridgeStarted = false;
        canRetrieveLever = false;
        ApplyVisualState(false);
        ShowInteractionMessage(retrieveMessage);
    }

    private void ApplyVisualState(bool activated)
    {
        Color rendererColor = activated ? activatedRendererColor : retrievedRendererColor;
        Color lightColor = activated ? activatedLightColor : retrievedLightColor;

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

                if (material.HasProperty(BaseColorId))
                {
                    material.SetColor(BaseColorId, rendererColor);
                }

                if (material.HasProperty(ColorId))
                {
                    material.SetColor(ColorId, rendererColor);
                }
            }
        }

        for (int i = 0; i < targetLights.Length; i++)
        {
            if (targetLights[i] != null)
            {
                targetLights[i].color = lightColor;
            }
        }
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
