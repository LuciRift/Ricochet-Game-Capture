using System;
using System.IO;
using UnityEngine;
using UnityEngine.Serialization;

public class ScreenshotManager : MonoBehaviour
{
    [FormerlySerializedAs("vgc")] public RicochetGameCaptureController rgc;
    public string screenshotFolderPath;

    public void checkIfScreenshotFolderExists()
    {
        string baseDir = (rgc != null && !string.IsNullOrEmpty(rgc.applicationPath))
            ? rgc.applicationPath
            : Application.persistentDataPath;

        screenshotFolderPath = Path.Combine(baseDir, "Screenshots");

        try
        {
            if (!Directory.Exists(screenshotFolderPath))
            {
                Directory.CreateDirectory(screenshotFolderPath);
                Debug.Log("[RGC Screenshot] Created screenshot folder: " + screenshotFolderPath);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[RGC Screenshot] Could not create screenshot folder '{screenshotFolderPath}': {ex.Message}");
            screenshotFolderPath = Application.persistentDataPath;
        }
    }

    public void takeScreenshot()
    {
        if (string.IsNullOrEmpty(screenshotFolderPath))
        {
            checkIfScreenshotFolderExists();
        }

        string screenshotName = "rgc-" + DateTime.Now.ToString("MM-dd-HH-mm-ss-yyyy") + ".png";
        string newScreenshotPath = Path.Combine(screenshotFolderPath, screenshotName);
        Debug.Log("[RGC Screenshot] Saving screenshot: " + newScreenshotPath);

        ScreenCapture.CaptureScreenshot(newScreenshotPath, 1);

        if (rgc != null && rgc.audioPureFMOD != null)
        {
            rgc.audioPureFMOD.PlaySoundEffektByName("SCREENSHOT");
        }
    }
}
