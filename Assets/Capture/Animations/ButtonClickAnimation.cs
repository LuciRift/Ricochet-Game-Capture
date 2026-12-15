using UnityEngine;

/// <summary>Click "punch": the button dips to 92% and springs back with a slight overshoot.</summary>
public class ButtonClickAnimation : MonoBehaviour
{
    public GameObject button;

    public void onButtonClickAnimation()
    {
        GameObject target = button != null ? button : gameObject;
        LeanTween.cancel(target);
        target.transform.localScale = Vector3.one;
        if (RgcTheme.ReduceMotion) return;

        target.transform.localScale = Vector3.one * 0.92f;
        LeanTween.scale(target, Vector3.one, 0.22f)
            .setEase(LeanTweenType.easeOutBack)
            .setIgnoreTimeScale(true);
    }
}
