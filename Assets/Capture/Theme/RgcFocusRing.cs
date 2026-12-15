using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Visible keyboard / gamepad focus for the whole UI. Draws a glowing chamfer ring around the
/// selected control on a top-most overlay canvas, but only while the user navigates with the
/// keyboard or a gamepad (mouse users never see a stale ring). Adds Tab / Shift+Tab navigation
/// in reading order, scoped to the open modal when there is one.
/// </summary>
[DisallowMultipleComponent]
public class RgcFocusRing : MonoBehaviour
{
    public Sprite ringSprite;
    public Color ringColor = new Color(0.239f, 0.482f, 1f, 1f);
    [Tooltip("Ring padding around the control, in 1080p reference pixels.")]
    public float padding = 6f;

    public static bool KeyboardMode { get; private set; }

    private RectTransform _ring;
    private Image _ringImage;
    private Canvas _canvas;
    private Vector3 _lastMouse;
    private float _pulse;

    private void Awake()
    {
        _canvas = gameObject.GetComponent<Canvas>();
        if (_canvas == null) _canvas = gameObject.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.overrideSorting = true;
        _canvas.sortingOrder = 32000;

        var go = new GameObject("Ring", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(transform, false);
        _ring = (RectTransform)go.transform;
        _ring.anchorMin = _ring.anchorMax = Vector2.zero;
        _ring.pivot = Vector2.zero;
        _ringImage = go.GetComponent<Image>();
        _ringImage.sprite = ringSprite;
        _ringImage.type = Image.Type.Sliced;
        _ringImage.raycastTarget = false;
        _ringImage.color = ringColor;
        go.SetActive(false);
        _lastMouse = Input.mousePosition;
    }

    private void Update()
    {
        DetectInputMode();
        if (KeyboardMode && Input.GetKeyDown(KeyCode.Tab)) TabNavigate(Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
        UpdateRing();
    }

    private void DetectInputMode()
    {
        Vector3 m = Input.mousePosition;
        if ((m - _lastMouse).sqrMagnitude > 9f || Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Mathf.Abs(Input.mouseScrollDelta.y) > 0.01f)
        {
            KeyboardMode = false;
        }
        _lastMouse = m;

        if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow) ||
            Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow) ||
            Input.GetKeyDown(KeyCode.JoystickButton0) || Input.GetKeyDown(KeyCode.JoystickButton1))
        {
            bool wasKeyboard = KeyboardMode;
            KeyboardMode = true;
            if (!wasKeyboard) EnsureSomethingSelected();
        }
    }

    private void EnsureSomethingSelected()
    {
        EventSystem es = EventSystem.current;
        if (es == null) return;
        GameObject cur = es.currentSelectedGameObject;
        if (cur != null && cur.activeInHierarchy) return;
        Selectable first = FindFirstSelectable(RgcPanelFX.FocusScope);
        if (first != null) es.SetSelectedGameObject(first.gameObject);
    }

    public static Selectable FindFirstSelectable(Transform scope)
    {
        List<Selectable> list = Candidates(scope);
        return list.Count > 0 ? list[0] : null;
    }

    private static void TabNavigate(bool backwards)
    {
        EventSystem es = EventSystem.current;
        if (es == null) return;
        List<Selectable> list = Candidates(RgcPanelFX.FocusScope);
        if (list.Count == 0) return;
        GameObject cur = es.currentSelectedGameObject;
        int idx = -1;
        for (int i = 0; i < list.Count; i++) if (list[i].gameObject == cur) { idx = i; break; }
        int next = idx < 0 ? 0 : (idx + (backwards ? -1 : 1) + list.Count) % list.Count;
        es.SetSelectedGameObject(list[next].gameObject);
    }

    private static List<Selectable> Candidates(Transform scope)
    {
        var result = new List<Selectable>();
        foreach (Selectable s in Selectable.allSelectablesArray)
        {
            if (s == null || !s.IsInteractable() || !s.isActiveAndEnabled) continue;
            if (s.navigation.mode == Navigation.Mode.None) continue;
            if (scope != null && !s.transform.IsChildOf(scope)) continue;
            CanvasGroup cg = s.GetComponentInParent<CanvasGroup>();
            if (cg != null && (!cg.interactable || cg.alpha < 0.05f)) continue;
            result.Add(s);
        }
        result.Sort((a, b) =>
        {
            Vector2 pa = ScreenCenter((RectTransform)a.transform), pb = ScreenCenter((RectTransform)b.transform);
            if (Mathf.Abs(pa.y - pb.y) > 12f) return pb.y.CompareTo(pa.y);
            return pa.x.CompareTo(pb.x);
        });
        return result;
    }

    private static Vector2 ScreenCenter(RectTransform rt)
    {
        Vector3[] c = new Vector3[4];
        rt.GetWorldCorners(c);
        Canvas canvas = rt.GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
        return (RectTransformUtility.WorldToScreenPoint(cam, c[0]) + RectTransformUtility.WorldToScreenPoint(cam, c[2])) * 0.5f;
    }

    private readonly Vector3[] _corners = new Vector3[4];

    private void UpdateRing()
    {
        EventSystem es = EventSystem.current;
        GameObject target = es != null ? es.currentSelectedGameObject : null;
        bool show = KeyboardMode && target != null && target.activeInHierarchy && target.transform is RectTransform;
        if (_ring.gameObject.activeSelf != show) _ring.gameObject.SetActive(show);
        if (!show) return;

        var rt = (RectTransform)target.transform;
        rt.GetWorldCorners(_corners);
        Canvas canvas = rt.GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
        Vector2 min = RectTransformUtility.WorldToScreenPoint(cam, _corners[0]);
        Vector2 max = RectTransformUtility.WorldToScreenPoint(cam, _corners[2]);

        float scale = Screen.height / 1080f;
        // The ring sprite has 16px of glow padding around the shape.
        float pad = (padding + 16f) * scale;
        _ring.anchoredPosition = min - new Vector2(pad, pad);
        _ring.sizeDelta = (max - min) + new Vector2(pad * 2f, pad * 2f);
        _ringImage.pixelsPerUnitMultiplier = 1f / Mathf.Max(0.35f, scale);

        if (!RgcTheme.ReduceMotion)
        {
            _pulse += Time.unscaledDeltaTime;
            float a = 0.78f + 0.22f * Mathf.Sin(_pulse * 4.2f);
            _ringImage.color = RgcTheme.WithAlpha(ringColor, a);
        }
    }
}
