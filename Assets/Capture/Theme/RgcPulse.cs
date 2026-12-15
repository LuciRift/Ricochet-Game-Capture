using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Gentle alpha "breathing" for HUD accents (no-signal glow, pause ring). Respects reduce motion.</summary>
public class RgcPulse : MonoBehaviour
{
    public Graphic target;
    public float minAlpha = 0.35f;
    public float maxAlpha = 1f;
    public float period = 2.4f;
    public bool scale;
    public float scaleAmount = 0.08f;

    private float _t;
    private Vector3 _baseScale;

    private void Awake()
    {
        if (target == null) target = GetComponent<Graphic>();
        _baseScale = transform.localScale;
    }

    private void OnEnable() { _t = 0f; }

    private void Update()
    {
        if (target == null) return;
        if (RgcTheme.ReduceMotion)
        {
            target.color = RgcTheme.WithAlpha(target.color, maxAlpha);
            return;
        }
        _t += Time.unscaledDeltaTime;
        float k = 0.5f - 0.5f * Mathf.Cos(_t / period * Mathf.PI * 2f);
        target.color = RgcTheme.WithAlpha(target.color, Mathf.Lerp(minAlpha, maxAlpha, k));
        if (scale) transform.localScale = _baseScale * (1f + scaleAmount * k);
    }
}
