using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class MuteButton : MonoBehaviour
{
    [FormerlySerializedAs("videoGameCaptureController")] public RicochetGameCaptureController ricochetGameCaptureController;
    public void clickMuteButton()
    {
        ricochetGameCaptureController.muteSound();
    }
}
