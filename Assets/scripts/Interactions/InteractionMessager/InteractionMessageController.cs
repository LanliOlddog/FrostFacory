using System.Collections;
using StarterAssets;
using UnityEngine;

public class InteractionMessageController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ThirdPersonController playerController;

    [Header("Timing")]
    [SerializeField] private float defaultDuration = 2.5f;
    [SerializeField] private float fadeSpeed = 5f;
    [SerializeField] private float promptRestoreDelay = 0.5f;

    [Header("Visual")]
    [SerializeField] private Vector2 panelSize = new Vector2(760f, 84f);
    [SerializeField] private float verticalScreenRatio = 0.24f;
    [SerializeField] private int fontSize = 28;
    [SerializeField] private Color backgroundColor = new Color(0.04f, 0.06f, 0.09f, 0.78f);
    [SerializeField] private Color textColor = new Color(0.95f, 0.97f, 1f, 1f);

    private string currentMessage = string.Empty;
    private float promptAlpha;
    private bool isShowing;
    private Coroutine messageCoroutine;

    public static InteractionMessageController ActiveInstance { get; private set; }
    public static bool HideWorldPrompts { get; private set; }
    public bool IsBusy => isShowing || promptAlpha > 0.001f || messageCoroutine != null;

    private void Awake()
    {
        if (ActiveInstance == null)
        {
            ActiveInstance = this;
        }
        else if (ActiveInstance != this)
        {
            Debug.LogWarning("Multiple InteractionMessageController instances found. Using the first active instance.", this);
        }

        if (playerController == null)
        {
            playerController = FindObjectOfType<ThirdPersonController>();
        }
    }

    private void OnDestroy()
    {
        if (ActiveInstance == this)
        {
            ActiveInstance = null;
        }

        HideWorldPrompts = false;

        if (isShowing)
        {
            SetPlayerLocked(false);
        }
    }

    private void Update()
    {
        float targetAlpha = isShowing ? 1f : 0f;
        promptAlpha = Mathf.MoveTowards(promptAlpha, targetAlpha, fadeSpeed * Time.deltaTime);
    }

    private void OnGUI()
    {
        if (promptAlpha <= 0.001f || string.IsNullOrWhiteSpace(currentMessage))
        {
            return;
        }

        GUIStyle backgroundStyle = new GUIStyle(GUI.skin.box);
        GUIStyle textStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = fontSize,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };

        Color previousColor = GUI.color;
        textStyle.normal.textColor = new Color(textColor.r, textColor.g, textColor.b, promptAlpha);

        Rect panelRect = new Rect(
            (Screen.width - panelSize.x) * 0.5f,
            Screen.height * verticalScreenRatio,
            panelSize.x,
            panelSize.y);

        GUI.color = new Color(backgroundColor.r, backgroundColor.g, backgroundColor.b, backgroundColor.a * promptAlpha);
        GUI.Box(panelRect, GUIContent.none, backgroundStyle);

        GUI.color = previousColor;
        GUI.Label(panelRect, currentMessage, textStyle);
    }

    public void ShowMessage(string message, float duration = -1f)
    {
        ShowMessage(message, duration, true);
    }

    public void ShowMessage(string message, float duration, bool lockPlayer)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        if (messageCoroutine != null)
        {
            StopCoroutine(messageCoroutine);
        }

        messageCoroutine = StartCoroutine(ShowMessageRoutine(message, duration > 0f ? duration : defaultDuration, lockPlayer));
    }

    private IEnumerator ShowMessageRoutine(string message, float duration, bool lockPlayer)
    {
        currentMessage = message;
        isShowing = true;
        HideWorldPrompts = true;
        if (lockPlayer)
        {
            SetPlayerLocked(true);
        }

        yield return new WaitForSeconds(duration);

        isShowing = false;
        if (lockPlayer)
        {
            SetPlayerLocked(false);
        }
        yield return new WaitUntil(() => promptAlpha <= 0.001f);
        yield return new WaitForSeconds(promptRestoreDelay);

        currentMessage = string.Empty;
        HideWorldPrompts = false;
        messageCoroutine = null;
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
}
