using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Panel entrance choreography: staggered fade-in of the panel's content rows (30 ms apart),
/// an optional scale/fade pop for popups that are toggled with SetActive, a dimmed backdrop for
/// modals, and focus management (keyboard users land on the first control of the panel).
/// </summary>
[DisallowMultipleComponent]
public class RgcPanelFX : MonoBehaviour
{
    [Tooltip("Children whose CanvasGroup alpha is staggered in. Empty = direct children.")]
    public List<RectTransform> staggerItems = new List<RectTransform>();
    [Tooltip("Scale + fade in when enabled (for panels without ScreenAnimation).")]
    public bool popOnEnable;
    [Tooltip("Modal: dims the app behind it and scopes Tab navigation to this panel.")]
    public bool isModal;
    public GameObject backdrop;

    /// <summary>Tab-navigation scope: the top-most open modal, otherwise null (whole UI).</summary>
    public static Transform FocusScope
    {
        get
        {
            for (int i = s_modals.Count - 1; i >= 0; i--)
                if (s_modals[i] != null && s_modals[i].isActiveAndEnabled) return s_modals[i].transform;
            return null;
        }
    }

    private static readonly List<RgcPanelFX> s_modals = new List<RgcPanelFX>();
    private readonly List<CanvasGroup> _groups = new List<CanvasGroup>();
    private float _t;
    private bool _playing;
    private CanvasGroup _selfGroup;

    private void OnEnable()
    {
        if (isModal) { s_modals.Remove(this); s_modals.Add(this); }
        if (backdrop != null) backdrop.SetActive(true);

        CollectGroups();
        _t = 0f;
        _playing = true;
        foreach (CanvasGroup g in _groups) g.alpha = 0f;

        if (popOnEnable && GetComponent<ScreenAnimation>() == null)
        {
            _selfGroup = GetComponent<CanvasGroup>();
            if (_selfGroup == null) _selfGroup = gameObject.AddComponent<CanvasGroup>();
            _selfGroup.alpha = 0f;
            transform.localScale = Vector3.one * (RgcTheme.ReduceMotion ? 1f : 0.96f);
        }
        Tick(0f);

        if (RgcFocusRing.KeyboardMode && EventSystem.current != null)
        {
            Selectable first = RgcFocusRing.FindFirstSelectable(transform);
            if (first != null) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }
    }

    private void OnDisable()
    {
        s_modals.Remove(this);
        if (backdrop != null) backdrop.SetActive(false);
        foreach (CanvasGroup g in _groups) if (g != null) g.alpha = 1f;
        if (_selfGroup != null) { _selfGroup.alpha = 1f; transform.localScale = Vector3.one; }
        _playing = false;
    }

    private void CollectGroups()
    {
        _groups.Clear();
        if (staggerItems.Count > 0)
        {
            foreach (RectTransform rt in staggerItems)
                if (rt != null) _groups.Add(GetGroup(rt.gameObject));
        }
        else
        {
            foreach (Transform child in transform)
                if (child.gameObject.activeSelf && !child.name.StartsWith("Rgc")) _groups.Add(GetGroup(child.gameObject));
        }
    }

    private static CanvasGroup GetGroup(GameObject go)
    {
        CanvasGroup g = go.GetComponent<CanvasGroup>();
        return g != null ? g : go.AddComponent<CanvasGroup>();
    }

    private void Update()
    {
        if (!_playing) return;
        _t += Time.unscaledDeltaTime;
        Tick(_t);
    }

    private void Tick(float t)
    {
        float itemDur = RgcTheme.Dur(0.22f);
        float step = RgcTheme.ReduceMotion ? 0f : RgcTheme.StaggerStep;
        bool done = true;
        for (int i = 0; i < _groups.Count; i++)
        {
            float k = Mathf.Clamp01((t - 0.04f - i * step) / itemDur);
            if (_groups[i] != null) _groups[i].alpha = 1f - Mathf.Pow(1f - k, 3f);
            if (k < 1f) done = false;
        }

        if (_selfGroup != null)
        {
            float k = Mathf.Clamp01(t / RgcTheme.Dur(RgcTheme.PanelOpen));
            float e = 1f - Mathf.Pow(1f - k, 4f);
            _selfGroup.alpha = e;
            if (!RgcTheme.ReduceMotion) transform.localScale = Vector3.one * Mathf.Lerp(0.96f, 1f, e);
            if (k < 1f) done = false;
        }

        if (done) _playing = false;
    }
}
