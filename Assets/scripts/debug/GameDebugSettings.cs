using UnityEngine;

public static class GameDebugSettings
{
    private const string IntroSequenceEnabledKey = "debug.intro_sequence_enabled";

    public static bool IntroSequenceEnabled
    {
        get => PlayerPrefs.GetInt(IntroSequenceEnabledKey, 1) == 1;
        set
        {
            PlayerPrefs.SetInt(IntroSequenceEnabledKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
