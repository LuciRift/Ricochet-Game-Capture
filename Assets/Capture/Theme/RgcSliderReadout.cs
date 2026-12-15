using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shows a slider's value as a percentage readout (used by the volume HUD).</summary>
public class RgcSliderReadout : MonoBehaviour
{
    public Slider slider;
    public TMP_Text readout;
    public string format = "{0}%";

    private int _last = int.MinValue;

    private void Update()
    {
        if (slider == null || readout == null) return;
        float range = Mathf.Max(0.0001f, slider.maxValue - slider.minValue);
        int pct = Mathf.RoundToInt((slider.value - slider.minValue) / range * 100f);
        if (pct == _last) return;
        _last = pct;
        readout.text = string.Format(format, pct);
    }
}
