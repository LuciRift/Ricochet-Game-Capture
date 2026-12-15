using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;


public class FullscreenButton : MonoBehaviour
{
    [FormerlySerializedAs("videoGameCaptureController")] public RicochetGameCaptureController ricochetGameCaptureController;
    public void TaskOnClick()
    {
        ricochetGameCaptureController.changeWindowMode();
    }
}
