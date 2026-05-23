using StarterAssets;
using UnityEngine;

public class BackpackController : MonoBehaviour
{
    private enum BackpackViewMode
    {
        Overview,
        ActionMenu,
        Detail
    }

    [Header("Input")]
    [SerializeField] private KeyCode toggleKey = KeyCode.Tab;
    [SerializeField] private KeyCode closeKey = KeyCode.E;

    [Header("References")]
    [SerializeField] private ThirdPersonController playerController;
    [SerializeField] private BackpackContentsNode contentsNode;
    [SerializeField] private SimpleAttackController attackController;

    [Header("Fallback")]
    [SerializeField] private string emptyStateTitle = "Backpack";
    [SerializeField] [TextArea(5, 20)] private string emptyStateText = "这里还没有内容。";

    [Header("Typography")]
    [SerializeField] private Font font;
    [SerializeField] private int titleFontSize = 28;
    [SerializeField] private int bodyFontSize = 22;
    [SerializeField] private FontStyle bodyFontStyle = FontStyle.Normal;
    [SerializeField] private int detailFontSize = 24;

    [Header("Visual")]
    [SerializeField] private Color dimColor = new Color(0f, 0f, 0f, 0.78f);
    [SerializeField] private Color panelColor = new Color(0.12f, 0.14f, 0.18f, 0.96f);
    [SerializeField] private Color sidebarColor = new Color(0.18f, 0.2f, 0.26f, 0.98f);
    [SerializeField] private Color slotColor = new Color(0.22f, 0.25f, 0.32f, 1f);
    [SerializeField] private Color selectedSlotColor = new Color(0.3f, 0.42f, 0.56f, 1f);
    [SerializeField] private Color textColor = new Color(0.92f, 0.94f, 0.98f, 1f);
    [SerializeField] private Color accentColor = new Color(0.55f, 0.82f, 1f, 1f);
    [SerializeField] private Color detailPanelColor = new Color(0.95f, 0.92f, 0.84f, 0.98f);
    [SerializeField] private Color detailTitleColor = new Color(0.05f, 0.05f, 0.05f, 1f);
    [SerializeField] private Color detailTextColor = new Color(0.1f, 0.1f, 0.1f, 1f);
    [SerializeField] private float detailPanelWidthRatio = 0.72f;
    [SerializeField] private float detailPanelHeightRatio = 0.82f;
    [SerializeField] private int detailPanelPadding = 28;

    private Vector2 scrollPosition;
    private bool isOpen;
    private BackpackViewMode currentViewMode;
    private Texture2D dimTexture;
    private Texture2D panelTexture;
    private Texture2D sidebarTexture;
    private Texture2D slotTexture;
    private Texture2D selectedSlotTexture;
    private Texture2D generatedItemIcon;
    private Texture2D detailPanelTexture;
    private bool previousCursorInputForLook;
    private CursorLockMode previousCursorLockMode;
    private bool previousCursorVisible;
    private int selectedItemIndex;
    private Rect actionMenuRect;
    private bool hasViewedLetterDetail;

    public bool IsOpen => isOpen;
    public bool HasViewedLetterDetail => hasViewedLetterDetail;
    public bool IsCrowbarEquipped => attackController != null && attackController.IsCrowbarEquipped;

    private void Awake()
    {
        if (playerController == null)
        {
            playerController = FindObjectOfType<ThirdPersonController>();
        }

        if (attackController == null)
        {
            attackController = FindObjectOfType<SimpleAttackController>();
        }

        if (contentsNode == null)
        {
            contentsNode = GetComponentInChildren<BackpackContentsNode>(true);
        }

        dimTexture = CreateSolidTexture(dimColor);
        panelTexture = CreateSolidTexture(panelColor);
        sidebarTexture = CreateSolidTexture(sidebarColor);
        slotTexture = CreateSolidTexture(slotColor);
        selectedSlotTexture = CreateSolidTexture(selectedSlotColor);
        generatedItemIcon = CreateLetterIcon(accentColor, new Color(0.9f, 0.95f, 1f, 1f));
        detailPanelTexture = CreateSolidTexture(detailPanelColor);
    }

