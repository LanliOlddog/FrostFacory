using System;
using System.Collections;
using StarterAssets;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[Serializable]
public class PrologueIntroCutsceneLine
{
    [TextArea(2, 6)] public string text;
    public float holdDuration = 2f;
}

[Serializable]
public class PrologueIntroCutsceneConfig
{
    public PrologueIntroCutsceneLine[] lines;
}

public class PrologueIntroController : MonoBehaviour
{
    public static PrologueIntroController ActiveInstance { get; private set; }

    [Header("References")]
    [SerializeField] private Image blackOverlay;
    [SerializeField] private ThirdPersonController playerController;
    [SerializeField] private TextAsset introCutsceneConfigJson;

    [Header("Timing")]
    [SerializeField] private float blackScreenHoldDuration = 1.5f;
    [SerializeField] private float fadeOutDuration = 2.5f;
    [SerializeField] private float lineTypeSpeed = 28f;
    [SerializeField] private float delayBeforeFirstLine = 0.2f;
    [SerializeField] private float skipHoldDuration = 1f;

    [Header("Visual")]
    [SerializeField] private int fontSize = 30;
    [SerializeField] private Color textColor = new Color(0.95f, 0.97f, 1f, 1f);
    [SerializeField] private Rect textArea = new Rect(0.18f, 0.38f, 0.64f, 0.24f);
    [SerializeField] private int skipHintFontSize = 18;
    [SerializeField] private Color skipHintColor = new Color(1f, 1f, 1f, 0.9f);

    private Coroutine introCoroutine;
    private PrologueIntroCutsceneConfig cachedConfig;
    private string currentLineText = string.Empty;
    private float overlayAlpha;
    private bool isPlaying;
    private bool introCompleted;
    private bool skipRequested;
    private float skipHoldTimer;

    public bool IsIntroCompleted => introCompleted;

    private void Awake()
    {
        ActiveInstance = this;

        if (playerController == null)
        {
            playerController = FindObjectOfType<ThirdPersonController>();
        }

        LoadConfig();
        StretchOverlayToFullscreen();

        if (!GameDebugSettings.IntroSequenceEnabled)
        {
            CompleteIntroInstantly();
            return;
        }

        if (blackOverlay != null)
        {
            blackOverlay.gameObject.SetActive(true);
        }

        SetOverlayAlpha(1f);
        SetPlayerLocked(true);
    }

    private void Start()
    {
        if (introCompleted)
        {
            return;
        }

        introCoroutine = StartCoroutine(PlayIntroSequence());
    }

    private void OnDestroy()
    {
        if (ActiveInstance == this)
        {
            ActiveInstance = null;
        }
    }

    private void OnGUI()
    {
        if (!isPlaying || string.IsNullOrWhiteSpace(currentLineText))
        {
            return;
        }

        GUIStyle textStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = fontSize,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };
        textStyle.normal.textColor = textColor;

        Rect rect = new Rect(
            Screen.width * textArea.x,
            Screen.height * textArea.y,
            Screen.width * textArea.width,
            Screen.height * textArea.height);

