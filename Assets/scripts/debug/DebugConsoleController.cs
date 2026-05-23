using UnityEngine;

public class DebugConsoleController : MonoBehaviour
{
    [Header("Window")]
    [SerializeField] private bool visible = true;
    [SerializeField] private KeyCode toggleKey = KeyCode.BackQuote;
    [SerializeField] private Rect windowRect = new Rect(16f, 16f, 280f, 170f);

    private void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            visible = !visible;
        }
    }

    private void OnGUI()
    {
        if (!visible)
        {
            return;
        }

        GUI.depth = -1000;
        windowRect = GUI.Window(GetInstanceID(), windowRect, DrawWindow, "Debug Console");
    }

    private void DrawWindow(int windowId)
    {
        GUILayout.BeginVertical();

        GUILayout.Label("Development switches");

        bool introEnabled = GameDebugSettings.IntroSequenceEnabled;
        bool updatedIntroEnabled = GUILayout.Toggle(introEnabled, "Enable Intro Sequence");
        if (updatedIntroEnabled != introEnabled)
        {
            GameDebugSettings.IntroSequenceEnabled = updatedIntroEnabled;
        }

        GUILayout.Space(6f);
        GUILayout.Label("Current scene");

        using (new GUILayout.HorizontalScope())
        {
            GUI.enabled = PrologueIntroController.ActiveInstance != null;
            if (GUILayout.Button("Skip Current Intro"))
            {
                PrologueIntroController.ActiveInstance.SkipIntroImmediately();
            }

            GUI.enabled = true;
        }

        GUILayout.Space(6f);
        GUILayout.Label("Press ` to show/hide");

        GUILayout.EndVertical();
        GUI.DragWindow(new Rect(0f, 0f, 10000f, 20f));
    }
}
