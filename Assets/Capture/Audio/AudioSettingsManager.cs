using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class AudioSettingsManager : MonoBehaviour
{
    [FormerlySerializedAs("vgcc")] public RicochetGameCaptureController rgcc;

    public TMP_InputField latencyInput;
    public TMP_InputField bufferInput;

    public Slider latencySlider;
    public Slider bufferSlider;

    private Coroutine _bufferRestartDebounce;

    void Start()
    {
        SyncUI();
    }

    public void SyncUI()
    {
        if (rgcc == null || rgcc.audioPureFMOD == null) return;

        float latency = rgcc.audioPureFMOD.targetLatencySeconds;
        float buffer = rgcc.audioPureFMOD.bufferSizeSeconds;

        if (latencySlider != null)
        {
            latencySlider.SetValueWithoutNotify(latency);
        }
        if (bufferSlider != null)
        {
            bufferSlider.SetValueWithoutNotify(buffer);
        }
        if (latencyInput != null)
        {
            latencyInput.SetTextWithoutNotify(latency.ToString("0.###", CultureInfo.InvariantCulture));
        }
        if (bufferInput != null)
        {
            bufferInput.SetTextWithoutNotify(buffer.ToString("0.##", CultureInfo.InvariantCulture));
        }
    }

    public void SetLatency(float latency)
    {
        if (rgcc == null || rgcc.audioPureFMOD == null) return;

        float clamped = Mathf.Clamp(latency, AudioPureFMOD.MinLatencySeconds, AudioPureFMOD.MaxLatencySeconds);
        rgcc.audioPureFMOD.targetLatencySeconds = clamped;

        if (latencySlider != null)
        {
            latencySlider.SetValueWithoutNotify(clamped);
        }
        if (latencyInput != null)
        {
            latencyInput.SetTextWithoutNotify(clamped.ToString("0.###", CultureInfo.InvariantCulture));
        }
    }

    public void SetBuffer(float buffer)
    {
        if (rgcc == null || rgcc.audioPureFMOD == null) return;

        float clamped = Mathf.Clamp(buffer, AudioPureFMOD.MinBufferSeconds, AudioPureFMOD.MaxBufferSeconds);
        bool changed = !Mathf.Approximately(rgcc.audioPureFMOD.bufferSizeSeconds, clamped);
        rgcc.audioPureFMOD.bufferSizeSeconds = clamped;

        if (bufferSlider != null)
        {
            bufferSlider.SetValueWithoutNotify(clamped);
        }
        if (bufferInput != null)
        {
            bufferInput.SetTextWithoutNotify(clamped.ToString("0.##", CultureInfo.InvariantCulture));
        }

        // Buffer length requires reallocating FMOD's PCM ring buffer; debounce while dragging slider
        if (changed && isActiveAndEnabled && rgcc.audioPureFMOD.IsCapturing)
        {
            if (_bufferRestartDebounce != null)
            {
                StopCoroutine(_bufferRestartDebounce);
            }
            _bufferRestartDebounce = StartCoroutine(DebouncedAudioRestart());
        }
    }

    private IEnumerator DebouncedAudioRestart()
    {
        yield return new WaitForSecondsRealtime(0.35f);
        _bufferRestartDebounce = null;
        if (rgcc != null && rgcc.audioPureFMOD != null && rgcc.audioPureFMOD.IsCapturing)
        {
            rgcc.audioPureFMOD.RestartAudio();
        }
    }

    public void OnLatencyInputEndEdit(string rawInput)
    {
        if (rgcc == null || rgcc.audioPureFMOD == null) return;

        float validatedValue = rgcc.ValidateAndClamp(
            rawInput,
            AudioPureFMOD.MinLatencySeconds,
            AudioPureFMOD.MaxLatencySeconds,
            rgcc.audioPureFMOD.getDefaultLatency());
        SetLatency(validatedValue);
    }

    public void OnBufferInputEndEdit(string rawInput)
    {
        if (rgcc == null || rgcc.audioPureFMOD == null) return;

        float validatedValue = rgcc.ValidateAndClamp(
            rawInput,
            AudioPureFMOD.MinBufferSeconds,
            AudioPureFMOD.MaxBufferSeconds,
            rgcc.audioPureFMOD.getDefaultBufferSize());
        SetBuffer(validatedValue);
    }

    public void SetDefaultLatency()
    {
        if (rgcc != null && rgcc.audioPureFMOD != null)
        {
            SetLatency(rgcc.audioPureFMOD.getDefaultLatency());
        }
    }

    public void SetDefaultBuffer()
    {
        if (rgcc != null && rgcc.audioPureFMOD != null)
        {
            SetBuffer(rgcc.audioPureFMOD.getDefaultBufferSize());
        }
    }
}
