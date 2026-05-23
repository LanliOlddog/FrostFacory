using StarterAssets;
using UnityEngine;

public class PauseMenuController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ThirdPersonController playerController;
    [SerializeField] private StarterAssetsInputs playerInputs;

    [Header("Input")]
    [SerializeField] private KeyCode pauseKey = KeyCode.Escape;

    [Header("Visual")]
    [SerializeField] private Color dimColor = new Color(0f, 0f, 0f, 0.72f);
    [SerializeField] private Color panelColor = new Color(0.1f, 0.12f, 0.16f, 0.96f);
    [SerializeField] private Color titleColor = new Color(0.95f, 0.97f, 1f, 1f);

    private bool isPaused;
    private CursorLockMode previousCursorLockMode;
    private bool previousCursorVisible;
    private bool previousCursorInputForLook;

    private void Awake()
    {
        if (playerController == null)
        {
            playerController = FindObjectOfType<ThirdPersonController>();
        }

        if (playerInputs == null && playerController != null)
        {
            playerInputs = playerController.GetComponent<StarterAssetsInputs>();
        }
    }

    private void Update()
    {
        if (!Input.GetKeyDown(pauseKey))
        {
            return;
        }

        if (isPaused)
        {
            ResumeGame();
        }
        else
        {
            PauseGame();
        }
    }

    private void OnGUI()
    {
        if (!isPaused)
        {
            return;
        }

        Color previousColor = GUI.color;
        GUI.color = dimColor;
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);

        Rect panelRect = new Rect(Screen.width * 0.37f, Screen.height * 0.3f, Screen.width * 0.26f, Screen.height * 0.26f);
        GUI.color = panelColor;
        GUI.Box(panelRect, GUIContent.none);
        GUI.color = previousColor;

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 28,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperCenter
        };
        titleStyle.normal.textColor = titleColor;
        GUI.Label(new Rect(panelRect.x, panelRect.y + 20f, panelRect.width, 34f), "暂停", titleStyle);

        float buttonWidth = 180f;
        float buttonHeight = 40f;
        float buttonX = panelRect.x + (panelRect.width - buttonWidth) * 0.5f;

        if (GUI.Button(new Rect(buttonX, panelRect.y + 82f, buttonWidth, buttonHeight), "继续游戏"))
        {
            ResumeGame();
        }

        if (GUI.Button(new Rect(buttonX, panelRect.y + 136f, buttonWidth, buttonHeight), "退出游戏"))
        {
            QuitGame();
        }
    }

    public void PauseGame()
    {
        if (isPaused)
        {
            return;
        }

        isPaused = true;
        Time.timeScale = 0f;

        if (playerController != null)
        {
            playerController.SetExternalMovementLock(true);
            playerController.SetExternalCameraLock(true);
        }

        if (playerInputs != null)
        {
            previousCursorInputForLook = playerInputs.cursorInputForLook;
            playerInputs.cursorInputForLook = false;
            playerInputs.look = Vector2.zero;
            playerInputs.move = Vector2.zero;
            playerInputs.jump = false;
            playerInputs.sprint = false;
        }

        previousCursorLockMode = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ResumeGame()
    {
        if (!isPaused)
        {
            return;
        }

        isPaused = false;
        Time.timeScale = 1f;

        if (playerController != null)
        {
            playerController.SetExternalMovementLock(false);
            playerController.SetExternalCameraLock(false);
        }

        if (playerInputs != null)
        {
            playerInputs.cursorInputForLook = previousCursorInputForLook;
        }

        Cursor.lockState = previousCursorLockMode;
        Cursor.visible = previousCursorVisible;
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