    private void Update()
    {
        if (!isOpen)
        {
            if (Input.GetKeyDown(toggleKey))
            {
                OpenBackpack();
            }

            return;
        }

        if (Input.GetKeyDown(toggleKey) || Input.GetKeyDown(closeKey))
        {
            CloseBackpack();
            return;
        }

        if (currentViewMode == BackpackViewMode.Detail && Input.GetKeyDown(KeyCode.Escape))
        {
            currentViewMode = BackpackViewMode.Overview;
        }

        if (currentViewMode == BackpackViewMode.ActionMenu && Input.GetKeyDown(KeyCode.Escape))
        {
            currentViewMode = BackpackViewMode.Overview;
        }
    }

    private void OnDestroy()
    {
        if (isOpen)
        {
            Time.timeScale = 1f;
        }

        DestroyTexture(dimTexture);
        DestroyTexture(panelTexture);
        DestroyTexture(sidebarTexture);
        DestroyTexture(slotTexture);
        DestroyTexture(selectedSlotTexture);
        DestroyTexture(generatedItemIcon);
        DestroyTexture(detailPanelTexture);
    }

    private void OnGUI()
    {
        if (!isOpen)
        {
            return;
        }

        GUI.depth = -500;
        DrawBackground();

        if (currentViewMode == BackpackViewMode.Overview)
        {
            DrawBackpackWindow();
        }
        else if (currentViewMode == BackpackViewMode.ActionMenu)
        {
            DrawBackpackWindow();
            DrawActionMenu();
        }
        else
        {
            DrawDetailView();
        }
    }

    private void OpenBackpack()
    {
        if (contentsNode != null)
        {
            contentsNode.Reload();
        }

        selectedItemIndex = Mathf.Max(0, Mathf.Min(selectedItemIndex, GetItemCount() - 1));
        isOpen = true;
        currentViewMode = BackpackViewMode.Overview;
        scrollPosition = Vector2.zero;
        Time.timeScale = 0f;
        SetPlayerLocked(true);
        SetCursorState(true);
    }

