using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

public class DropdownOutputSourcesFMOD : MonoBehaviour
{
    public TMP_Dropdown outputSources;
    [FormerlySerializedAs("vgc")] public RicochetGameCaptureController rgc;

    private bool _initialized;

    void Start()
    {
        EnsureInitialized();
    }

    public void EnsureInitialized()
    {
        if (_initialized && outputSources != null && outputSources.options.Count > 0)
        {
            return;
        }
        RefreshDeviceList();
        _initialized = true;
    }

    public void HandleInputData(int val)
    {
        if (rgc != null && rgc.audioPureFMOD != null)
        {
            rgc.audioPureFMOD.SetAudioOutputDevice(val);
        }
    }

    public void RefreshDeviceList()
    {
        if (outputSources == null || !FMODUnity.RuntimeManager.IsInitialized) return;

        FMOD.System coreSystem = FMODUnity.RuntimeManager.CoreSystem;
        coreSystem.getNumDrivers(out int numDrivers);

        List<string> options = new List<string>();
        for (int i = 0; i < numDrivers; i++)
        {
            if (coreSystem.getDriverInfo(i, out string name, 256, out _, out _, out _, out _) == FMOD.RESULT.OK)
            {
                options.Add(name);
            }
        }

        outputSources.ClearOptions();
        outputSources.AddOptions(options);

        coreSystem.getDriver(out int currentDriver);
        if (currentDriver >= 0 && currentDriver < options.Count)
        {
            outputSources.SetValueWithoutNotify(currentDriver);
            outputSources.RefreshShownValue();
            if (rgc != null && rgc.audioPureFMOD != null && string.IsNullOrEmpty(rgc.audioPureFMOD.lastUsedAudioOutput))
            {
                rgc.audioPureFMOD.lastUsedAudioOutput = rgc.audioPureFMOD.getOutputSourceById(currentDriver);
            }
        }
    }

    public void SyncSelection(string outputDeviceName)
    {
        EnsureInitialized();
        if (outputSources == null || rgc == null || rgc.audioPureFMOD == null) return;

        int index = !string.IsNullOrEmpty(outputDeviceName)
            ? rgc.audioPureFMOD.getOutputSources().IndexOf(outputDeviceName)
            : -1;

        if (index < 0 && FMODUnity.RuntimeManager.IsInitialized)
        {
            FMODUnity.RuntimeManager.CoreSystem.getDriver(out index);
        }

        if (index >= 0 && index < outputSources.options.Count)
        {
            outputSources.SetValueWithoutNotify(index);
            outputSources.RefreshShownValue();
        }
    }
}
