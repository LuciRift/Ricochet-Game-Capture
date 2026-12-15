using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// LuciRift interaction feedback for any Selectable: eased color/glow transitions on hover, focus and
/// press (150 ms in / 100 ms out), a 0.96 press scale, a disabled state and an optional "active"
/// (toggled-on) state. Replaces uGUI ColorTint so every control feels consistent.
/// </summary>
[DisallowMultipleComponent]
public class RgcButtonFX : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler,
    ISelectHandler, IDeselectHandler
{
    public enum Variant { Primary, Secondary, Ghost, Danger, Field, Tile, Chip, DangerTile }

    public Variant variant = Variant.Secondary;
    [Tooltip("Main fill (usually the Selectable's target graphic).")]
    public Graphic background;
    [Tooltip("Optional 1px chamfer outline.")]
    public Graphic outline;
    [Tooltip("Optional outer glow sprite; its alpha is animated.")]
    public Graphic glow;
    [Tooltip("Optional icon tinted with the state color.")]
    public Graphic icon;
    [Tooltip("Optional label tinted with the state color.")]
    public TMP_Text label;
    public bool pressScale = true;
    [Tooltip("Toggled-on state (e.g. a selected choice tile). Rendered like a primary button.")]
    public bool isActive;

    private Selectable _selectable;
    private bool _hover, _pressed, _selected, _lastInteractable = true;
    private Vector3 _baseScale = Vector3.one;

    private struct Look
    {
        public Color bg, outline, icon, label;
        public float glow, scale;
    }

    private Look _from, _to, _current;
    private float _t = 1f, _dur = 0.15f;

    private void Awake()
    {
        _selectable = GetComponent<Selectable>();
        _baseScale = transform.localScale == Vector3.zero ? Vector3.one : transform.localScale;
        if (_selectable != null && background == null) background = _selectable.targetGraphic;
    }

    private void OnEnable()
    {
        _hover = _pressed = false;
        _selected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
        _current = Evaluate();
        Apply(_current);
        _t = 1f;
    }

    private void OnDisable()
    {
        transform.localScale = _baseScale;
    }

    public void SetActiveState(bool active)
    {
        if (isActive == active) return;
        isActive = active;
        Refresh(RgcTheme.HoverIn);
    }

    /// <summary>Re-read colors (e.g. after variant change) and snap to them.</summary>
    public void Snap()
    {
        _current = Evaluate();
        Apply(_current);
        _t = 1f;
    }

    public void OnPointerEnter(PointerEventData e) { _hover = true; Refresh(RgcTheme.HoverIn); }
    public void OnPointerExit(PointerEventData e) { _hover = false; _pressed = false; Refresh(RgcTheme.HoverOut); }
    public void OnPointerDown(PointerEventData e) { if (e.button != PointerEventData.InputButton.Left) return; _pressed = true; Refresh(0.08f); }
    public void OnPointerUp(PointerEventData e) { _pressed = false; Refresh(RgcTheme.HoverIn); }
    public void OnSelect(BaseEventData e) { _selected = true; Refresh(RgcTheme.HoverIn); }
    public void OnDeselect(BaseEventData e) { _selected = false; Refresh(RgcTheme.HoverOut); }

    private void Update()
    {
        bool interactable = _selectable == null || _selectable.IsInteractable();
        if (interactable != _lastInteractable)
        {
            _lastInteractable = interactable;
            Refresh(RgcTheme.HoverIn);
        }

        if (_t >= 1f) return;
        _t = Mathf.Min(1f, _t + Time.unscaledDeltaTime / Mathf.Max(0.0001f, _dur));
        float k = 1f - Mathf.Pow(1f - _t, 3f); // ease-out cubic
        _current = Lerp(_from, _to, k);
        Apply(_current);
    }

    private void Refresh(float duration)
    {
        _from = _current;
        _to = Evaluate();
        _dur = RgcTheme.Dur(duration);
        _t = isActiveAndEnabled ? 0f : 1f;
        if (_t >= 1f) { _current = _to; Apply(_current); }
    }

    private Look Evaluate()
    {
        bool interactable = _selectable == null || _selectable.IsInteractable();
        bool hot = interactable && (_hover || _selected);
        bool down = interactable && _pressed;
        Look l = new Look { scale = 1f };

        switch (isActive ? Variant.Primary : variant)
        {
            case Variant.Primary:
                l.bg = down ? RgcTheme.AccentPressed : hot ? RgcTheme.AccentHover : RgcTheme.Accent;
                l.outline = RgcTheme.WithAlpha(RgcTheme.AccentLight, hot ? 0.9f : 0.45f);
                l.icon = l.label = RgcTheme.TextOnAccent;
                l.glow = down ? 0.35f : hot ? 0.75f : (isActive ? 0.45f : 0.25f);
                break;
            case Variant.Danger:
            case Variant.DangerTile:
            {
                bool tile = variant == Variant.DangerTile;
                l.bg = hot || down ? RgcTheme.WithAlpha(RgcTheme.Danger, down ? 0.32f : 0.18f) : RgcTheme.WithAlpha(RgcTheme.SurfaceRaised, tile ? 1f : 0f);
                l.outline = hot ? RgcTheme.WithAlpha(RgcTheme.Danger, 0.8f) : RgcTheme.WithAlpha(RgcTheme.Border, tile ? 1f : 0f);
                l.icon = hot || down ? RgcTheme.DangerHover : (tile ? RgcTheme.AccentHover : RgcTheme.TextSecondary);
                l.label = hot || down ? RgcTheme.TextPrimary : RgcTheme.TextSecondary;
                l.glow = 0f;
                break;
            }
            case Variant.Ghost:
                l.bg = down ? RgcTheme.WithAlpha(RgcTheme.Accent, 0.25f) : hot ? RgcTheme.WithAlpha(RgcTheme.SurfaceHover, 0.9f) : RgcTheme.WithAlpha(RgcTheme.SurfaceRaised, 0f);
                l.outline = hot ? RgcTheme.BorderActive : RgcTheme.WithAlpha(RgcTheme.Border, 0f);
                l.icon = hot ? RgcTheme.AccentLight : RgcTheme.TextSecondary;
                l.label = hot ? RgcTheme.TextPrimary : RgcTheme.TextSecondary;
                l.glow = 0f;
                break;
            case Variant.Field:
                l.bg = down ? RgcTheme.SurfaceRaised : hot ? RgcTheme.Hex("101C36") : RgcTheme.SurfaceField;
                l.outline = hot || down ? RgcTheme.BorderActive : RgcTheme.Border;
                l.icon = hot ? RgcTheme.AccentLight : RgcTheme.AccentHover;
                l.label = RgcTheme.TextPrimary;
                l.glow = hot ? 0.35f : 0f;
                break;
            case Variant.Chip:
                l.bg = down ? RgcTheme.WithAlpha(RgcTheme.Accent, 0.3f) : hot ? RgcTheme.SurfaceHover : RgcTheme.SurfaceRaised;
                l.outline = hot ? RgcTheme.BorderActive : RgcTheme.BorderStrong;
                l.icon = hot ? RgcTheme.AccentLight : RgcTheme.AccentHover;
                l.label = RgcTheme.TextPrimary;
                l.glow = hot ? 0.3f : 0f;
                break;
            default: // Secondary, Tile
                l.bg = down ? RgcTheme.Hex("0E1830") : hot ? RgcTheme.SurfaceHover : RgcTheme.SurfaceRaised;
                l.outline = hot || down ? RgcTheme.BorderActive : RgcTheme.Border;
                l.icon = hot ? RgcTheme.AccentLight : RgcTheme.AccentHover;
                l.label = hot ? RgcTheme.TextPrimary : RgcTheme.TextSecondary;
                l.glow = hot ? 0.45f : 0f;
                break;
        }

        if (down && pressScale && !RgcTheme.ReduceMotion) l.scale = RgcTheme.PressScale;

        if (!interactable)
        {
            l.bg.a *= 0.45f; l.outline.a *= 0.45f; l.icon.a *= 0.4f; l.label.a *= 0.45f; l.glow = 0f;
        }
        return l;
    }

    private void Apply(Look l)
    {
        if (background != null) background.color = l.bg;
        if (outline != null) outline.color = l.outline;
        if (glow != null) glow.color = RgcTheme.WithAlpha(variant == Variant.Primary || isActive ? RgcTheme.AccentHover : RgcTheme.Accent, l.glow);
        if (icon != null) icon.color = l.icon;
        if (label != null) label.color = l.label;
        transform.localScale = _baseScale * l.scale;
    }

    private static Look Lerp(Look a, Look b, float k)
    {
        return new Look
        {
            bg = Color.Lerp(a.bg, b.bg, k),
            outline = Color.Lerp(a.outline, b.outline, k),
            icon = Color.Lerp(a.icon, b.icon, k),
            label = Color.Lerp(a.label, b.label, k),
            glow = Mathf.Lerp(a.glow, b.glow, k),
            scale = Mathf.Lerp(a.scale, b.scale, k)
        };
    }
}