    private void CloseBackpack()
    {
        isOpen = false;
        Time.timeScale = 1f;
        SetPlayerLocked(false);
        SetCursorState(false);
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

    private void DrawBackground()
    {
        Color previousColor = GUI.color;
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), dimTexture);
        GUI.color = previousColor;
    }

    private void DrawBackpackWindow()
    {
        float windowWidth = 360f;
        float windowHeight = Screen.height * 0.78f;
        Rect windowRect = new Rect(
            (Screen.width - windowWidth) * 0.5f,
            (Screen.height - windowHeight) * 0.5f,
            windowWidth,
            windowHeight);

        GUIStyle panelStyle = new GUIStyle(GUI.skin.box);
        panelStyle.normal.background = panelTexture;
        GUI.Box(windowRect, GUIContent.none, panelStyle);

        float sidebarWidth = 320f;
        Rect sidebarRect = new Rect(windowRect.x + 18f, windowRect.y + 18f, sidebarWidth, windowRect.height - 36f);
        GUIStyle sidebarStyle = new GUIStyle(GUI.skin.box);
        sidebarStyle.normal.background = sidebarTexture;
        GUI.Box(sidebarRect, GUIContent.none, sidebarStyle);

        GUIStyle sectionTitleStyle = new GUIStyle(GUI.skin.label)
        {
            font = font,
            fontSize = 20,
            fontStyle = FontStyle.Bold,
            normal = { textColor = accentColor }
        };

        GUI.Label(new Rect(sidebarRect.x + 18f, sidebarRect.y + 16f, sidebarRect.width - 36f, 28f), "Backpack", sectionTitleStyle);
        GUI.Label(new Rect(sidebarRect.x + 18f, sidebarRect.y + 44f, sidebarRect.width - 36f, 24f), "Items", sectionTitleStyle);

        DrawItemGrid(new Rect(sidebarRect.x + 18f, sidebarRect.y + 76f, sidebarRect.width - 36f, sidebarRect.height - 94f));

        GUIStyle bodyStyle = new GUIStyle(GUI.skin.label)
        {
            font = font,
            fontSize = bodyFontSize,
            fontStyle = bodyFontStyle,
            wordWrap = true,
            richText = true,
            normal = { textColor = textColor }
        };

        GUIStyle hintStyle = new GUIStyle(GUI.skin.label)
        {
            font = font,
            fontSize = 16,
            alignment = TextAnchor.UpperRight,
            normal = { textColor = new Color(textColor.r, textColor.g, textColor.b, 0.75f) }
        };

        GUIStyle closeButtonStyle = new GUIStyle(GUI.skin.button)
        {
            font = font,
            fontSize = 16,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };

        GUIStyle footerStyle = new GUIStyle(GUI.skin.label)
        {
            font = font,
            fontSize = 14,
            alignment = TextAnchor.MiddleLeft,
            normal = { textColor = new Color(textColor.r, textColor.g, textColor.b, 0.75f) }
        };

        GUI.Label(new Rect(windowRect.x + 18f, windowRect.y + windowRect.height - 34f, windowRect.width - 120f, 24f), "Click an item slot to open its detailed page.", footerStyle);
        GUI.Label(new Rect(windowRect.x + 18f, windowRect.y + windowRect.height - 54f, windowRect.width - 120f, 20f), "Press [Tab] or [E] to close", hintStyle);

        Rect closeButtonRect = new Rect(windowRect.x + windowRect.width - 102f, windowRect.y + windowRect.height - 40f, 84f, 30f);
        if (GUI.Button(closeButtonRect, "Close", closeButtonStyle))
        {
            CloseBackpack();
        }
    }

    private void DrawItemGrid(Rect gridRect)
    {
        const int columns = 3;
        const float spacing = 12f;
        float slotSize = (gridRect.width - spacing * (columns - 1)) / columns;
        BackpackItemConfig[] items = GetItems();

        GUIStyle slotStyle = new GUIStyle(GUI.skin.button)
        {
            alignment = TextAnchor.LowerCenter,
            font = font,
            fontSize = 14,
            wordWrap = true,
            normal = { textColor = textColor },
            active = { textColor = textColor },
            hover = { textColor = textColor }
        };

        if (items.Length == 0)
        {
            GUIStyle emptyStyle = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = 18,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            emptyStyle.normal.textColor = new Color(textColor.r, textColor.g, textColor.b, 0.7f);
            GUI.Label(gridRect, "背包里还没有物品", emptyStyle);
            return;
        }

        for (int i = 0; i < items.Length; i++)
        {
            int row = i / columns;
            int column = i % columns;
            Rect slotRect = new Rect(
                gridRect.x + column * (slotSize + spacing),
                gridRect.y + row * (slotSize + spacing),
                slotSize,
                slotSize);

            bool isSelected = selectedItemIndex == i;
            bool isEquipped = IsItemEquipped(items[i]);
            Texture2D activeSlotTexture = (isSelected || isEquipped) ? selectedSlotTexture : slotTexture;

            slotStyle.normal.background = activeSlotTexture;
            slotStyle.hover.background = activeSlotTexture;
            slotStyle.active.background = activeSlotTexture;

            if (GUI.Button(slotRect, $"\n\n\n\n{items[i].displayName}", slotStyle))
            {
                selectedItemIndex = i;
                scrollPosition = Vector2.zero;
                if (IsEquipmentItem(items[i]))
                {
                    currentViewMode = BackpackViewMode.ActionMenu;
                }
                else
                {
                    OpenDetailView(items[i]);
                }

                actionMenuRect = BuildActionMenuRect(slotRect);
            }

            Texture2D iconTexture = ResolveItemIcon(items[i]);
            float iconSize = slotSize * 0.48f;
            Rect iconRect = new Rect(
                slotRect.x + (slotSize - iconSize) * 0.5f,
                slotRect.y + 14f,
                iconSize,
                iconSize);
            GUI.DrawTexture(iconRect, iconTexture, ScaleMode.ScaleToFit, true);

            if (isEquipped)
            {
                GUIStyle equippedStyle = new GUIStyle(GUI.skin.label)
                {
                    font = font,
                    fontSize = 11,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.UpperCenter,
                    normal = { textColor = accentColor }
                };
                GUI.Label(new Rect(slotRect.x + 4f, slotRect.y + 4f, slotRect.width - 8f, 16f), "已装备", equippedStyle);
            }
        }
    }

    private Texture2D CreateSolidTexture(Color color)
    {
        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }

    private Texture2D CreateLetterIcon(Color backgroundColor, Color lineColor)
    {
        const int size = 64;
        Texture2D texture = new Texture2D(size, size);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                texture.SetPixel(x, y, backgroundColor);
            }
        }

        for (int y = 10; y < size - 10; y++)
        {
            for (int x = 12; x < size - 12; x++)
            {
                texture.SetPixel(x, y, panelColor);
            }
        }

        for (int i = 0; i < 4; i++)
        {
            int lineY = 18 + i * 10;
            for (int x = 18; x < size - 18; x++)
            {
                texture.SetPixel(x, lineY, lineColor);
                texture.SetPixel(x, lineY + 1, lineColor);
            }
        }

        texture.Apply();
        return texture;
    }

    private void DestroyTexture(Texture2D texture)
    {
        if (texture != null)
        {
            Destroy(texture);
        }
    }

    private BackpackItemConfig[] GetItems()
    {
        return contentsNode != null ? contentsNode.GetItems() : System.Array.Empty<BackpackItemConfig>();
    }

    private int GetItemCount()
    {
        return GetItems().Length;
    }

    private BackpackItemConfig GetSelectedItem()
    {
        BackpackItemConfig[] items = GetItems();
        if (items.Length == 0)
        {
            return null;
        }

        selectedItemIndex = Mathf.Clamp(selectedItemIndex, 0, items.Length - 1);
        return items[selectedItemIndex];
    }

    private Texture2D ResolveItemIcon(BackpackItemConfig item)
    {
        if (contentsNode != null && contentsNode.DefaultLetterIcon != null)
        {
            return contentsNode.DefaultLetterIcon;
        }

        return generatedItemIcon;
    }

    private void DrawDetailView()
    {
        BackpackItemConfig selectedItem = GetSelectedItem();
        if (selectedItem == null)
        {
            currentViewMode = BackpackViewMode.Overview;
            return;
        }

        float panelWidth = Screen.width * detailPanelWidthRatio;
        float panelHeight = Screen.height * detailPanelHeightRatio;
        Rect panelRect = new Rect(
            (Screen.width - panelWidth) * 0.5f,
            (Screen.height - panelHeight) * 0.5f,
            panelWidth,
            panelHeight);

        GUIStyle panelStyle = new GUIStyle(GUI.skin.box);
        panelStyle.normal.background = detailPanelTexture;
        GUI.Box(panelRect, GUIContent.none, panelStyle);

        Rect contentRect = new Rect(
            panelRect.x + detailPanelPadding,
            panelRect.y + detailPanelPadding,
            panelRect.width - detailPanelPadding * 2,
            panelRect.height - detailPanelPadding * 2);

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
        {
            font = font,
            fontSize = detailFontSize + 8,
            fontStyle = FontStyle.Bold,
            normal = { textColor = detailTitleColor },
            alignment = TextAnchor.UpperCenter,
            wordWrap = true
        };

        GUIStyle bodyStyle = new GUIStyle(GUI.skin.label)
        {
            font = font,
            fontSize = detailFontSize,
            fontStyle = bodyFontStyle,
            normal = { textColor = detailTextColor },
            wordWrap = true,
            richText = true
        };
        bodyStyle.hover.textColor = detailTextColor;
        bodyStyle.active.textColor = detailTextColor;
        bodyStyle.focused.textColor = detailTextColor;
        bodyStyle.onNormal.textColor = detailTextColor;
        bodyStyle.onHover.textColor = detailTextColor;
        bodyStyle.onActive.textColor = detailTextColor;
        bodyStyle.onFocused.textColor = detailTextColor;

        GUIStyle hintStyle = new GUIStyle(GUI.skin.label)
        {
            font = font,
            fontSize = Mathf.Max(14, detailFontSize - 6),
            fontStyle = FontStyle.Italic,
            normal = { textColor = new Color(detailTextColor.r, detailTextColor.g, detailTextColor.b, 0.8f) },
            alignment = TextAnchor.UpperRight
        };

        GUIStyle buttonStyle = new GUIStyle(GUI.skin.button)
        {
            font = font,
            fontSize = 16,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };

        Rect titleRect = new Rect(contentRect.x, contentRect.y, contentRect.width, 38f);
        string detailTitle = !string.IsNullOrWhiteSpace(selectedItem.detailTitle) ? selectedItem.detailTitle : selectedItem.displayName;
        GUI.Label(titleRect, detailTitle, titleStyle);

        Rect hintRect = new Rect(contentRect.x, contentRect.y, contentRect.width - 188f, 24f);
        GUI.Label(hintRect, "Press [Tab] or [E] to close", hintStyle);

        Rect backButtonRect = new Rect(contentRect.x, contentRect.y - 2f, 84f, 30f);
        if (GUI.Button(backButtonRect, "Back", buttonStyle))
        {
            currentViewMode = BackpackViewMode.Overview;
            return;
        }

        Rect closeButtonRect = new Rect(contentRect.x + contentRect.width - 84f, contentRect.y - 2f, 84f, 30f);
        if (GUI.Button(closeButtonRect, "Close", buttonStyle))
        {
            CloseBackpack();
            return;
        }

        Rect scrollRect = new Rect(contentRect.x, contentRect.y + 48f, contentRect.width, contentRect.height - 48f);
        string content = !string.IsNullOrWhiteSpace(selectedItem.contentText) ? selectedItem.contentText : emptyStateText;
        float contentHeight = bodyStyle.CalcHeight(new GUIContent(content), scrollRect.width - 24f) + 12f;
        Rect viewRect = new Rect(0f, 0f, scrollRect.width - 18f, Mathf.Max(scrollRect.height, contentHeight));

        scrollPosition = GUI.BeginScrollView(scrollRect, scrollPosition, viewRect, false, true);
        GUI.Label(new Rect(0f, 0f, viewRect.width, viewRect.height), content, bodyStyle);
        GUI.EndScrollView();
    }

    private void DrawActionMenu()
    {
        BackpackItemConfig selectedItem = GetSelectedItem();
        if (selectedItem == null)
        {
            currentViewMode = BackpackViewMode.Overview;
            return;
        }

        GUIStyle panelStyle = new GUIStyle(GUI.skin.box);
        panelStyle.normal.background = panelTexture;
        GUI.Box(actionMenuRect, GUIContent.none, panelStyle);

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
        {
            font = font,
            fontSize = 18,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = accentColor }
        };

        GUIStyle buttonStyle = new GUIStyle(GUI.skin.button)
        {
            font = font,
            fontSize = 16,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };

        GUI.Label(new Rect(actionMenuRect.x + 12f, actionMenuRect.y + 10f, actionMenuRect.width - 24f, 24f), selectedItem.displayName, titleStyle);

        Rect equipRect = new Rect(actionMenuRect.x + 16f, actionMenuRect.y + 42f, actionMenuRect.width - 32f, 34f);
        string primaryActionLabel = IsItemEquipped(selectedItem) ? "卸下" : "装备";
        if (GUI.Button(equipRect, primaryActionLabel, buttonStyle))
        {
            HandleEquipmentPrimaryAction(selectedItem);
            currentViewMode = BackpackViewMode.Overview;
        }

        Rect detailRect = new Rect(actionMenuRect.x + 16f, actionMenuRect.y + 84f, actionMenuRect.width - 32f, 34f);
        if (GUI.Button(detailRect, "装备详细", buttonStyle))
        {
            OpenDetailView(selectedItem);
        }
    }

    private bool IsEquipmentItem(BackpackItemConfig item)
    {
        return item != null && !string.IsNullOrWhiteSpace(item.itemType) && item.itemType.ToLowerInvariant() == "equipment";
    }

    private void HandleEquipmentPrimaryAction(BackpackItemConfig item)
    {
        if (item == null)
        {
            return;
        }

        if (attackController == null)
        {
            attackController = FindObjectOfType<SimpleAttackController>();
        }

        string itemId = item.id?.ToLowerInvariant() ?? string.Empty;
        string itemName = item.displayName?.ToLowerInvariant() ?? string.Empty;

        bool isCrowbar = itemId.Contains("crowbar") || itemName.Contains("撬棍");
        if (!isCrowbar)
        {
            Debug.Log($"Equip action is not configured for item {item.displayName}.");
            return;
        }

        if (attackController == null)
        {
            Debug.LogWarning("Cannot equip crowbar because no SimpleAttackController was found in the scene.");
            return;
        }

        if (attackController.IsCrowbarEquipped)
        {
            attackController.UnequipCrowbar();
            Debug.Log($"Unequipped {item.displayName}.");
            return;
        }

        attackController.EquipCrowbar();
        Debug.Log($"Equipped {item.displayName}.");
    }

    private bool IsItemEquipped(BackpackItemConfig item)
    {
        if (item == null)
        {
            return false;
        }

        if (attackController == null)
        {
            attackController = FindObjectOfType<SimpleAttackController>();
        }

        if (attackController == null)
        {
            return false;
        }

        string itemId = item.id?.ToLowerInvariant() ?? string.Empty;
        string itemName = item.displayName?.ToLowerInvariant() ?? string.Empty;
        bool isCrowbar = itemId.Contains("crowbar") || itemName.Contains("撬棍");
        return isCrowbar && attackController.IsCrowbarEquipped;
    }

    private void OpenDetailView(BackpackItemConfig item)
    {
        scrollPosition = Vector2.zero;
        currentViewMode = BackpackViewMode.Detail;

        if (IsLetterItem(item))
        {
            hasViewedLetterDetail = true;
        }
    }

    private bool IsLetterItem(BackpackItemConfig item)
    {
        return item != null && !string.IsNullOrWhiteSpace(item.itemType) && item.itemType.ToLowerInvariant() == "letter";
    }

    private Rect BuildActionMenuRect(Rect slotRect)
    {
        float width = 200f;
        float height = 128f;
        float x = Mathf.Clamp(slotRect.xMax + 12f, 16f, Screen.width - width - 16f);
        float y = Mathf.Clamp(slotRect.y, 16f, Screen.height - height - 16f);
        return new Rect(x, y, width, height);
    }

    private void SetCursorState(bool backpackOpen)
    {
        if (playerController == null)
        {
            Cursor.visible = backpackOpen;
            Cursor.lockState = backpackOpen ? CursorLockMode.None : CursorLockMode.Locked;
            return;
        }

        StarterAssetsInputs playerInputs = playerController.GetComponent<StarterAssetsInputs>();
        if (backpackOpen)
        {
            previousCursorLockMode = Cursor.lockState;
            previousCursorVisible = Cursor.visible;

            if (playerInputs != null)
            {
                previousCursorInputForLook = playerInputs.cursorInputForLook;
                playerInputs.cursorInputForLook = false;
            }

            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            return;
        }

        if (playerInputs != null)
        {
            playerInputs.cursorInputForLook = previousCursorInputForLook;
        }

        Cursor.visible = previousCursorVisible;
        Cursor.lockState = previousCursorLockMode;
    }
}
