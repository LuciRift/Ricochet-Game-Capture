using UnityEngine;

/*
 * Animator for the Settings, CaptureCardSettings, popups and Info HUD panels using LeanTween.
 * Open: 260 ms ease-out-quart slide from the start point + fade in.
 * Close: 180 ms ease-in slide back + fade out, then deactivates.
 * With reduce motion enabled the slide is skipped and only a short fade plays.
 */
public class ScreenAnimation : MonoBehaviour
{
    public GameObject startAnimationPoint;
    public GameObject endAnimationPoint;

    [Tooltip("Legacy duration; motion now follows the RgcTheme timing tokens.")]
    public float time = 0.15f;

    private CanvasGroup _group;
    private bool _closing;

    public bool IsOpen => gameObject.activeSelf && !_closing;

    public void show(bool show)
    {
        if (!show)
        {
            stopAnimation();
            return;
        }
        startAnimation();
    }

    private CanvasGroup Group
    {
        get
        {
            if (_group == null)
            {
                _group = GetComponent<CanvasGroup>();
                if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();
            }
            return _group;
        }
    }

    private void startAnimation()
    {
        LeanTween.cancel(gameObject);
        bool wasHidden = !gameObject.activeSelf || _closing || Group.alpha < 0.01f;
        _closing = false;
        gameObject.SetActive(true);

        CanvasGroup group = Group;
        group.interactable = true;
        group.blocksRaycasts = true;
        if (wasHidden) group.alpha = 0f;

        float dur = RgcTheme.Dur(RgcTheme.PanelOpen);
        if (startAnimationPoint != null && endAnimationPoint != null)
        {
            if (RgcTheme.ReduceMotion)
            {
                transform.position = endAnimationPoint.transform.position;
            }
            else
            {
                if (wasHidden) transform.position = startAnimationPoint.transform.position;
                LeanTween.move(gameObject, endAnimationPoint.transform.position, dur)
                    .setEase(LeanTweenType.easeOutQuart)
                    .setIgnoreTimeScale(true);
            }
        }

        LeanTween.alphaCanvas(group, 1f, dur * 0.8f)
            .setEase(LeanTweenType.easeOutCubic)
            .setIgnoreTimeScale(true);
    }

    private void stopAnimation()
    {
        if (!gameObject.activeSelf || _closing) return;

        LeanTween.cancel(gameObject);
        _closing = true;
        CanvasGroup group = Group;
        group.interactable = false;
        group.blocksRaycasts = false;

        float dur = RgcTheme.Dur(RgcTheme.PanelClose);
        if (startAnimationPoint != null && !RgcTheme.ReduceMotion)
        {
            LeanTween.move(gameObject, startAnimationPoint.transform.position, dur)
                .setEase(LeanTweenType.easeInCubic)
                .setIgnoreTimeScale(true);
        }

        LeanTween.alphaCanvas(group, 0f, dur)
            .setEase(LeanTweenType.easeInQuad)
            .setIgnoreTimeScale(true)
            .setOnComplete(hideSettingsMenu);
    }

    private void hideSettingsMenu()
    {
        _closing = false;
        if (this != null && gameObject != null)
        {
            gameObject.SetActive(false);
        }
    }

    private void OnDisable()
    {
        if (_closing)
        {
            LeanTween.cancel(gameObject);
            _closing = false;
        }
    }

    private void OnDestroy()
    {
        LeanTween.cancel(gameObject);
    }
}
