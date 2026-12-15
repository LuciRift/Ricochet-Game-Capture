using UnityEngine;
using UnityEngine.Serialization;

public class DebugButton : MonoBehaviour
{
    [FormerlySerializedAs("vgc")] public RicochetGameCaptureController rgc;

    public void OnButtonClick() //Where?
    {
        rgc.audioPureFMOD.PrintFMODDebugInfo();
    }
}
