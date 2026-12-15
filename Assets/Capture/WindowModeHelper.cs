using UnityEngine;

/// <summary>
/// Startup guard for the player window. Unity restores the last window size and mode from the
/// registry, which can leave the app tiny or in a broken windowed state after a crash or a
/// monitor change. This resets such a window to a sane 1280x720 windowed default.
/// </summary>
public static class WindowModeHelper
{
    private const int MinWidth = 640;
    private const int MinHeight = 360;
    private const int DefaultWidth = 1280;
    private const int DefaultHeight = 720;

    public static void NormalizeBrokenStartupWindowIfNeeded()
    {
        if (Application.isEditor || Screen.fullScreen)
        {
            return;
        }

        Resolution display = Screen.currentResolution;
        bool tooSmall = Screen.width < MinWidth || Screen.height < MinHeight;
        bool tooLarge = display.width > 0 && display.height > 0 &&
                        (Screen.width > display.width || Screen.height > display.height);

        if (tooSmall || tooLarge)
        {
            Debug.LogWarning($"[RGC Window] Restored window size {Screen.width}x{Screen.height} looks broken; resetting to {DefaultWidth}x{DefaultHeight} windowed.");
            Screen.SetResolution(DefaultWidth, DefaultHeight, FullScreenMode.Windowed);
        }
    }
}
