using UnityEngine;
using UnityEngine.Serialization;

public class ScreenshotButton : MonoBehaviour
{

    [FormerlySerializedAs("videoGameCaptureController")] public RicochetGameCaptureController ricochetGameCaptureController;

    public void onButttonClick()
    {
        ricochetGameCaptureController.screenshotManager.takeScreenshot();
    }

}
