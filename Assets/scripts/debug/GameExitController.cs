using UnityEngine;

public class GameExitController : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private KeyCode quitKey = KeyCode.F10;

    [Header("Debug")]
    [SerializeField] private bool logOnQuit = true;

    private void Update()
    {
        if (!Input.GetKeyDown(quitKey))
        {
            return;
        }

        QuitGame();
    }

    public void QuitGame()
    {
        if (logOnQuit)
        {
            Debug.Log("Quit requested.", this);
        }

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
