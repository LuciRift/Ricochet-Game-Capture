using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class SampelRate : MonoBehaviour
{
    public TMP_Dropdown dropdown;
    [FormerlySerializedAs("vgc")] public RicochetGameCaptureController rgc;


    void Start()
    {
        List<string> options = new List<string>();
        //for (int i = 0; i < rgc.audioPureFMOD.availableRates.Length; i++)
        //{
            //options.Add(rgc.audioPureFMOD.availableRates[i] + " Hz");
        //}
        //dropdown.ClearOptions();
        //dropdown.AddOptions(options);

        //int savedIndex = PlayerPrefs.GetInt("SavedSampleRateIndex", 1);
        //if (savedIndex >= 0 && savedIndex < rgc.audioPureFMOD.availableRates.Length)
        //{
            //dropdown.value = savedIndex;
        //}
        //else
        //{
         //   dropdown.value = 1;
        //}
        //dropdown.RefreshShownValue();
    }

    public void HandleInputData(int val)
    {
        PlayerPrefs.SetInt("SavedSampleRateIndex", val);
        PlayerPrefs.Save();

        //int selectedHz = rgc.audioPureFMOD.availableRates[val];
        //rgc.audioPureFMOD.UpdateSampleRate(selectedHz);
    }
}