        GUI.Label(rect, currentLineText, textStyle);
        DrawSkipHint();
    }

    private IEnumerator PlayIntroSequence()
    {
        isPlaying = true;
        skipRequested = false;
        skipHoldTimer = 0f;
        SetPlayerLocked(true);

        if (blackOverlay != null)
        {
            blackOverlay.gameObject.SetActive(true);
        }

        SetOverlayAlpha(1f);

        if (blackScreenHoldDuration > 0f)
        {
            yield return StartCoroutine(WaitForSecondsSkippable(blackScreenHoldDuration));
        }

        if (skipRequested)
        {
            CompleteIntroInstantly();
            yield break;
        }

        if (delayBeforeFirstLine > 0f)
        {
            yield return StartCoroutine(WaitForSecondsSkippable(delayBeforeFirstLine));
        }

        if (skipRequested)
        {
            CompleteIntroInstantly();
            yield break;
        }

        if (cachedConfig != null && cachedConfig.lines != null)
        {
            for (int i = 0; i < cachedConfig.lines.Length; i++)
            {
                PrologueIntroCutsceneLine line = cachedConfig.lines[i];
                yield return StartCoroutine(TypeLine(line.text));
                if (skipRequested)
                {
                    break;
                }

                yield return StartCoroutine(WaitForSecondsSkippable(Mathf.Max(0f, line.holdDuration)));
                currentLineText = string.Empty;
                if (skipRequested)
                {
                    break;
                }
            }
        }

        currentLineText = string.Empty;

        if (skipRequested)
        {
            CompleteIntroInstantly();
            yield break;
        }

        yield return StartCoroutine(FadeOverlay(1f, 0f, fadeOutDuration));

        if (blackOverlay != null)
        {
            blackOverlay.gameObject.SetActive(false);
        }

        isPlaying = false;
        introCompleted = true;
        skipRequested = false;
        skipHoldTimer = 0f;
        SetPlayerLocked(false);
        introCoroutine = null;
    }

    private IEnumerator TypeLine(string fullText)
    {
        currentLineText = string.Empty;
        if (string.IsNullOrEmpty(fullText))
        {
            yield break;
        }

        float typedCharacters = 0f;
        while (typedCharacters < fullText.Length)
        {
            UpdateSkipInput();
            if (skipRequested)
            {
                yield break;
            }

            typedCharacters += lineTypeSpeed * Time.deltaTime;
            int visibleCount = Mathf.Clamp(Mathf.FloorToInt(typedCharacters), 0, fullText.Length);
            currentLineText = fullText.Substring(0, visibleCount);
            yield return null;
        }

        currentLineText = fullText;
    }

    private IEnumerator FadeOverlay(float from, float to, float duration)
    {
        if (blackOverlay == null)
        {
            yield break;
        }

        float elapsed = 0f;
        SetOverlayAlpha(from);

        while (elapsed < duration)
        {
            UpdateSkipInput();
            if (skipRequested)
            {
                yield break;
            }

            elapsed += Time.deltaTime;
            float normalized = duration <= 0.001f ? 1f : Mathf.Clamp01(elapsed / duration);
            SetOverlayAlpha(Mathf.Lerp(from, to, normalized));
            yield return null;
        }

        SetOverlayAlpha(to);
    }

    private IEnumerator WaitForSecondsSkippable(float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            UpdateSkipInput();
            if (skipRequested)
            {
                yield break;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    private void UpdateSkipInput()
    {
        if (!isPlaying || skipRequested)
        {
            return;
        }

        if (IsSkipHeld())
        {
            skipHoldTimer += Time.deltaTime;
            if (skipHoldTimer >= skipHoldDuration)
            {
                skipRequested = true;
            }

            return;
        }

        skipHoldTimer = 0f;
    }

    private bool IsSkipHeld()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            return Keyboard.current.qKey.isPressed;
        }
#endif
        return Input.GetKey(KeyCode.Q);
    }

    private void DrawSkipHint()
    {
        GUIStyle hintStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = skipHintFontSize,
            alignment = TextAnchor.MiddleRight,
            fontStyle = FontStyle.Bold
        };
        hintStyle.normal.textColor = skipHintColor;

        string hintText = $"长按 Q 跳过 {skipHoldTimer:0.0}/{skipHoldDuration:0.0}";
        Rect hintRect = new Rect(Screen.width - 320f, Screen.height - 56f, 280f, 24f);
        GUI.Label(hintRect, hintText, hintStyle);
    }

    private void StretchOverlayToFullscreen()
    {
        if (blackOverlay == null)
        {
            return;
        }

        RectTransform rectTransform = blackOverlay.rectTransform;
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
        rectTransform.anchoredPosition = Vector2.zero;
        rectTransform.localScale = Vector3.one;
    }

    private void SetOverlayAlpha(float alpha)
    {
        overlayAlpha = alpha;

        if (blackOverlay == null)
        {
            return;
        }

        if (!blackOverlay.gameObject.activeSelf)
        {
            blackOverlay.gameObject.SetActive(true);
        }

        Color color = blackOverlay.color;
        color.a = overlayAlpha;
        blackOverlay.color = color;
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

    public void SkipIntroImmediately()
    {
        if (introCompleted)
        {
            return;
        }

        if (introCoroutine != null)
        {
            StopCoroutine(introCoroutine);
            introCoroutine = null;
        }

        CompleteIntroInstantly();
    }

    private void CompleteIntroInstantly()
    {
        isPlaying = false;
        currentLineText = string.Empty;
        skipRequested = false;
        skipHoldTimer = 0f;
        SetOverlayAlpha(0f);
        if (blackOverlay != null)
        {
            blackOverlay.gameObject.SetActive(false);
        }

        SetPlayerLocked(false);
        introCompleted = true;
    }

    private void LoadConfig()
    {
        if (introCutsceneConfigJson == null || string.IsNullOrWhiteSpace(introCutsceneConfigJson.text))
        {
            cachedConfig = new PrologueIntroCutsceneConfig
            {
                lines = Array.Empty<PrologueIntroCutsceneLine>()
            };
            return;
        }

        cachedConfig = JsonUtility.FromJson<PrologueIntroCutsceneConfig>(introCutsceneConfigJson.text);
        if (cachedConfig == null || cachedConfig.lines == null)
        {
            cachedConfig = new PrologueIntroCutsceneConfig
            {
                lines = Array.Empty<PrologueIntroCutsceneLine>()
            };
        }
    }
}
