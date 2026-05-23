using UnityEngine;
using StarterAssets;

[RequireComponent(typeof(Collider))]
public class LetterInteractable : MonoBehaviour, IWorldInteractable
{
    [Header("Prompt")]
    [SerializeField] private string openPromptText = "Read Letter";
    [SerializeField] private string closePromptText = "Close Letter";
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.3f, 0f);

    [Header("Content")]
    [SerializeField] private TextAsset letterTextAsset;
    [SerializeField] [TextArea(5, 20)] private string fallbackText = "This letter is empty.";
    [SerializeField] private string title = "Letter";

    [Header("Typography")]
    [SerializeField] private Font font;
    [SerializeField] private int fontSize = 24;
    [SerializeField] private FontStyle fontStyle = FontStyle.Normal;
    [SerializeField] private Color textColor = new Color(0.1f, 0.1f, 0.1f, 1f);
    [SerializeField] private Color titleColor = new Color(0.05f, 0.05f, 0.05f, 1f);

    [Header("Panel")]
    [SerializeField] private Color dimColor = new Color(0f, 0f, 0f, 0.7f);
    [SerializeField] private Color panelColor = new Color(0.95f, 0.92f, 0.84f, 0.98f);
    [SerializeField] private float panelWidthRatio = 0.72f;
    [SerializeField] private float panelHeightRatio = 0.82f;
    [SerializeField] private int panelPadding = 28;

    private Collider cachedCollider;
    private Vector2 scrollPosition;
    private bool isOpen;
    private Texture2D panelTexture;
    private ThirdPersonController playerController;

    private void Awake()
    {
        cachedCollider = GetComponent<Collider>();
        panelTexture = MakeSolidTexture(panelColor);
        playerController = FindObjectOfType<ThirdPersonController>();
    }

    private void OnValidate()
    {
        if (panelTexture != null)
        {
            DestroyImmediate(panelTexture);
        }

        panelTexture = MakeSolidTexture(panelColor);
    }

    private void Update()
    {
        if (!isOpen)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            SetOpenState(false);
        }
    }

    private void OnDestroy()
    {
        if (panelTexture != null)
        {
            Destroy(panelTexture);
        }
    }

    public void Interact()
    {
        SetOpenState(!isOpen);
    }

    public string GetPromptText(KeyCode interactKey)
    {
        string actionText = isOpen ? closePromptText : openPromptText;
        return $"Press [{interactKey}] to {actionText}";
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

    private void OnGUI()
    {
        if (!isOpen)
        {
            return;
        }

        DrawDimmedBackground();
        DrawLetterPanel();
    }

    private void DrawDimmedBackground()
    {
        Color previousColor = GUI.color;
        GUI.color = dimColor;
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = previousColor;
    }

    private void DrawLetterPanel()
    {
        float panelWidth = Screen.width * panelWidthRatio;
        float panelHeight = Screen.height * panelHeightRatio;
        Rect panelRect = new Rect(
            (Screen.width - panelWidth) * 0.5f,
            (Screen.height - panelHeight) * 0.5f,
            panelWidth,
            panelHeight);

        GUIStyle panelStyle = new GUIStyle(GUI.skin.box);
        panelStyle.normal.background = panelTexture;
        GUI.Box(panelRect, GUIContent.none, panelStyle);

        Rect contentRect = new Rect(
            panelRect.x + panelPadding,
            panelRect.y + panelPadding,
            panelRect.width - panelPadding * 2,
            panelRect.height - panelPadding * 2);

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
        {
            font = font,
            fontSize = fontSize + 8,
            fontStyle = FontStyle.Bold,
            normal = { textColor = titleColor },
            alignment = TextAnchor.UpperCenter,
            wordWrap = true
        };

        GUIStyle bodyStyle = new GUIStyle(GUI.skin.label)
        {
            font = font,
            fontSize = fontSize,
            fontStyle = fontStyle,
            normal = { textColor = textColor },
            wordWrap = true,
            richText = true
        };

        GUIStyle closeHintStyle = new GUIStyle(GUI.skin.label)
        {
            font = font,
            fontSize = Mathf.Max(14, fontSize - 6),
            fontStyle = FontStyle.Italic,
            normal = { textColor = new Color(textColor.r, textColor.g, textColor.b, 0.8f) },
            alignment = TextAnchor.UpperRight
        };

        Rect titleRect = new Rect(contentRect.x, contentRect.y, contentRect.width, 38f);
        GUI.Label(titleRect, title, titleStyle);

        Rect hintRect = new Rect(contentRect.x, contentRect.y, contentRect.width, 24f);
        GUI.Label(hintRect, "Press [E] or [Esc] to close", closeHintStyle);

        Rect scrollRect = new Rect(contentRect.x, contentRect.y + 48f, contentRect.width, contentRect.height - 48f);
        string letterContent = letterTextAsset != null ? letterTextAsset.text : fallbackText;
        float contentHeight = bodyStyle.CalcHeight(new GUIContent(letterContent), scrollRect.width - 24f) + 12f;
        Rect viewRect = new Rect(0f, 0f, scrollRect.width - 18f, Mathf.Max(scrollRect.height, contentHeight));

        scrollPosition = GUI.BeginScrollView(scrollRect, scrollPosition, viewRect, false, true);
        GUI.Label(new Rect(0f, 0f, viewRect.width, viewRect.height), letterContent, bodyStyle);
        GUI.EndScrollView();
    }

    private Texture2D MakeSolidTexture(Color color)
    {
        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }

    private void SetOpenState(bool open)
    {
        isOpen = open;

        if (isOpen)
        {
            scrollPosition = Vector2.zero;
        }

        if (playerController == null)
        {
            playerController = FindObjectOfType<ThirdPersonController>();
        }

        if (playerController != null)
        {
            playerController.SetExternalMovementLock(isOpen);
            playerController.SetExternalCameraLock(isOpen);
        }
    }
}
