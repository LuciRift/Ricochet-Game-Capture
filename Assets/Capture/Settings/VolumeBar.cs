using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class VolumeBar : MonoBehaviour
{
    private const float AutoHideDelaySeconds = 1.5f;

    public Slider volumeBar;
    [FormerlySerializedAs("vgc")] public RicochetGameCaptureController rgc;
    public ScreenAnimation screenAnimation;

    private float _hideAtUnscaledTime;
    private bool _isHiding;

    public void UpdateVolumeBar()
    {
        SyncSliderValue();
        if (rgc != null && rgc.audioPureFMOD != null)
        {
            rgc.audioPureFMOD.PlaySoundEffektByName("UI_CLICK");
        }

        _hideAtUnscaledTime = Time.unscaledTime + AutoHideDelaySeconds;
        if (_isHiding)
        {
            _isHiding = false;
            if (screenAnimation != null)
            {
                screenAnimation.show(true);
            }
        }
    }

    private void OnEnable()
    {
        _isHiding = false;
        _hideAtUnscaledTime = Time.unscaledTime + AutoHideDelaySeconds;
        SyncSliderValue();

        if (screenAnimation != null)
        {
            screenAnimation.show(true);
        }
    }

    private void Update()
    {
        if (!_isHiding && Time.unscaledTime >= _hideAtUnscaledTime)
        {
            _isHiding = true;
            if (screenAnimation != null)
            {
                screenAnimation.show(false);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }

    private void SyncSliderValue()
    {
        if (volumeBar == null || rgc == null) return;

        float currentVolume = rgc.audioPureFMOD != null ? rgc.audioPureFMOD.volume : rgc.soundVolume;
        volumeBar.SetValueWithoutNotify(Mathf.Clamp(currentVolume, volumeBar.minValue, volumeBar.maxValue));
    }
}
