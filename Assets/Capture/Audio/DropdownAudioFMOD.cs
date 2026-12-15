using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

public class DropdownAudioFMOD : MonoBehaviour
{
    public TMP_Dropdown captureCards;
    [FormerlySerializedAs("vgc")] public RicochetGameCaptureController rgc;

    private bool _initialized;

    void Start()
    {
        EnsureInitialized();
    }

    public void EnsureInitialized()
    {
        if (_initialized && captureCards != null && captureCards.options.Count > 0)
        {
            return;
        }
        RefreshDeviceList();
        _initialized = true;
    }

    public void HandleInputData(int val)
    {
        if (rgc == null || rgc.audioPureFMOD == null) return;

        Debug.Log($"[FMOD DROPDOWN AUDIO INPUT] Selected dropdown index: {val}");
        if (val <= 0)
        {
            Debug.Log("[FMOD DROPDOWN AUDIO INPUT] Stop Audio (No Audio Input)");
            rgc.audioPureFMOD.StopCapture();
            rgc.audioPureFMOD.lastUsedAudioSource = "No Audio Input";
            if (rgc.audioPureFMOD.audioInputdropdownLabel != null)
            {
                rgc.audioPureFMOD.audioInputdropdownLabel.text = "No Audio Input";
            }
        }
        else
        {
            // Since "No Audio Input" is at position 0, subtract 1 for the actual FMOD driver index
            int fmodIndex = val - 1;
            Debug.Log("[FMOD DROPDOWN AUDIO INPUT] Start FMOD recording with driver index: " + fmodIndex);
            rgc.audioPureFMOD.StartCaptureEngine(fmodIndex);
        }
    }

    public void RefreshDeviceList()
    {
        if (captureCards == null || !FMODUnity.RuntimeManager.IsInitialized) return;

        FMOD.System coreSystem = FMODUnity.RuntimeManager.CoreSystem;
        coreSystem.getRecordNumDrivers(out int numRecordDrivers, out _);

        List<string> options = new List<string> { "No Audio Input" };

        for (int i = 0; i < numRecordDrivers; i++)
        {
            if (coreSystem.getRecordDriverInfo(i, out string name, 256, out _, out _, out _, out _, out _) == FMOD.RESULT.OK)
            {
                options.Add(name);
            }
        }

        captureCards.ClearOptions();
        captureCards.AddOptions(options);

        string targetAudioInput = string.Empty;
        if (rgc != null)
        {
            if (rgc.audioPureFMOD != null && !string.IsNullOrEmpty(rgc.audioPureFMOD.lastUsedAudioSource))
            {
                targetAudioInput = rgc.audioPureFMOD.lastUsedAudioSource;
            }
            else if (rgc.saveSystem != null && rgc.saveSystem.getSetting() != null)
            {
                targetAudioInput = rgc.saveSystem.getSetting().audioInput;
            }
        }

        SyncSelection(targetAudioInput);
    }

    public void SyncSelection(string audioInputName)
    {
        if (captureCards == null) return;

        int dropdownIndex = 0;
        if (!string.IsNullOrEmpty(audioInputName) && audioInputName != "No Audio Input" && rgc != null && rgc.audioPureFMOD != null)
        {
            int fmodIndex = rgc.audioPureFMOD.getAudioSources().IndexOf(audioInputName);
            if (fmodIndex >= 0 && (fmodIndex + 1) < captureCards.options.Count)
            {
                dropdownIndex = fmodIndex + 1;
            }
        }

        captureCards.SetValueWithoutNotify(dropdownIndex);
        captureCards.RefreshShownValue();
    }
}
