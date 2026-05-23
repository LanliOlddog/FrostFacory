using System.Collections.Generic;
using StarterAssets;
using UnityEngine;

[System.Serializable]
public struct PasswordSafePuzzleNode
{
    public Vector2 normalizedPosition;
}

[System.Serializable]
public struct PasswordSafePuzzleEdge
{
    public int from;
    public int to;
}

[RequireComponent(typeof(Collider))]
public class PasswordSafeInteractable : MonoBehaviour, IWorldInteractable
{
    [Header("Prompt")]
    [SerializeField] private string promptText = "尝试打开密码箱";
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.35f, 0f);

    [Header("Reward")]
    [SerializeField] private string rewardItemId = "temporary_mainboard";
    [SerializeField] private string rewardDisplayName = "备用主板";
    [SerializeField] private string rewardItemType = "QuestItem";
    [SerializeField] private string rewardDetailTitle = "备用主板";
    [SerializeField] [TextArea(3, 10)] private string rewardDetailText = "一块还能临时替换使用的备用主板，虽然规格不完全匹配，但足够应急。";
    [SerializeField] private string successMessage = "密码箱打开，获得备用主板";
    [SerializeField] private float successMessageDuration = 2f;

    [Header("Puzzle")]
    [SerializeField] private PasswordSafePuzzleNode[] puzzleNodes =
    {
        new PasswordSafePuzzleNode { normalizedPosition = new Vector2(0.25f, 0.25f) },
        new PasswordSafePuzzleNode { normalizedPosition = new Vector2(0.75f, 0.25f) },
        new PasswordSafePuzzleNode { normalizedPosition = new Vector2(0.75f, 0.75f) },
        new PasswordSafePuzzleNode { normalizedPosition = new Vector2(0.25f, 0.75f) }
    };
    [SerializeField] private PasswordSafePuzzleEdge[] puzzleEdges =
    {
        new PasswordSafePuzzleEdge { from = 0, to = 1 },
        new PasswordSafePuzzleEdge { from = 1, to = 2 },
        new PasswordSafePuzzleEdge { from = 2, to = 3 },
        new PasswordSafePuzzleEdge { from = 3, to = 0 }
    };
    [SerializeField] private float nodeRadius = 26f;

    [Header("UI")]
    [SerializeField] private Color dimColor = new Color(0f, 0f, 0f, 0.78f);
    [SerializeField] private Color panelColor = new Color(0.12f, 0.14f, 0.18f, 0.96f);
    [SerializeField] private Color edgeColor = new Color(0.55f, 0.65f, 0.76f, 1f);
    [SerializeField] private Color solvedEdgeColor = new Color(0.45f, 0.95f, 0.65f, 1f);
    [SerializeField] private Color successFlashColor = new Color(1f, 0.88f, 0.32f, 1f);
    [SerializeField] private Color failFlashColor = new Color(1f, 0.35f, 0.35f, 1f);
    [SerializeField] private Color nodeColor = new Color(0.88f, 0.9f, 0.95f, 1f);
    [SerializeField] private Color activeNodeColor = new Color(1f, 0.82f, 0.45f, 1f);
    [SerializeField] private float failFlashDuration = 0.6f;
    [SerializeField] private float successFlashDelay = 0.5f;
    [SerializeField] private float rewardDelayAfterSuccessFlash = 0.5f;

    private Collider cachedCollider;
    private ThirdPersonController playerController;
    private StarterAssetsInputs playerInputs;
    private InteractionMessageController messageController;
    private bool previousCursorInputForLook;
    private CursorLockMode previousCursorLockMode;
    private bool previousCursorVisible;

    private bool isPuzzleOpen;
    private bool isSolved;
    private int currentNodeIndex = -1;
    private bool isDraggingPath;
    private bool isFeedbackPlaying;
    private bool showSuccessFlash;
    private bool showFailFlash;
    private Coroutine puzzleFeedbackCoroutine;
    private readonly HashSet<string> traversedEdges = new HashSet<string>();

    private void Awake()
    {
        cachedCollider = GetComponent<Collider>();
        playerController = FindObjectOfType<ThirdPersonController>();
        if (playerController != null)
        {
            playerInputs = playerController.GetComponent<StarterAssetsInputs>();
        }
        messageController = InteractionMessageController.ActiveInstance ?? FindObjectOfType<InteractionMessageController>();

        if (HasRewardAlreadyCollected())
        {
            MarkSolvedAndDisableInteraction();
        }
    }

    private void Update()
    {
        if (!isPuzzleOpen)
        {
            return;
        }

        if (isFeedbackPlaying)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ClosePuzzle();
            return;
        }

        HandlePuzzleInput();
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
        if (!isSolved && !isPuzzleOpen)
        {
            OpenPuzzle();
        }
    }

    public string GetPromptText(KeyCode interactKey)
    {
        if (isSolved || HasRewardAlreadyCollected())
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

    private void OpenPuzzle()
    {
        ResetPuzzleState();
        isPuzzleOpen = true;
        SetPlayerLocked(true);
        SetCursorState(true);
    }

    private void ClosePuzzle()
    {
        isPuzzleOpen = false;
        SetPlayerLocked(false);
        SetCursorState(false);
        ResetPuzzleState();
    }

    private void SolvePuzzle()
    {
        AddRewardToInventory();
        MarkSolvedAndDisableInteraction();
        ClosePuzzle();
        ShowMessage(successMessage, false);
    }

    private void ResetPuzzleState()
    {
        traversedEdges.Clear();
        currentNodeIndex = -1;
        isDraggingPath = false;
    }

    private void HandlePuzzleInput()
    {
        Vector2 mousePosition = EventMousePosition();

        if (Input.GetMouseButtonDown(0))
        {
            int clickedNode = FindNodeAtScreenPosition(mousePosition);
            if (clickedNode >= 0)
            {
                if (!isDraggingPath)
                {
                    ResetPuzzleState();
                }

                currentNodeIndex = clickedNode;
                isDraggingPath = true;
            }
        }

        if (Input.GetMouseButtonUp(0))
        {
            bool completedAllEdges = traversedEdges.Count >= puzzleEdges.Length;
            isDraggingPath = false;

            if (!completedAllEdges && traversedEdges.Count > 0)
            {
                PlayFailFeedback();
            }
        }

        if (!isDraggingPath || currentNodeIndex < 0)
        {
            return;
        }

        for (int i = 0; i < puzzleNodes.Length; i++)
        {
            if (i == currentNodeIndex)
            {
                continue;
            }

            if (!IsMouseOverNode(mousePosition, i))
            {
                continue;
            }

            if (!TryTraverseEdge(currentNodeIndex, i))
            {
                continue;
            }

            currentNodeIndex = i;
            if (traversedEdges.Count >= puzzleEdges.Length)
            {
                PlaySuccessFeedback();
            }

            break;
        }
    }

    private bool TryTraverseEdge(int fromNode, int toNode)
    {
        if (!HasEdge(fromNode, toNode))
        {
            return false;
        }

        string edgeKey = GetEdgeKey(fromNode, toNode);
        if (traversedEdges.Contains(edgeKey))
        {
            return false;
        }

        traversedEdges.Add(edgeKey);
        return true;
    }

    private bool HasEdge(int fromNode, int toNode)
    {
        for (int i = 0; i < puzzleEdges.Length; i++)
        {
            PasswordSafePuzzleEdge edge = puzzleEdges[i];
            if ((edge.from == fromNode && edge.to == toNode) || (edge.from == toNode && edge.to == fromNode))
            {
                return true;
            }
        }

        return false;
    }

    private string GetEdgeKey(int fromNode, int toNode)
    {
        int minIndex = Mathf.Min(fromNode, toNode);
        int maxIndex = Mathf.Max(fromNode, toNode);
        return $"{minIndex}_{maxIndex}";
    }

    private int FindNodeAtScreenPosition(Vector2 screenPosition)
    {
        for (int i = 0; i < puzzleNodes.Length; i++)
        {
            if (IsMouseOverNode(screenPosition, i))
            {
                return i;
            }
        }

        return -1;
    }

    private bool IsMouseOverNode(Vector2 screenPosition, int nodeIndex)
    {
        Rect puzzleRect = GetPuzzleRect();
        Vector2 nodePosition = GetNodeScreenPosition(puzzleRect, nodeIndex);
        return Vector2.Distance(screenPosition, nodePosition) <= nodeRadius;
    }

    private void DrawPuzzleUI()
    {
        Color previousColor = GUI.color;
        GUI.color = dimColor;
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);

        Rect panelRect = GetPuzzleRect();
        GUI.color = panelColor;
        GUI.Box(panelRect, GUIContent.none);
        GUI.color = previousColor;

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 28,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperCenter,
            normal = { textColor = Color.white }
        };
        GUI.Label(new Rect(panelRect.x, panelRect.y + 18f, panelRect.width, 36f), "一笔画解锁", titleStyle);

        GUIStyle hintStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16,
            alignment = TextAnchor.UpperCenter,
            normal = { textColor = new Color(0.9f, 0.92f, 0.98f, 0.9f) }
        };
        GUI.Label(new Rect(panelRect.x, panelRect.y + 56f, panelRect.width, 24f), "按住鼠标左键，一笔连通全部线段", hintStyle);
        GUI.Label(new Rect(panelRect.x, panelRect.y + panelRect.height - 34f, panelRect.width, 24f), "按 Esc 退出", hintStyle);

        for (int i = 0; i < puzzleEdges.Length; i++)
        {
            PasswordSafePuzzleEdge edge = puzzleEdges[i];
            Vector2 from = GetNodeScreenPosition(panelRect, edge.from);
            Vector2 to = GetNodeScreenPosition(panelRect, edge.to);
            bool isSolvedEdge = traversedEdges.Contains(GetEdgeKey(edge.from, edge.to));
            Color currentEdgeColor = GetCurrentEdgeColor(isSolvedEdge);
            DrawLine(from, to, currentEdgeColor, isSolvedEdge ? 6f : 4f);
        }

        for (int i = 0; i < puzzleNodes.Length; i++)
        {
            Vector2 nodePosition = GetNodeScreenPosition(panelRect, i);
            Rect nodeRect = new Rect(nodePosition.x - nodeRadius, nodePosition.y - nodeRadius, nodeRadius * 2f, nodeRadius * 2f);
            GUI.color = GetCurrentNodeColor(i);
            GUI.DrawTexture(nodeRect, Texture2D.whiteTexture);
            GUI.color = previousColor;
        }
    }

    private Rect GetPuzzleRect()
    {
        float width = 620f;
        float height = 520f;
        return new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
    }

    private Vector2 GetNodeScreenPosition(Rect puzzleRect, int nodeIndex)
    {
        Vector2 normalized = puzzleNodes[nodeIndex].normalizedPosition;
        float x = Mathf.Lerp(puzzleRect.x + 80f, puzzleRect.xMax - 80f, normalized.x);
        float y = Mathf.Lerp(puzzleRect.y + 100f, puzzleRect.yMax - 80f, normalized.y);
        return new Vector2(x, y);
    }

    private void DrawLine(Vector2 from, Vector2 to, Color color, float thickness)
    {
        Matrix4x4 previousMatrix = GUI.matrix;
        Color previousColor = GUI.color;

        float angle = Vector2.SignedAngle(Vector2.right, to - from);
        float length = Vector2.Distance(from, to);

        GUI.color = color;
        GUIUtility.RotateAroundPivot(angle, from);
        GUI.DrawTexture(new Rect(from.x, from.y - thickness * 0.5f, length, thickness), Texture2D.whiteTexture);

        GUI.matrix = previousMatrix;
        GUI.color = previousColor;
    }

    private Vector2 EventMousePosition()
    {
        return new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
    }

    private void AddRewardToInventory()
    {
        CollectibleInventory inventory = CollectibleInventory.ActiveInstance;
        if (inventory != null)
        {
            inventory.AddCollectible(rewardItemId);
        }

        if (BackpackContentsNode.ActiveInstance != null)
        {
            BackpackContentsNode.ActiveInstance.AddRuntimeItem(new BackpackItemConfig
            {
                id = rewardItemId,
                displayName = rewardDisplayName,
                itemType = rewardItemType,
                detailTitle = string.IsNullOrWhiteSpace(rewardDetailTitle) ? rewardDisplayName : rewardDetailTitle,
                contentText = rewardDetailText
            });
        }
    }

    private bool HasRewardAlreadyCollected()
    {
        CollectibleInventory inventory = CollectibleInventory.ActiveInstance;
        return inventory != null && inventory.HasCollectible(rewardItemId);
    }

    private void PlayFailFeedback()
    {
        if (isFeedbackPlaying)
        {
            return;
        }

        if (puzzleFeedbackCoroutine != null)
        {
            StopCoroutine(puzzleFeedbackCoroutine);
        }

        puzzleFeedbackCoroutine = StartCoroutine(FailFeedbackRoutine());
    }

    private void PlaySuccessFeedback()
    {
        if (isFeedbackPlaying)
        {
            return;
        }

        if (puzzleFeedbackCoroutine != null)
        {
            StopCoroutine(puzzleFeedbackCoroutine);
        }

        puzzleFeedbackCoroutine = StartCoroutine(SuccessFeedbackRoutine());
    }

    private System.Collections.IEnumerator FailFeedbackRoutine()
    {
        isFeedbackPlaying = true;
        showFailFlash = true;
        showSuccessFlash = false;
        isDraggingPath = false;

        yield return new WaitForSeconds(failFlashDuration);

        showFailFlash = false;
        ResetPuzzleState();
        isFeedbackPlaying = false;
        puzzleFeedbackCoroutine = null;
    }

    private System.Collections.IEnumerator SuccessFeedbackRoutine()
    {
        isFeedbackPlaying = true;
        showSuccessFlash = true;
        showFailFlash = false;
        isDraggingPath = false;

        yield return new WaitForSeconds(successFlashDelay);

        showSuccessFlash = false;
        yield return new WaitForSeconds(rewardDelayAfterSuccessFlash);

        isFeedbackPlaying = false;
        puzzleFeedbackCoroutine = null;
        SolvePuzzle();
    }

    private Color GetCurrentEdgeColor(bool isSolvedEdge)
    {
        if (showSuccessFlash)
        {
            return successFlashColor;
        }

        if (showFailFlash)
        {
            return failFlashColor;
        }

        return isSolvedEdge ? solvedEdgeColor : edgeColor;
    }

    private Color GetCurrentNodeColor(int nodeIndex)
    {
        if (showSuccessFlash)
        {
            return successFlashColor;
        }

        if (showFailFlash)
        {
            return failFlashColor;
        }

        return nodeIndex == currentNodeIndex ? activeNodeColor : nodeColor;
    }

    private void MarkSolvedAndDisableInteraction()
    {
        isSolved = true;

        if (cachedCollider != null)
        {
            cachedCollider.enabled = false;
        }
    }

    private void ShowMessage(string message, bool lockPlayer)
    {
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
        if (playerInputs == null)
        {
            Cursor.visible = puzzleOpen;
            Cursor.lockState = puzzleOpen ? CursorLockMode.None : CursorLockMode.Locked;
            return;
        }

        if (puzzleOpen)
        {
            previousCursorLockMode = Cursor.lockState;
            previousCursorVisible = Cursor.visible;
            previousCursorInputForLook = playerInputs.cursorInputForLook;
            playerInputs.cursorInputForLook = false;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            return;
        }

        playerInputs.cursorInputForLook = previousCursorInputForLook;
        Cursor.visible = previousCursorVisible;
        Cursor.lockState = previousCursorLockMode;
    }
}
