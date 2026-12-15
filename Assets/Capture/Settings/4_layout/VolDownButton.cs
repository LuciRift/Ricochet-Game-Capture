using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class VolDownButton : MonoBehaviour
{
    [FormerlySerializedAs("videoGameCaptureController")] public RicochetGameCaptureController ricochetGameCaptureController;

    public void onButtonClick()
    {
        ricochetGameCaptureController.changeAudioVolume(ricochetGameCaptureController.audioPureFMOD.volume - 0.10f);
    }
}
