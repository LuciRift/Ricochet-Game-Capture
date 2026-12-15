using UnityEngine;

/// <summary>Legacy left-panel slide (x -512 -> 0) with LuciRift easing and fade.</summary>
public class SettingsAnimation : MonoBehaviour
{
    private const float HiddenX = -512f;
    private CanvasGroup _group;

    public void showSettings(bool show)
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
            if (_group == null) _group = GetComponent<CanvasGroup>();
            if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();
            return _group;
        }
    }

    private void startAnimation()
    {
        LeanTween.cancel(gameObject);
        gameObject.SetActive(true);
        float dur = RgcTheme.Dur(RgcTheme.PanelOpen);
        Group.alpha = 0f;
        Group.blocksRaycasts = true;

        if (!RgcTheme.ReduceMotion)
        {
            Vector3 pos = transform.position;
            pos.x = HiddenX;
            transform.position = pos;
            LeanTween.moveX(gameObject, 0f, dur).setEase(LeanTweenType.easeOutQuart).setIgnoreTimeScale(true);
        }
        LeanTween.alphaCanvas(Group, 1f, dur * 0.8f).setIgnoreTimeScale(true);
    }

    private void stopAnimation()
    {
        if (!gameObject.activeSelf) return;

        LeanTween.cancel(gameObject);
        float dur = RgcTheme.Dur(RgcTheme.PanelClose);
        Group.blocksRaycasts = false;
        if (!RgcTheme.ReduceMotion)
        {
            LeanTween.moveX(gameObject, HiddenX, dur).setEase(LeanTweenType.easeInCubic).setIgnoreTimeScale(true);
        }
        LeanTween.alphaCanvas(Group, 0f, dur).setIgnoreTimeScale(true).setOnComplete(hideSettingsMenu);
    }

    private void hideSettingsMenu()
    {
        if (this != null && gameObject != null)
        {
            gameObject.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        LeanTween.cancel(gameObject);
    }
}
