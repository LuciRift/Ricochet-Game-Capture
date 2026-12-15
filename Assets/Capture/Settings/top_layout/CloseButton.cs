using UnityEngine;
using UnityEngine.Serialization;

public class CloseButton : MonoBehaviour
{
    [FormerlySerializedAs("videoGameCaptureController")] public RicochetGameCaptureController ricochetGameCaptureController;
    public OpenCaptureCardSettingsButton openCaptureCardSettingsButton;

    public void clickCloseButton()
    {
        if (ricochetGameCaptureController != null)
        {
            ricochetGameCaptureController.openSettingsMenu();
        }

        if (openCaptureCardSettingsButton != null)
        {
            openCaptureCardSettingsButton.CloseIfOpen();
        }
    }
}
