using UnityEngine;

[RequireComponent(typeof(Collider))]
public class RestartFurnaceInteractable : MonoBehaviour, IWorldInteractable
{
    [Header("Repair Progress")]
    [SerializeField] private Renderer[] indicatorRenderers = new Renderer[3];

    [Header("Prompt")]
    [SerializeField] private string inspectPromptText = "查看熔炉控制台";
    [SerializeField] private string inspectProgressPromptText = "查看重启进度";
    [SerializeField] private string restartPromptText = "重启熔炉";
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.35f, 0f);

    [Header("Messages")]
    [SerializeField] [TextArea(2, 5)] private string inspectMessage = "熔炉仍处于停摆状态，需要先完成所有重启前置步骤。";
    [SerializeField] [TextArea(2, 5)] private string restartMessage = "你重新启动了熔炉。";
    [SerializeField] private float messageDuration = 2.5f;

    [Header("Result")]
    [SerializeField] private GameObject doorToOpen;
    [SerializeField] private FurnaceRestartCutsceneDirector furnaceRestartCutsceneDirector;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private Collider cachedCollider;
    private Color[] indicatorInitialColors;
    private bool hasRestarted;

    private void Awake()
    {
        cachedCollider = GetComponent<Collider>();
        CacheIndicatorInitialColors();

        if (furnaceRestartCutsceneDirector == null)
        {
            furnaceRestartCutsceneDirector = FindObjectOfType<FurnaceRestartCutsceneDirector>();
        }
    }

    public void Interact()
    {
        if (hasRestarted)
        {
            return;
        }

        int repairedCount = GetChangedIndicatorCount();
        bool allIndicatorsChanged = indicatorRenderers != null &&
                                    indicatorRenderers.Length > 0 &&
                                    repairedCount >= indicatorRenderers.Length;

        if (!allIndicatorsChanged)
        {
            if (repairedCount <= 0)
            {
                ShowInteractionMessage(inspectMessage);
            }
            else
            {
                ShowInteractionMessage($"重启进度 {repairedCount}/{indicatorRenderers.Length}");
            }

            return;
        }

        hasRestarted = true;
        ShowInteractionMessage(restartMessage);

        if (doorToOpen != null)
        {
            doorToOpen.SetActive(false);
        }

        if (furnaceRestartCutsceneDirector != null)
        {
            furnaceRestartCutsceneDirector.PlaySequenceAfterCurrentMessage();
        }
    }

    public string GetPromptText(KeyCode interactKey)
    {
        if (hasRestarted)
        {
            return string.Empty;
        }

        int repairedCount = GetChangedIndicatorCount();
        bool allIndicatorsChanged = indicatorRenderers != null &&
                                    indicatorRenderers.Length > 0 &&
                                    repairedCount >= indicatorRenderers.Length;

        string actionText;
        if (allIndicatorsChanged)
        {
            actionText = restartPromptText;
        }
        else if (repairedCount > 0)
        {
            actionText = inspectProgressPromptText;
        }
        else
        {
            actionText = inspectPromptText;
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

        return Color.black;
    }

    private bool ApproximatelyEqualColor(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) <= 0.01f &&
               Mathf.Abs(a.g - b.g) <= 0.01f &&
               Mathf.Abs(a.b - b.b) <= 0.01f &&
               Mathf.Abs(a.a - b.a) <= 0.01f;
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
