using System.Collections.Generic;
using Nobi.UiRoundedCorners;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Editor-side building blocks for the LuciRift theme: fonts, sprites, text roles, chamfer "skins"
/// (glow + fill + outline layers), selectable wiring and HUD decorations. Every helper is
/// idempotent (get-or-create by name), so the theme can be re-applied safely.
/// </summary>
public static class RgcUiKit
{
    // ---- Assets --------------------------------------------------------------------------------
    public static TMP_FontAsset Display => Load<TMP_FontAsset>(RgcTheme.FontDisplayPath);
    public static TMP_FontAsset Body => Load<TMP_FontAsset>(RgcTheme.FontBodyPath);
    public static TMP_FontAsset Semi => Load<TMP_FontAsset>(RgcTheme.FontSemiBoldPath);
    public static TMP_FontAsset Bold => Load<TMP_FontAsset>(RgcTheme.FontBoldPath);
    public static Material DisplayGlow => Load<Material>(RgcTheme.FontDisplayGlowPath);

    public static Sprite S(string name) => RgcSpriteGenerator.Load(name);

    public static Sprite LogoSprite
    {
        get
        {
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath("Assets/Capture/Images/RGC_logo.png"))
                if (o is Sprite s) return s;
            return null;
        }
    }

    private static readonly Dictionary<string, Object> s_cache = new Dictionary<string, Object>();

    private static T Load<T>(string path) where T : Object
    {
        if (s_cache.TryGetValue(path, out Object o) && o != null) return (T)o;
        T a = AssetDatabase.LoadAssetAtPath<T>(path);
        if (a == null) Debug.LogError("[RGC Theme] Missing asset " + path);
        s_cache[path] = a;
        return a;
    }

    public static void ClearCache() => s_cache.Clear();

    // ---- Logging -------------------------------------------------------------------------------
    public static readonly List<string> Styled = new List<string>();
    public static readonly List<string> Skipped = new List<string>();

    public static void Log(Transform t, string role) => Styled.Add($"{PathOf(t)} => {role}");
    public static void Skip(Transform t, string why) => Skipped.Add($"{PathOf(t)} ({why})");

    public static string PathOf(Transform t)
    {
        string p = t.name;
        while (t.parent != null) { t = t.parent; p = t.name + "/" + p; }
        return p;
    }

    // ---- Hierarchy -----------------------------------------------------------------------------
    public static Transform Find(Transform root, string path)
    {
        Transform cur = root;
        foreach (string seg in path.Split('/'))
        {
            Transform next = cur.Find(seg);
            if (next == null)
            {
                string trimmed = seg.Trim();
                for (int i = 0; i < cur.childCount; i++)
                    if (cur.GetChild(i).name.Trim() == trimmed) { next = cur.GetChild(i); break; }
            }
            if (next == null) return null;
            cur = next;
        }
        return cur;
    }

    /// <summary>Get or create a RectTransform child. Decorative children ignore parent layout groups.</summary>
    public static RectTransform Child(Transform parent, string name, bool ignoreLayout = true, int siblingIndex = -1)
    {
        Transform t = parent.Find(name);
        GameObject go;
        if (t == null)
        {
            go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
        }
        else go = t.gameObject;

        if (ignoreLayout)
        {
            LayoutElement le = Get<LayoutElement>(go);
            le.ignoreLayout = true;
        }
        if (siblingIndex >= 0) go.transform.SetSiblingIndex(Mathf.Min(siblingIndex, parent.childCount - 1));
        return (RectTransform)go.transform;
    }

    public static void Remove(Transform parent, string name)
    {
        Transform t = parent.Find(name);
        if (t != null) Object.DestroyImmediate(t.gameObject);
    }

    public static T Get<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    public static LayoutElement LE(Component c, float prefW = -1, float prefH = -1, float flexW = -1, float flexH = -1, float minW = -1, float minH = -1)
    {
        LayoutElement le = Get<LayoutElement>(c.gameObject);
        le.ignoreLayout = false;
        le.preferredWidth = prefW; le.preferredHeight = prefH;
        le.flexibleWidth = flexW; le.flexibleHeight = flexH;
        le.minWidth = minW; le.minHeight = minH;
        return le;
    }

    // ---- RectTransform -------------------------------------------------------------------------
    public static void Stretch(RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom); rt.offsetMax = new Vector2(-right, -top);
        rt.localScale = Vector3.one; rt.localRotation = Quaternion.identity;
    }

    public static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        rt.localScale = Vector3.one; rt.localRotation = Quaternion.identity;
    }

    public static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        rt.localScale = Vector3.one; rt.localRotation = Quaternion.identity;
    }

    // ---- Legacy cleanup ------------------------------------------------------------------------
    /// <summary>Removes rounded-corner shaders and drop shadows; the theme uses chamfer sprites + glow instead.</summary>
    public static void StripLegacy(GameObject go)
    {
        foreach (ImageWithRoundedCorners r in go.GetComponents<ImageWithRoundedCorners>()) Object.DestroyImmediate(r);
        foreach (ImageWithIndependentRoundedCorners r in go.GetComponents<ImageWithIndependentRoundedCorners>()) Object.DestroyImmediate(r);
        foreach (Shadow s in go.GetComponents<Shadow>()) Object.DestroyImmediate(s);
        Image img = go.GetComponent<Image>();
        if (img != null && img.material != null && img.material != Canvas.GetDefaultCanvasMaterial()) img.material = null;
    }

    public static void StripLegacyDeep(GameObject root)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) StripLegacy(t.gameObject);
    }

    public static void DisableLayout(GameObject go)
    {
        foreach (LayoutGroup lg in go.GetComponents<LayoutGroup>()) lg.enabled = false;
        ContentSizeFitter f = go.GetComponent<ContentSizeFitter>();
        if (f != null) f.enabled = false;
    }

    public static VerticalLayoutGroup VLayout(GameObject go, int l, int r, int t, int b, float spacing, TextAnchor align = TextAnchor.UpperCenter, bool expandH = false)
    {
        VerticalLayoutGroup v = Get<VerticalLayoutGroup>(go);
        v.enabled = true;
        v.padding = new RectOffset(l, r, t, b);
        v.spacing = spacing;
        v.childAlignment = align;
        v.childControlWidth = true; v.childControlHeight = true;
        v.childForceExpandWidth = true; v.childForceExpandHeight = expandH;
        v.childScaleWidth = false; v.childScaleHeight = false;
        return v;
    }

    public static HorizontalLayoutGroup HLayout(GameObject go, int l, int r, int t, int b, float spacing, TextAnchor align = TextAnchor.MiddleLeft, bool expandW = false, bool expandH = false)
    {
        HorizontalLayoutGroup h = Get<HorizontalLayoutGroup>(go);
        h.enabled = true;
        h.padding = new RectOffset(l, r, t, b);
        h.spacing = spacing;
        h.childAlignment = align;
        h.childControlWidth = true; h.childControlHeight = true;
        h.childForceExpandWidth = expandW; h.childForceExpandHeight = expandH;
        h.childScaleWidth = false; h.childScaleHeight = false;
        return h;
    }

    // ---- Images --------------------------------------------------------------------------------
    public static Image Img(GameObject go, Sprite sprite, Color color, Image.Type type = Image.Type.Sliced, float ppm = 1f, bool raycast = false)
    {
        Image img = Get<Image>(go);
        img.enabled = true;
        img.sprite = sprite;
        img.color = color;
        img.type = sprite == null ? Image.Type.Simple : type;
        img.pixelsPerUnitMultiplier = ppm;
        img.raycastTarget = raycast;
        img.material = null;
        img.fillCenter = true;
        return img;
    }

    public static Image Icon(GameObject go, Color color, Sprite sprite = null)
    {
        Image img = Get<Image>(go);
        img.enabled = true;
        if (sprite != null) img.sprite = sprite;
        img.color = color;
        img.type = Image.Type.Simple;
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.material = null;
        return img;
    }

    /// <summary>Makes the object's own Image an invisible hit area (keeps raycasts) so skin layers draw the look.</summary>
    public static Image HitArea(GameObject go, bool raycast = true)
    {
        Image img = Get<Image>(go);
        img.enabled = true;
        img.sprite = null;
        img.type = Image.Type.Simple;
        img.color = RgcTheme.Clear;
        img.raycastTarget = raycast;
        img.material = null;
        return img;
    }

    public struct Skin
    {
        public Image glow, fill, outline;
    }

    /// <summary>
    /// Layers a chamfered look under the content of <paramref name="rt"/>:
    /// RgcGlow (outer glow) -> RgcFill -> RgcOutline, as the first children (ignored by layout).
    /// ppm controls corner/stroke scale (higher = smaller corners).
    /// </summary>
    public static Skin ApplySkin(RectTransform rt, Color fill, Color? outline = null, Color? glow = null,
        float ppm = 1f, bool thinOutline = true, float glowPpm = -1f, bool chamfer = true)
    {
        HitArea(rt.gameObject, rt.GetComponent<Image>() == null || rt.GetComponent<Image>().raycastTarget);
        var skin = new Skin();
        int idx = 0;

        if (glow.HasValue)
        {
            float gp = glowPpm > 0 ? glowPpm : ppm;
            RectTransform g = Child(rt, "RgcGlow", true, idx++);
            float pad = 40f / gp;
            Stretch(g, -pad, -pad, -pad, -pad);
            skin.glow = Img(g.gameObject, S("rgc_chamfer_glow"), glow.Value, Image.Type.Sliced, gp);
        }
        else Remove(rt, "RgcGlow");

        RectTransform f = Child(rt, "RgcFill", true, idx++);
        Stretch(f);
        skin.fill = Img(f.gameObject, chamfer ? S("rgc_chamfer_fill") : null, fill, Image.Type.Sliced, ppm);

        if (outline.HasValue)
        {
            RectTransform o = Child(rt, "RgcOutline", true, idx++);
            Stretch(o);
            skin.outline = Img(o.gameObject, chamfer ? S(thinOutline ? "rgc_chamfer_outline_thin" : "rgc_chamfer_outline") : null, outline.Value, Image.Type.Sliced, ppm);
        }
        else Remove(rt, "RgcOutline");

        return skin;
    }

    /// <summary>Top-left accent tab + hairline, like the brand frames.</summary>
    public static void AccentTab(RectTransform rt, float x = 18f, float width = 88f)
    {
        RectTransform tab = Child(rt, "RgcAccentTab");
        Place(tab, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, 0), new Vector2(width, 3));
        Img(tab.gameObject, null, RgcTheme.AccentHover);
    }

    public static void Brackets(RectTransform rt, Color color, float inset = 8f, float size = 18f)
    {
        string[] names = { "RgcBracketTL", "RgcBracketTR", "RgcBracketBL", "RgcBracketBR" };
        Vector2[] anchors = { new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(1, 0) };
        Vector3[] scales = { new Vector3(1, 1, 1), new Vector3(-1, 1, 1), new Vector3(1, -1, 1), new Vector3(-1, -1, 1) };
        for (int i = 0; i < 4; i++)
        {
            RectTransform b = Child(rt, names[i]);
            Vector2 sign = new Vector2(i % 2 == 0 ? 1 : -1, i < 2 ? -1 : 1);
            Place(b, anchors[i], new Vector2(0, 1), sign * inset, new Vector2(size, size));
            b.localScale = scales[i];
            Img(b.gameObject, S("rgc_bracket"), color, Image.Type.Simple);
        }
    }

    public static Image Ticks(RectTransform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, float width, Color color)
    {
        RectTransform t = Child(parent, name);
        Place(t, anchor, pivot, pos, new Vector2(width, width * 14f / 72f));
        return Img(t.gameObject, S("rgc_ticks"), color, Image.Type.Simple);
    }

    /// <summary>1px divider with a short accent segment at its left end.</summary>
    public static void Divider(RectTransform parent, string name, float inset, float y, bool top = false)
    {
        RectTransform line = Child(parent, name);
        float ay = top ? 1f : 0f;
        Place(line, new Vector2(0, ay), new Vector2(1, ay), new Vector2(0.5f, ay), new Vector2(0, y), new Vector2(-inset * 2f, 1f));
        Img(line.gameObject, null, RgcTheme.Border);

        RectTransform seg = Child(line, "RgcSegment");
        Place(seg, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(48f, 2f));
        Img(seg.gameObject, null, RgcTheme.AccentHover);
    }

    // ---- Text ----------------------------------------------------------------------------------
    public enum TextRole { Display, Title, PanelTitle, Label, Body, BodySecondary, Small, Muted, Button, Value, Hint }

    public static TMP_Text Txt(TMP_Text t, TextRole role, TextAlignmentOptions align, float? size = null, Color? color = null,
        bool wrap = false, float minSize = -1f)
    {
        if (t == null) return null;
        TMP_FontAsset font = Body;
        float sz = RgcTheme.SizeBody;
        Color c = RgcTheme.TextPrimary;
        FontStyles style = FontStyles.Normal;
        float spacing = 0f;

        switch (role)
        {
            case TextRole.Display: font = Display; sz = RgcTheme.SizeDisplay; spacing = 2f; break;
            case TextRole.Title: font = Display; sz = RgcTheme.SizeTitle; spacing = 1f; break;
            case TextRole.PanelTitle: font = Display; sz = 20f; spacing = 1f; break;
            case TextRole.Label: font = Semi; sz = RgcTheme.SizeLabel; c = RgcTheme.TextSecondary; style = FontStyles.UpperCase; spacing = RgcTheme.LabelTracking; break;
            case TextRole.Hint: font = Semi; sz = 12f; c = RgcTheme.TextMuted; style = FontStyles.UpperCase; spacing = 20f; break;
            case TextRole.Body: break;
            case TextRole.BodySecondary: c = RgcTheme.TextSecondary; break;
            case TextRole.Small: sz = RgcTheme.SizeSmall; c = RgcTheme.TextSecondary; break;
            case TextRole.Muted: sz = 13f; c = RgcTheme.TextMuted; break;
            case TextRole.Button: font = Semi; sz = 15f; break;
            case TextRole.Value: font = Display; sz = 18f; break;
        }

        if (size.HasValue) sz = size.Value;
        if (color.HasValue) c = color.Value;

        t.font = font;
        t.fontSharedMaterial = font != null ? font.material : null;
        t.fontStyle = style;
        t.fontSize = sz;
        t.fontSizeMax = sz;
        t.fontSizeMin = minSize > 0 ? minSize : Mathf.Min(sz, Mathf.Max(11f, sz * 0.7f));
        t.characterSpacing = spacing;
        t.wordSpacing = 0f;
        t.lineSpacing = 0f;
        t.color = c;
        t.enableVertexGradient = false;
        t.alignment = align;
        t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        bool display = role == TextRole.Display || role == TextRole.Title || role == TextRole.PanelTitle || role == TextRole.Value;
        // Display faces have tall line metrics: never let a vertical overflow blank them out.
        t.overflowMode = wrap || display ? TextOverflowModes.Overflow : TextOverflowModes.Ellipsis;
        t.margin = Vector4.zero;
        t.raycastTarget = false;
        t.richText = true;

        LocalizedText loc = t.GetComponent<LocalizedText>();
        bool auto = minSize > 0 || (loc != null && loc.enableAutoSize);
        t.enableAutoSizing = auto;
        if (loc != null && loc.enableAutoSize) loc.autoSizeMin = t.fontSizeMin;
        return t;
    }

    public static void Chrome(TMP_Text t)
    {
        t.color = Color.white;
        t.enableVertexGradient = true;
        t.colorGradient = new VertexGradient(Color.white, Color.white, RgcTheme.Hex("A9B4C8"), RgcTheme.Hex("A9B4C8"));
    }

    public static TMP_Text NewText(RectTransform parent, string name, string text, TextRole role, TextAlignmentOptions align, float? size = null, Color? color = null, bool wrap = false)
    {
        RectTransform rt = Child(parent, name);
        TextMeshProUGUI tmp = Get<TextMeshProUGUI>(rt.gameObject);
        tmp.text = text;
        Txt(tmp, role, align, size, color, wrap);
        return tmp;
    }

    public static void Localize(TMP_Text t, string key, bool autoSize = true, float min = 11f)
    {
        LocalizedText loc = Get<LocalizedText>(t.gameObject);
        loc.localizationKey = key;
        loc.enableAutoSize = autoSize;
        loc.autoSizeMin = min;
        if (autoSize)
        {
            t.enableAutoSizing = true;
            t.fontSizeMax = t.fontSize;
            t.fontSizeMin = Mathf.Min(min, t.fontSize);
        }
        try
        {
            string value = LocalizationManager.Get(key, null);
            if (!string.IsNullOrEmpty(value)) t.text = value;
        }
        catch (System.Exception) { /* editor without language files: keep current text */ }
        EditorUtility.SetDirty(loc);
    }

    // ---- Selectables ---------------------------------------------------------------------------
    public static RgcButtonFX Fx(Selectable s, RgcButtonFX.Variant variant, Skin skin, Graphic icon = null, TMP_Text label = null)
    {
        s.transition = Selectable.Transition.None;
        Navigation nav = s.navigation;
        nav.mode = Navigation.Mode.Automatic;
        s.navigation = nav;

        RgcButtonFX fx = Get<RgcButtonFX>(s.gameObject);
        fx.variant = variant;
        fx.background = skin.fill;
        fx.outline = skin.outline;
        fx.glow = skin.glow;
        fx.icon = icon;
        fx.label = label;
        fx.pressScale = true;
        fx.Snap();
        EditorUtility.SetDirty(fx);
        return fx;
    }

    /// <summary>Standard chamfer button skin + FX for a variant.</summary>
    public static RgcButtonFX Btn(Selectable s, RgcButtonFX.Variant variant, Graphic icon = null, TMP_Text label = null, float ppm = 1.6f, bool glow = true)
    {
        StripLegacy(s.gameObject);
        RectTransform rt = (RectTransform)s.transform;
        bool hasOutline = variant != RgcButtonFX.Variant.Primary;
        Skin skin = ApplySkin(rt, RgcTheme.SurfaceRaised, hasOutline ? RgcTheme.Border : (Color?)RgcTheme.WithAlpha(RgcTheme.AccentLight, 0.45f),
            glow ? RgcTheme.WithAlpha(RgcTheme.Accent, 0f) : (Color?)null, ppm, true, 1.5f);
        s.targetGraphic = rt.GetComponent<Image>();
        return Fx(s, variant, skin, icon, label);
    }
}
