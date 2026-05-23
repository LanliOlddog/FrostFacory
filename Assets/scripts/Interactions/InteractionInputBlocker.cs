using UnityEngine;

public static class InteractionInputBlocker
{
    private static float blockedUntilTime;

    public static bool IsBlocked => Time.time < blockedUntilTime;

    public static void BlockForSeconds(float duration)
    {
        if (duration <= 0f)
        {
            return;
        }

        blockedUntilTime = Mathf.Max(blockedUntilTime, Time.time + duration);
    }
}
