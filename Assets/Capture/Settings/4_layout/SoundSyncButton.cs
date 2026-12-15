using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class SoundSyncButton : MonoBehaviour
{
    [FormerlySerializedAs("videoGameCaptureController")] public RicochetGameCaptureController ricochetGameCaptureController;

    public void onButtonClick()
    {
        ricochetGameCaptureController.audioPureFMOD.RestartAudio();
    }
}
