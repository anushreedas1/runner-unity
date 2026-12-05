using UnityEngine;

// Settings that apply as soon as the game starts.
public static class GameSettings
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Apply()
    {
        QualitySettings.vSyncCount = 0;

        // A phone that cannot hold 60 feels much smoother locked to a steady 30
        // than running at a frame rate that jumps around. Raise the 30 later, if the game gets lighter.
        Application.targetFrameRate = Application.isMobilePlatform ? 30 : 60;

        // Don't let the screen turn off while you're playing
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
    }
}