using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static RgcUiKit;

/// <summary>
/// Applies the LuciRift visual language to every screen of Ricochet Game Capture.
/// Restyles in place: hierarchy paths stay identical (so localization and retro builders keep working),
/// only layout settings, sprites, fonts, colors and "Rgc*" decoration children change. Idempotent.
/// Writes a full report of styled / skipped objects to Logs/rgc_theme_report.txt.
/// Menu: RGC -> Theme -> Apply LuciRift Theme
/// </summary>
public static class RgcThemeApplier
{
    private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
    private const string FirstLaunchScenePath = "Assets/Scenes/FirstLaunch.unity";
    private const string PanelPath = "Main Camera/CaptureCanvas/GameCapturePanel";

    private const float SidePanelWidth = 506f;
    private const float MenuHeight = 84f;
    private const float FieldHeight = 52f;

    [MenuItem("RGC/Theme/Apply LuciRift Theme")]
    public static void ApplyAll()
    {
        Styled.Clear(); Skipped.Clear(); ClearCache();
        ApplySampleScene();
        if (File.Exists(FirstLaunchScenePath)) ApplyFirstLaunchScene();
        WriteReport();
    }

    // =========================================================================================
    //  SampleScene
    // =========================================================================================
    public static void ApplySampleScene()
    {
        Scene scene = EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);
        Transform root = FindRootPath(scene, PanelPath);
        if (root == null) { Debug.LogError("[RGC Theme] GameCapturePanel not found"); return; }

        Camera cam = Object.FindAnyObjectByType<Camera>(FindObjectsInactive.Include);
        if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = RgcTheme.BgVoid; }

        StripLegacyDeep(root.gameObject);

        StyleNoSignal(root.parent);
        StyleSidePanel(Find(root, "MainSettingsLeft/NormalSettings"));
        StyleCardPanel(Find(root, "CaptureCardSettings/SettingsScreen"), false);
        StyleCardPanel(Find(root, "CaptureCardSettings/SettingsRetro"), true);
        StyleAdjustPopup(Find(root, "GroundSettings"), "ColorSettings", "ColorGroup", 256f);
        StyleAdjustPopup(Find(root, "GroundSettings"), "AudioSettings", "BottomGroup", 288f);
        StyleModals(Find(root, "MiddleSettingsPopups"));
        StyleHud(Find(root, "Info"));
        StyleTemplateMenu(Find(root, "DropDownTemplate"));
        EnsureFocusRing(scene);

        SweepAndReport(root);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[RGC Theme] SampleScene themed.");
    }

    // ---- No signal ------------------------------------------------------------------------------
    private static void StyleNoSignal(Transform canvas)
    {
        Transform ns = canvas.Find("NoCapureCardConnectedImage");
        if (ns == null) { Skipped.Add("NoCapureCardConnectedImage (missing)"); return; }
        RawImage raw = ns.GetComponent<RawImage>();
        if (raw != null) raw.raycastTarget = false;

        // The art's glass frame spans x 540-1380, y 330-670 (of 1920x1080): center it there.
        RectTransform box = Child(ns, "RgcNoSignal");
        Place(box, new Vector2(0.5f, 1f - 500f / 1080f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(840f, 340f));

        RectTransform halo = Child(box, "RgcLogoHalo");
        Place(halo, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(150f, 0f), new Vector2(300f, 300f));
        Img(halo.gameObject, S("rgc_soft_dot"), RgcTheme.WithAlpha(RgcTheme.Accent, 0.55f), Image.Type.Simple);
        RgcPulse hp = Get<RgcPulse>(halo.gameObject);
        hp.target = halo.GetComponent<Image>(); hp.minAlpha = 0.3f; hp.maxAlpha = 0.65f; hp.period = 3.2f; hp.scale = true; hp.scaleAmount = 0.06f;

        RectTransform logo = Child(box, "RgcLogo");
        Place(logo, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(150f, 0f), new Vector2(140f, 140f));
        Icon(logo.gameObject, Color.white, LogoSprite);

        TMP_Text title = NewText(box, "RgcTitle", "NO SIGNAL", TextRole.Display, TextAlignmentOptions.MidlineLeft, 64f);
        Place(title.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(258f, 30f), new Vector2(560f, 80f));
        title.fontStyle = FontStyles.UpperCase;
        title.characterSpacing = 4f;
        Chrome(title);
        if (DisplayGlow != null) title.fontSharedMaterial = DisplayGlow;
        Localize(title, "nosignal.title", true, 40f);

        TMP_Text hint = NewText(box, "RgcHint", "Connect a capture card", TextRole.Label, TextAlignmentOptions.MidlineLeft, 15f, RgcTheme.AccentLight);
        hint.characterSpacing = 14f;
        Place(hint.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(262f, -26f), new Vector2(560f, 24f));
        Localize(hint, "nosignal.hint", true, 11f);

        RectTransform dot = Child(box, "RgcStatusDot");
        Place(dot, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(268f, -66f), new Vector2(12f, 12f));
        Img(dot.gameObject, S("rgc_diamond"), RgcTheme.AccentHover, Image.Type.Simple);
        RgcPulse dp = Get<RgcPulse>(dot.gameObject);
        dp.target = dot.GetComponent<Image>(); dp.minAlpha = 0.25f; dp.maxAlpha = 1f; dp.period = 1.6f;

        TMP_Text status = NewText(box, "RgcStatus", "Waiting for video input", TextRole.Hint, TextAlignmentOptions.MidlineLeft, 13f, RgcTheme.TextSecondary);
        status.characterSpacing = 16f;
        Place(status.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(284f, -66f), new Vector2(520f, 22f));
        Localize(status, "nosignal.status", true, 11f);

        Log(ns, "no-signal overlay");
    }

    // ---- Left side panel ------------------------------------------------------------------------
    private static void StyleSidePanel(Transform panel)
    {
        if (panel == null) { Skipped.Add("NormalSettings (missing)"); return; }
        var rt = (RectTransform)panel;
        rt.sizeDelta = new Vector2(SidePanelWidth, rt.sizeDelta.y);
        PanelChrome(rt, edgeOnRight: true);
        VLayout(panel.gameObject, 0, 0, 0, 0, 0, TextAnchor.UpperCenter);

        // Brand header
        RectTransform header = Child(panel, "RgcBrandHeader", false);
        LE(header, -1, 132, -1, 0, -1, 132);
        Transform firstContent = panel.Find("TopLayout");
        if (firstContent != null) header.SetSiblingIndex(firstContent.GetSiblingIndex());
        BrandHeader(header);

        // Window tools: Mute / Screen size / Close
        Transform top = panel.Find("TopLayout");
        if (top != null)
        {
            HitArea(top.gameObject, false);
            LE(top, -1, 112, -1, 0, -1, 112);
            HLayout(top.gameObject, 24, 24, 4, 24, 10, TextAnchor.MiddleCenter, true, true);
            Tile(top.Find("MuteButton"), RgcButtonFX.Variant.Tile);
            Tile(top.Find("FullScreenButton"), RgcButtonFX.Variant.Tile);
            Tile(top.Find("CloseButton"), RgcButtonFX.Variant.DangerTile);
            Log(top, "tool tiles row");
        }

        // Sources + quick actions
        Transform mid = panel.Find("2Layout");
        if (mid != null)
        {
            HitArea(mid.gameObject, false);
            LE(mid, -1, -1, -1, 1);
            VLayout(mid.gameObject, 24, 24, 18, 16, 14, TextAnchor.UpperCenter);

            RectTransform secSources = Section(mid, "RgcSectionSources", "main.section_sources", "Sources");
            secSources.SetSiblingIndex(0);
            foreach (string m in new[] { "CaptureCardsMenu", "AudioCardsMenu", "AudioOutputCardsMenu" }) MenuRow(mid.Find(m));

            RectTransform secActions = Section(mid, "RgcSectionActions", "main.section_actions", "Quick Actions");
            Transform actions = mid.Find("OpenCaptureCardSettings");
            if (actions != null)
            {
                secActions.SetSiblingIndex(actions.GetSiblingIndex());
                LE(actions, -1, FieldHeight, -1, 0, -1, FieldHeight);
                HitArea(actions.gameObject, false).enabled = false;
                HLayout(actions.gameObject, 0, 0, 0, 0, 12, TextAnchor.MiddleCenter, true, true);
                Transform spacer = actions.Find("spacer");
                if (spacer != null) { spacer.gameObject.SetActive(false); Skip(spacer, "spacer hidden"); }
                WideButton(actions.Find("ScreenshotButton"), RgcButtonFX.Variant.Secondary, false);
                WideButton(actions.Find("OpenCaptureCardSettingsButton"), RgcButtonFX.Variant.Primary, true);
                Log(actions, "quick actions row");
            }
        }

        // Audio row: Volume down / Sync / Volume up
        Transform bottom = panel.Find("4Layout");
        if (bottom != null)
        {
            HitArea(bottom.gameObject, false);
            LE(bottom, -1, 150, -1, 0, -1, 150);
            HLayout(bottom.gameObject, 24, 24, 38, 24, 10, TextAnchor.MiddleCenter, true, true);
            RectTransform label = SectionLabelAbsolute(bottom, "main.section_audio", "Audio");
            Place(label, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(-48, 20));
            Divider((RectTransform)bottom, "RgcDivider", 24, 0, true);
            Tile(bottom.Find("VolDownButton"), RgcButtonFX.Variant.Tile);
            Tile(bottom.Find("SoundSyncButton"), RgcButtonFX.Variant.Tile);
            Tile(bottom.Find("VolUpButton"), RgcButtonFX.Variant.Tile);
            Log(bottom, "audio tiles row");
        }

        RgcPanelFX fx = Get<RgcPanelFX>(panel.gameObject);
        fx.popOnEnable = false; fx.isModal = false;
        Log(panel, "side panel");
    }

    private static void BrandHeader(RectTransform header)
    {
        RectTransform halo = Child(header, "RgcLogoHalo");
        Place(halo, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(62f, 2f), new Vector2(150f, 150f));
        Img(halo.gameObject, S("rgc_soft_dot"), RgcTheme.WithAlpha(RgcTheme.Accent, 0.45f), Image.Type.Simple);

        RectTransform logo = Child(header, "RgcLogo");
        Place(logo, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(62f, 2f), new Vector2(68f, 68f));
        Icon(logo.gameObject, Color.white, LogoSprite);

        TMP_Text title = NewText(header, "RgcTitle", "RICOCHET", TextRole.Display, TextAlignmentOptions.MidlineLeft, 32f);
        Place(title.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(112f, 14f), new Vector2(300f, 38f));
        title.characterSpacing = 6f;
        Chrome(title);

        TMP_Text sub = NewText(header, "RgcSubtitle", "GAME CAPTURE", TextRole.Label, TextAlignmentOptions.MidlineLeft, 13f, RgcTheme.AccentLight);
        sub.characterSpacing = 46f;
        Place(sub.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(115f, -18f), new Vector2(320f, 18f));

        Ticks(header, "RgcTicks", new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-26f, 16f), 46f, RgcTheme.WithAlpha(RgcTheme.AccentHover, 0.75f));
        Divider(header, "RgcDivider", 24, 0);
        Log(header, "brand header");
    }

    /// <summary>Panel surface: glassy navy fill, scanlines, top sheen and a glowing accent edge.</summary>
    private static void PanelChrome(RectTransform rt, bool edgeOnRight)
    {
        StripLegacy(rt.gameObject);
        ApplySkin(rt, RgcTheme.Surface, null, null, 1f, true, -1f, false);

        RectTransform scan = Child(rt, "RgcScan", true, 1);
        Stretch(scan);
        Img(scan.gameObject, S("rgc_scanline"), RgcTheme.WithAlpha(Color.white, 0.022f), Image.Type.Tiled, 1f);

        RectTransform sheen = Child(rt, "RgcSheen", true, 2);
        Place(sheen, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 260));
        Img(sheen.gameObject, S("rgc_vgradient"), RgcTheme.WithAlpha(RgcTheme.AccentHover, 0.08f), Image.Type.Simple);

        float ex = edgeOnRight ? 1f : 0f;
        RectTransform edge = Child(rt, "RgcEdge", true, 3);
        Place(edge, new Vector2(ex, 0), new Vector2(ex, 1), new Vector2(edgeOnRight ? 1f : 0f, 0.5f), Vector2.zero, new Vector2(2, 0));
        Img(edge.gameObject, S("rgc_vgradient"), RgcTheme.WithAlpha(RgcTheme.AccentHover, 0.9f), Image.Type.Simple);

        RectTransform eg = Child(rt, "RgcEdgeGlow", true, 4);
        Place(eg, new Vector2(ex, 0), new Vector2(ex, 1), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(36, 0));
        eg.localScale = new Vector3(edgeOnRight ? 1f : -1f, 1f, 1f);
        Img(eg.gameObject, S("rgc_hgradient"), RgcTheme.WithAlpha(RgcTheme.Accent, 0.16f), Image.Type.Simple);
    }

    // ---- Card settings / retro panel -----------------------------------------------------------
    private static void StyleCardPanel(Transform panel, bool retro)
    {
        if (panel == null) { Skipped.Add(retro ? "SettingsRetro (missing - run Retro builder first)" : "SettingsScreen (missing)"); return; }
        var rt = (RectTransform)panel;
        PanelChrome(rt, edgeOnRight: false);
        VLayout(panel.gameObject, 0, 0, 0, 0, 0, TextAnchor.UpperCenter);

        Transform top = panel.Find("TopLayout");
        if (top != null)
        {
            var trt = (RectTransform)top;
            HitArea(top.gameObject, false);
            LE(top, -1, 124, -1, 0, -1, 124);
            DisableLayout(top.gameObject);

            TMP_Text title = NewText(trt, "RgcTitle", retro ? "Retro Settings" : "Card Settings", TextRole.Title, TextAlignmentOptions.MidlineLeft, 26f);
            Place(title.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(28f, 14f), new Vector2(250f, 34f));
            Chrome(title);
            Localize(title, retro ? "settings.retro_settings" : "main.card_settings", true, 16f);

            TMP_Text sub = NewText(trt, "RgcSubtitle", retro ? "Retro Consoles" : "Signal & Output", TextRole.Hint, TextAlignmentOptions.MidlineLeft, 12f, RgcTheme.AccentLight);
            sub.characterSpacing = 24f;
            Place(sub.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(30f, -16f), new Vector2(250f, 18f));
            Localize(sub, retro ? "retro.subtitle" : "settings.subtitle", true, 10f);

            Ticks(trt, "RgcTicks", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24f, -14f), 40f, RgcTheme.WithAlpha(RgcTheme.AccentHover, 0.6f));
            Divider(trt, "RgcDivider", 24, 0);

            Transform chip = top.Find(retro ? "BackButton" : "RetroSupportButton");
            if (chip != null)
            {
                var crt = (RectTransform)chip;
                Place(crt, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-24f, -6f), new Vector2(196f, 46f));
                WideButton(chip, RgcButtonFX.Variant.Chip, false);
            }
            Log(top, "panel header");
        }

        Transform mid = panel.Find("2Layout");
        if (mid != null)
        {
            HitArea(mid.gameObject, false);
            LE(mid, -1, -1, -1, 1);
            VLayout(mid.gameObject, 24, 24, 20, 16, 18, TextAnchor.UpperCenter);
            foreach (Transform c in mid)
            {
                if (c.name.StartsWith("Rgc")) continue;
                if (c.name.EndsWith("Menu")) MenuRow(c);
                else Skip(c, "not a menu row");
            }
        }

        Transform bottom = panel.Find("BottomLayout");
        if (bottom != null)
        {
            HitArea(bottom.gameObject, false);
            LE(bottom, -1, 116, -1, 0, -1, 116);
            HLayout(bottom.gameObject, 24, 24, 40, 24, 12, TextAnchor.MiddleCenter, true, true);
            RectTransform label = SectionLabelAbsolute(bottom, retro ? "retro.section_packs" : "settings.section_adjust", retro ? "Retro Packs" : "Adjustments");
            Place(label, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(-48, 20));
            Divider((RectTransform)bottom, "RgcDivider", 24, 0, true);
            foreach (Transform c in bottom)
            {
                if (c.name.StartsWith("Rgc")) continue;
                if (c.name.StartsWith("spacer")) { c.gameObject.SetActive(false); Skip(c, "spacer hidden"); continue; }
                if (c.Find("Button") != null) WideButton(c, RgcButtonFX.Variant.Secondary, false);
                else Skip(c, "no button");
            }
        }

        if (!retro)
        {
            RgcPanelFX fx = Get<RgcPanelFX>(panel.gameObject);
            fx.popOnEnable = false;
        }
        else
        {
            RgcPanelFX fx = Get<RgcPanelFX>(panel.gameObject);
            fx.popOnEnable = true;
        }
        Log(panel, retro ? "retro panel" : "card settings panel");
    }

    // ---- Shared rows / controls -----------------------------------------------------------------
    private static RectTransform Section(Transform parent, string name, string key, string fallback)
    {
        RectTransform sec = Child(parent, name, false);
        LE(sec, -1, 18, -1, 0, -1, 18);
        Ticks(sec, "RgcTicks", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0), 26f, RgcTheme.WithAlpha(RgcTheme.AccentHover, 0.8f));
        TMP_Text t = NewText(sec, "RgcLabel", fallback, TextRole.Hint, TextAlignmentOptions.MidlineLeft, 12f);
        Place(t.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0.5f), new Vector2(34, 0), new Vector2(-34, 0));
        Localize(t, key, true, 10f);
        RectTransform line = Child(sec, "RgcLine");
        Place(line, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(200, 0), new Vector2(-200, 1));
        Img(line.gameObject, null, RgcTheme.Border);
        Log(sec, "section label");
        return sec;
    }

    private static RectTransform SectionLabelAbsolute(Transform parent, string key, string fallback)
    {
        RectTransform sec = Child(parent, "RgcSection");
        Ticks(sec, "RgcTicks", new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, 26f, RgcTheme.WithAlpha(RgcTheme.AccentHover, 0.8f));
        TMP_Text t = NewText(sec, "RgcLabel", fallback, TextRole.Hint, TextAlignmentOptions.MidlineLeft, 12f);
        Place(t.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0.5f), new Vector2(34, 0), new Vector2(-34, 0));
        Localize(t, key, true, 10f);
        return sec;
    }

    /// <summary>Menu row: uppercase label + icon above a full-width dropdown field. Paths unchanged.</summary>
    public static void MenuRow(Transform menu)
    {
        if (menu == null) return;
        VLayout(menu.gameObject, 0, 0, 0, 0, 0, TextAnchor.UpperCenter, true);
        LE(menu, -1, MenuHeight, -1, 0, -1, MenuHeight);

        Transform tl = menu.Find("TextLayout");
        if (tl == null) { Skip(menu, "no TextLayout"); return; }
        DisableLayout(tl.gameObject);

        Transform dd = tl.Find("Dropdown");
        if (dd != null)
        {
            Place((RectTransform)dd, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, FieldHeight));
            StyleDropdown(dd.GetComponent<TMP_Dropdown>());
        }

        Transform icon = tl.Find("Icon");
        if (icon != null)
        {
            Place((RectTransform)icon, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(0, FieldHeight + 10f), new Vector2(18, 18));
            DisableLayout(icon.gameObject);
            Image bg = icon.GetComponent<Image>();
            if (bg != null) bg.enabled = false;
            Transform logo = icon.Find("Logo");
            if (logo != null)
            {
                Stretch((RectTransform)logo);
                Icon(logo.gameObject, RgcTheme.AccentHover);
                Transform info = logo.Find("InfoText (TMP)");
                if (info != null)
                {
                    Place((RectTransform)info, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(28, 0), new Vector2(400, 20));
                    TMP_Text t = info.GetComponent<TMP_Text>();
                    Txt(t, TextRole.Label, TextAlignmentOptions.MidlineLeft, 13f, null, false, 10f);
                    t.text = t.text.Replace("\n", " ").Replace("  ", " ").Trim();
                }
            }
        }
        Log(menu, "menu row");
    }

    public static void StyleDropdown(TMP_Dropdown dd)
    {
        if (dd == null) return;
        StripLegacyDeep(dd.gameObject);
        var rt = (RectTransform)dd.transform;

        Skin skin = ApplySkin(rt, RgcTheme.SurfaceField, RgcTheme.Border, RgcTheme.WithAlpha(RgcTheme.Accent, 0f), 2f, true, 2f);
        dd.targetGraphic = rt.GetComponent<Image>();

        Image arrow = null;
        Transform arrowT = dd.transform.Find("Arrow");
        if (arrowT != null)
        {
            Place((RectTransform)arrowT, new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-24, 0), new Vector2(18, 18));
            arrow = Icon(arrowT.gameObject, RgcTheme.AccentHover, S("rgc_icon_chevron_down"));
        }

        if (dd.captionText != null)
        {
            Stretch(dd.captionText.rectTransform, 16, 0, 46, 0);
            Txt(dd.captionText, TextRole.Body, TextAlignmentOptions.MidlineLeft, 15f);
        }

        Fx(dd, RgcButtonFX.Variant.Field, skin, arrow, dd.captionText);

        RectTransform template = dd.template;
        if (template != null)
        {
            Place(template, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(0, 236));
            ApplySkin(template, RgcTheme.SurfaceRaised, RgcTheme.BorderStrong, new Color(0, 0, 0, 0.6f), 2f, true, 1.2f);
            AccentTab(template, 14f, 56f);
            ScrollRect sr = template.GetComponent<ScrollRect>();
            if (sr != null) { sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 32f; }

            Transform vp = template.Find("Viewport");
            if (vp != null)
            {
                Stretch((RectTransform)vp, 6, 6, 16, 8);
                Image vi = vp.GetComponent<Image>();
                if (vi != null) { vi.sprite = null; vi.color = Color.white; vi.type = Image.Type.Simple; }
                Mask m = vp.GetComponent<Mask>();
                if (m != null) m.showMaskGraphic = false;

                Transform content = vp.Find("Content");
                if (content != null)
                {
                    Place((RectTransform)content, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 44));
                    Transform item = content.Find("Item");
                    if (item != null) StyleDropdownItem(item);
                }
            }

            Transform sb = template.Find("Scrollbar");
            if (sb != null)
            {
                Place((RectTransform)sb, new Vector2(1, 0), new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-6, 0), new Vector2(5, -16));
                Img(sb.gameObject, S("rgc_track"), RgcTheme.WithAlpha(RgcTheme.Border, 0.8f), Image.Type.Sliced, 2f, true);
                Transform area = sb.Find("Sliding Area");
                if (area != null) Stretch((RectTransform)area);
                Transform handle = area != null ? area.Find("Handle") : null;
                if (handle != null)
                {
                    Stretch((RectTransform)handle);
                    Img(handle.gameObject, S("rgc_track"), RgcTheme.WithAlpha(RgcTheme.AccentHover, 0.85f), Image.Type.Sliced, 2f, true);
                }
                Scrollbar bar = sb.GetComponent<Scrollbar>();
                if (bar != null)
                {
                    bar.transition = Selectable.Transition.ColorTint;
                    ColorBlock cb = bar.colors;
                    cb.normalColor = Color.white; cb.highlightedColor = Color.white; cb.selectedColor = Color.white;
                    cb.pressedColor = new Color(0.8f, 0.85f, 1f, 1f); cb.disabledColor = new Color(1, 1, 1, 0.3f);
                    cb.fadeDuration = 0.1f; bar.colors = cb;
                }
            }
        }

        if (dd.itemText != null) Txt(dd.itemText, TextRole.Body, TextAlignmentOptions.MidlineLeft, 15f);
        Log(dd.transform, "dropdown field + list");
    }

    private static void StyleDropdownItem(Transform item)
    {
        Place((RectTransform)item, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0, 44));
        Toggle tog = item.GetComponent<Toggle>();
        Transform bg = item.Find("Item Background");
        if (bg != null)
        {
            Stretch((RectTransform)bg, 2, 2, 2, 2);
            Image bi = Img(bg.gameObject, S("rgc_chamfer_fill"), Color.white, Image.Type.Sliced, 3f, true);
            if (tog != null) tog.targetGraphic = bi;
        }
        if (tog != null)
        {
            tog.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = tog.colors;
            cb.normalColor = RgcTheme.WithAlpha(RgcTheme.Accent, 0f);
            cb.highlightedColor = RgcTheme.WithAlpha(RgcTheme.Accent, 0.24f);
            cb.selectedColor = RgcTheme.WithAlpha(RgcTheme.Accent, 0.24f);
            cb.pressedColor = RgcTheme.WithAlpha(RgcTheme.Accent, 0.4f);
            cb.disabledColor = RgcTheme.WithAlpha(Color.white, 0f);
            cb.colorMultiplier = 1f; cb.fadeDuration = 0.1f;
            tog.colors = cb;
        }
        Transform check = item.Find("Item Checkmark");
        if (check != null)
        {
            Place((RectTransform)check, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(18, 0), new Vector2(10, 10));
            Icon(check.gameObject, RgcTheme.AccentHover, S("rgc_diamond"));
        }
        Transform label = item.Find("Item Label");
        if (label != null)
        {
            Stretch((RectTransform)label, 34, 0, 10, 0);
            Txt(label.GetComponent<TMP_Text>(), TextRole.Body, TextAlignmentOptions.MidlineLeft, 15f);
        }
    }

    /// <summary>Square tile: icon on top, label at the bottom, the whole tile is the hit target.</summary>
    private static void Tile(Transform container, RgcButtonFX.Variant variant)
    {
        if (container == null) return;
        DisableLayout(container.gameObject);
        Transform b = container.Find("Button");
        if (b == null) { Skip(container, "tile without Button"); return; }
        DisableLayout(b.gameObject);
        Stretch((RectTransform)b);

        Image icon = null;
        Transform logo = b.Find("logo");
        if (logo != null)
        {
            Place((RectTransform)logo, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(28, 28));
            icon = Icon(logo.gameObject, RgcTheme.AccentHover);
        }

        TMP_Text label = container.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.transform.parent == container);
        if (label != null)
        {
            Place(label.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(-12, 22));
            Txt(label, TextRole.Button, TextAlignmentOptions.Center, 13f, RgcTheme.TextSecondary, false, 10f);
            label.text = label.text.Replace("\n", " ");
            label.transform.SetAsLastSibling();
        }
        Btn(b.GetComponent<Selectable>(), variant, icon, label, 1.6f);
        Log(container, "tile " + variant);
    }

    /// <summary>Wide button: icon left, label, optional trailing chevron. Whole rect is the hit target.</summary>
    private static void WideButton(Transform container, RgcButtonFX.Variant variant, bool chevron)
    {
        if (container == null) return;
        DisableLayout(container.gameObject);
        Transform b = container.Find("Button");
        if (b == null) { Skip(container, "wide button without Button"); return; }
        DisableLayout(b.gameObject);
        Stretch((RectTransform)b);

        Image icon = null;
        Transform logo = b.Find("logo");
        if (logo != null)
        {
            Place((RectTransform)logo, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(26, 0), new Vector2(22, 22));
            icon = Icon(logo.gameObject, RgcTheme.AccentHover);
        }

        if (chevron)
        {
            RectTransform ch = Child(b, "RgcChevron");
            Place(ch, new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-20, 0), new Vector2(16, 16));
            Icon(ch.gameObject, RgcTheme.WithAlpha(Color.white, 0.85f), S("rgc_icon_chevron_right"));
        }
        else Remove(b, "RgcChevron");

        TMP_Text label = container.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.transform.parent == container);
        if (label != null)
        {
            Stretch(label.rectTransform, 46, 0, chevron ? 34 : 12, 0);
            Txt(label, TextRole.Button, TextAlignmentOptions.MidlineLeft, 15f, null, false, 11f);
            label.text = label.text.Replace("\n", " ");
            label.transform.SetAsLastSibling();
        }
        Btn(b.GetComponent<Selectable>(), variant, icon, label, 1.6f);
        Log(container, "wide button " + variant);
    }

    // ---- Adjustment popups (video / audio) ------------------------------------------------------
    private static void StyleAdjustPopup(Transform ground, string panelName, string groupName, float height)
    {
        if (ground == null) return;
        Transform panel = ground.Find(panelName);
        if (panel == null) { Skipped.Add(panelName + " (missing)"); return; }
        var rt = (RectTransform)panel;

        // Bottom-anchored card that rises 24px above the window edge.
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(760f, height);
        Transform end = ground.Find("EndAnimationPoint"), start = ground.Find("StartAnimationPoint");
        float groundY = ((RectTransform)ground).anchoredPosition.y;
        if (end != null) ((RectTransform)end).anchoredPosition = new Vector2(0, -groundY + 24f);
        if (start != null) ((RectTransform)start).anchoredPosition = new Vector2(0, -groundY - height - 60f);
        rt.anchoredPosition = new Vector2(0, -groundY + 24f);

        PopupFrame(rt);
        VLayout(panel.gameObject, 0, 0, 0, 14, 4, TextAnchor.UpperCenter);
        PopupTopBar(panel.Find("TopBar"));

        Transform group = panel.Find(groupName);
        if (group != null)
        {
            HitArea(group.gameObject, false).enabled = false;
            LE(group, -1, -1, -1, 1);
            VLayout(group.gameObject, 22, 22, 8, 4, 6, TextAnchor.UpperCenter);
            foreach (Transform row in group)
            {
                if (row.name.StartsWith("Rgc")) continue;
                if (row.Find("SliderParent") != null) SliderRow(row);
                else if (row.name == "AudioIssueText") WarningCallout(row);
                else if (!row.gameObject.activeSelf) PlaceholderRow(row);
                else Skip(row, "unknown row");
            }
        }

        panel.gameObject.SetActive(false); // AudioSettings used to start visible over the capture
        RgcPanelFX fx = Get<RgcPanelFX>(panel.gameObject);
        fx.popOnEnable = false;
        Log(panel, "adjustment popup");
    }

    private static void PopupFrame(RectTransform rt)
    {
        StripLegacy(rt.gameObject);
        ApplySkin(rt, RgcTheme.WithAlpha(RgcTheme.SurfaceSolid, 0.97f), RgcTheme.BorderStrong, RgcTheme.WithAlpha(RgcTheme.Accent, 0.22f), 1f, true, 1f);
        AccentTab(rt, 20f, 96f);
        Brackets(rt, RgcTheme.WithAlpha(RgcTheme.AccentHover, 0.55f), -10f, 16f);
    }

    private static void PopupTopBar(Transform bar)
    {
        if (bar == null) return;
        StripLegacy(bar.gameObject);
        HitArea(bar.gameObject, false).enabled = false;
        LE(bar, -1, 62, -1, 0, -1, 62);
        HLayout(bar.gameObject, 22, 14, 2, 0, 12, TextAnchor.MiddleLeft);

        foreach (Transform c in bar)
        {
            if (c.name.StartsWith("Rgc")) continue;
            Selectable sel = c.GetComponent<Selectable>();
            TMP_Text txt = c.GetComponent<TMP_Text>();
            if (sel != null)
            {
                LE(c, 40, 40, -1, -1, 40, 40);
                DisableLayout(c.gameObject);
                Transform logo = c.Find("logo");
                Image icon = null;
                if (logo != null)
                {
                    Stretch((RectTransform)logo, 11, 11, 11, 11);
                    icon = Icon(logo.gameObject, RgcTheme.TextSecondary, S("rgc_icon_close"));
                }
                Btn(sel, RgcButtonFX.Variant.Danger, icon, null, 2f, false);
                Log(c, "close button");
            }
            else if (txt != null)
            {
                LE(c, -1, 32, 1);
                Txt(txt, TextRole.PanelTitle, TextAlignmentOptions.MidlineLeft, 20f, null, false, 14f);
                Log(c, "popup title");
            }
            else if (c.GetComponent<Image>() != null)
            {
                LE(c, 22, 22, -1, -1, 22, 22);
                Icon(c.gameObject, RgcTheme.AccentHover);
                Log(c, "popup icon");
            }
        }
        Divider((RectTransform)bar, "RgcDivider", 22, 0);
    }

    private static void SliderRow(Transform row)
    {
        LE(row, -1, 46, -1, 0, -1, 46);
        HLayout(row.gameObject, 0, 0, 0, 0, 12, TextAnchor.MiddleLeft);

        Transform ui = row.Find("UiObject");
        if (ui != null)
        {
            StripLegacy(ui.gameObject);
            HitArea(ui.gameObject, false).enabled = false;
            LE(ui, 160, 36, 0, -1, 160, 36);
            HLayout(ui.gameObject, 0, 0, 0, 0, 10, TextAnchor.MiddleLeft);
            Transform ic = ui.Find("Icon");
            if (ic != null) { LE(ic, 20, 20, -1, -1, 20, 20); Icon(ic.gameObject, RgcTheme.AccentHover); }
            Transform tx = ui.Find("Text");
            if (tx != null) { LE(tx, -1, 28, 1); Txt(tx.GetComponent<TMP_Text>(), TextRole.Body, TextAlignmentOptions.MidlineLeft, 15f, RgcTheme.TextSecondary, false, 11f); }
        }

        Transform input = row.Find("InputField (TMP)");
        if (input != null)
        {
            LE(input, 66, 36, 0, -1, 66, 36);
            TMP_InputField field = input.GetComponent<TMP_InputField>();
            Skin skin = ApplySkin((RectTransform)input, RgcTheme.SurfaceField, RgcTheme.Border, null, 2.5f);
            if (field != null)
            {
                field.targetGraphic = input.GetComponent<Image>();
                field.caretColor = RgcTheme.AccentLight;
                field.customCaretColor = true;
                field.selectionColor = RgcTheme.WithAlpha(RgcTheme.Accent, 0.45f);
                Fx(field, RgcButtonFX.Variant.Field, skin, null, null);
            }
            Transform area = input.Find("Text Area");
            if (area != null)
            {
                Stretch((RectTransform)area, 6, 2, 6, 2);
                Transform ph = area.Find("Placeholder");
                if (ph != null) { TMP_Text p = ph.GetComponent<TMP_Text>(); Txt(p, TextRole.Muted, TextAlignmentOptions.Center, 14f); p.text = "-"; }
                Transform tx = area.Find("Text");
                if (tx != null) Txt(tx.GetComponent<TMP_Text>(), TextRole.Body, TextAlignmentOptions.Center, 15f);
            }
        }

        Transform sp = row.Find("SliderParent");
        if (sp != null)
        {
            LE(sp, -1, 36, 1);
            HLayout(sp.gameObject, 0, 0, 0, 0, 10, TextAnchor.MiddleLeft);
            Transform min = sp.Find("MinText"), max = sp.Find("MaxText");
            if (min != null) { LE(min, 30, 20, -1, -1, 30, -1); Txt(min.GetComponent<TMP_Text>(), TextRole.Muted, TextAlignmentOptions.MidlineRight, 13f); }
            if (max != null) { LE(max, 30, 20, -1, -1, 30, -1); Txt(max.GetComponent<TMP_Text>(), TextRole.Muted, TextAlignmentOptions.MidlineLeft, 13f); }
            Transform slider = sp.Find("Slider");
            if (slider != null) { LE(slider, -1, 28, 1); StyleSlider(slider.GetComponent<Slider>()); }
        }

        // Reset: icon button with the "Reset" label laid over its right side (label stays a sibling).
        Transform reset = row.Find("Button");
        Transform resetLabel = row.Find("Text (TMP)");
        if (reset != null)
        {
            LE(reset, 132, 36, 0, -1, 132, 36);
            DisableLayout(reset.gameObject);
            Transform ic = reset.Find("Image");
            Image icon = null;
            if (ic != null)
            {
                Place((RectTransform)ic, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(18, 0), new Vector2(16, 16));
                icon = Icon(ic.gameObject, RgcTheme.TextSecondary);
            }
            TMP_Text lbl = null;
            if (resetLabel != null)
            {
                Get<LayoutElement>(resetLabel.gameObject).ignoreLayout = true;
                Place((RectTransform)resetLabel, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-8, 0), new Vector2(92, 30));
                lbl = Txt(resetLabel.GetComponent<TMP_Text>(), TextRole.Button, TextAlignmentOptions.MidlineLeft, 14f, RgcTheme.TextSecondary, false, 10f);
            }
            Btn(reset.GetComponent<Selectable>(), RgcButtonFX.Variant.Ghost, icon, lbl, 2.5f, false);
        }
        Log(row, "slider row");
    }

    /// <summary>Hidden spare button rows: styled anyway so enabling them later stays on-brand.</summary>
    private static void PlaceholderRow(Transform row)
    {
        LE(row, -1, 44, -1, 0, -1, 44);
        HLayout(row.gameObject, 0, 0, 0, 0, 10, TextAnchor.MiddleLeft, true, true);
        foreach (Button b in row.GetComponentsInChildren<Button>(true))
        {
            StripLegacy(b.gameObject);
            TMP_Text lbl = b.GetComponentInChildren<TMP_Text>(true);
            if (lbl != null)
            {
                Stretch(lbl.rectTransform, 12, 0, 12, 0);
                Txt(lbl, TextRole.Button, TextAlignmentOptions.Center, 14f, null, false, 10f);
            }
            Btn(b, RgcButtonFX.Variant.Secondary, null, lbl, 2f);
        }
        Log(row, "spare button row (hidden)");
    }

    public static void StyleSlider(Slider s)
    {
        if (s == null) return;
        StripLegacyDeep(s.gameObject);
        s.transition = Selectable.Transition.ColorTint;
        ColorBlock cb = s.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(0.92f, 0.96f, 1f, 1f);
        cb.selectedColor = new Color(0.92f, 0.96f, 1f, 1f);
        cb.pressedColor = new Color(0.78f, 0.86f, 1f, 1f);
        cb.disabledColor = new Color(1, 1, 1, 0.35f);
        cb.fadeDuration = 0.12f;
        s.colors = cb;
        Navigation nav = s.navigation; nav.mode = Navigation.Mode.Automatic; s.navigation = nav;

        Transform bg = s.transform.Find("Background");
        if (bg != null)
        {
            Place((RectTransform)bg, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0, 6));
            Img(bg.gameObject, S("rgc_track"), RgcTheme.Hex("1A2A4A"), Image.Type.Sliced, 2f);
        }
        Transform fillArea = s.transform.Find("Fill Area");
        if (fillArea != null)
        {
            var fa = (RectTransform)fillArea;
            fa.anchorMin = new Vector2(0, 0.5f); fa.anchorMax = new Vector2(1, 0.5f); fa.pivot = new Vector2(0.5f, 0.5f);
            fa.offsetMin = new Vector2(10, -3); fa.offsetMax = new Vector2(-10, 3);
            Transform fill = fillArea.Find("Fill");
            if (fill != null)
            {
                var f = (RectTransform)fill;
                f.offsetMin = new Vector2(-10, 0); f.offsetMax = new Vector2(0, 0);
                Img(fill.gameObject, S("rgc_fill_gradient"), Color.white, Image.Type.Simple);
            }
        }
        Transform area = s.transform.Find("Handle Slide Area");
        if (area != null)
        {
            var ha = (RectTransform)area;
            ha.anchorMin = Vector2.zero; ha.anchorMax = Vector2.one; ha.offsetMin = new Vector2(10, 0); ha.offsetMax = new Vector2(-10, 0);
            Transform handle = area.Find("Handle");
            if (handle != null)
            {
                var h = (RectTransform)handle;
                h.sizeDelta = new Vector2(30, 0);
                Image hi = Img(handle.gameObject, S("rgc_handle"), Color.white, Image.Type.Simple, 1f, true);
                hi.preserveAspect = true;
                s.targetGraphic = hi;
            }
        }
        Log(s.transform, "slider");
    }

    private static void WarningCallout(Transform box)
    {
        StripLegacy(box.gameObject);
        LE(box, -1, 66, -1, 0, -1, 66);
        VLayout(box.gameObject, 18, 14, 8, 8, 0, TextAnchor.MiddleLeft, true);
        Img(box.gameObject, S("rgc_chamfer_fill"), RgcTheme.WithAlpha(RgcTheme.Warning, 0.08f), Image.Type.Sliced, 3f);
        RectTransform bar = Child(box, "RgcBar", true, 0);
        Place(bar, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, new Vector2(3, -10));
        Img(bar.gameObject, null, RgcTheme.Warning);
        TMP_Text t = box.GetComponentInChildren<TMP_Text>(true);
        if (t != null)
        {
            Txt(t, TextRole.Body, TextAlignmentOptions.MidlineLeft, 13f, RgcTheme.WarningText, true, 11f);
            t.enableAutoSizing = true;
            LocalizedText loc = t.GetComponent<LocalizedText>();
            if (loc != null) loc.enableAutoSize = true;
        }
        Log(box, "warning callout");
    }

    // ---- Modals: update + sample rate --------------------------------------------------------------
    private static void StyleModals(Transform popups)
    {
        if (popups == null) return;
        popups.SetAsLastSibling(); // render above the side panels so the backdrop dims everything

        RectTransform backdrop = Child(popups, "RgcBackdrop", true, 0);
        Place(backdrop, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8000, 6000));
        Img(backdrop.gameObject, null, RgcTheme.Backdrop, Image.Type.Simple, 1f, true);
        backdrop.gameObject.SetActive(false);

        Transform upd = popups.Find("AutoUpdater");
        if (upd != null) StyleUpdatePopup((RectTransform)upd, backdrop.gameObject);

        Transform sr = Find(popups, "(MAIN) SampelRateSettings");
        if (sr != null)
        {
            var rt = (RectTransform)sr;
            rt.sizeDelta = new Vector2(560, 214);
            PopupFrame(rt);
            VLayout(sr.gameObject, 0, 0, 0, 22, 8, TextAnchor.UpperCenter);
            PopupTopBar(sr.Find("TopBar"));
            Transform bl = sr.Find("BottomLayer");
            if (bl != null)
            {
                LE(bl, -1, -1, -1, 1);
                VLayout(bl.gameObject, 28, 28, 14, 0, 0, TextAnchor.UpperCenter);
                Transform info = bl.Find("Information");
                if (info != null) { VLayout(info.gameObject, 0, 0, 0, 0, 0, TextAnchor.UpperCenter); MenuRow(info.Find("SampelRateMenu")); }
            }
            RgcPanelFX fx = Get<RgcPanelFX>(sr.gameObject);
            fx.popOnEnable = true; fx.isModal = true; fx.backdrop = backdrop.gameObject;
            Log(sr, "sample-rate modal");
        }
    }

    private static void StyleUpdatePopup(RectTransform rt, GameObject backdrop)
    {
        rt.sizeDelta = new Vector2(580, 356);
        rt.anchoredPosition = Vector2.zero;
        PopupFrame(rt);
        VLayout(rt.gameObject, 0, 0, 0, 22, 0, TextAnchor.UpperCenter);
        PopupTopBar(rt.Find("TopBar"));

        Transform bl = rt.Find("BottomLayer");
        if (bl != null)
        {
            LE(bl, -1, -1, -1, 1);
            VLayout(bl.gameObject, 30, 30, 20, 0, 10, TextAnchor.UpperCenter);
            Transform info = bl.Find("Information");
            if (info != null)
            {
                LE(info, -1, -1, -1, 1);
                VLayout(info.gameObject, 0, 0, 0, 0, 12, TextAnchor.UpperCenter);

                Transform ver = info.Find("newVersionNumber");
                if (ver != null)
                {
                    LE(ver, -1, 40, -1, 0, -1, 40);
                    TMP_Text v = Txt(ver.GetComponent<TMP_Text>(), TextRole.Display, TextAlignmentOptions.Center, 30f, RgcTheme.TextPrimary);
                    if (DisplayGlow != null) v.fontSharedMaterial = DisplayGlow;
                    Log(ver, "version text");
                }
                Transform body = info.Find("InfoText (TMP)");
                if (body != null)
                {
                    LE(body, -1, 46, -1, 0, -1, 46);
                    Txt(body.GetComponent<TMP_Text>(), TextRole.BodySecondary, TextAlignmentOptions.Center, 16f, null, true, 12f);
                    body.GetComponent<TMP_Text>().enableAutoSizing = true;
                }
                Transform row = info.Find("button_layout");
                if (row != null)
                {
                    LE(row, -1, 50, -1, 0, -1, 50);
                    HLayout(row.gameObject, 0, 0, 0, 0, 12, TextAnchor.MiddleCenter, true, true);
                    Transform or = row.Find("Text (TMP)");
                    if (or != null) { or.gameObject.SetActive(false); Skip(or, "'or' separator hidden"); }
                    UpdateButton(row.Find("Itch.ioButton"), RgcButtonFX.Variant.Primary, "update.download", "Download");
                    UpdateButton(row.Find("GithubButton"), RgcButtonFX.Variant.Secondary, "update.release_notes", "Release Notes");
                }
                Transform never = info.Find("NeverAskForUpdateAgain");
                if (never != null)
                {
                    LE(never, -1, 36, -1, 0, -1, 36);
                    VLayout(never.gameObject, 60, 60, 0, 0, 0, TextAnchor.MiddleCenter, true);
                    Transform nb = never.Find("NeverAskForUpdateAgainButton");
                    if (nb != null)
                    {
                        TMP_Text t = nb.GetComponentInChildren<TMP_Text>(true);
                        if (t != null)
                        {
                            Stretch(t.rectTransform, 8, 0, 8, 0);
                            Txt(t, TextRole.Small, TextAlignmentOptions.Center, 13f, RgcTheme.TextMuted, false, 10f);
                        }
                        Btn(nb.GetComponent<Selectable>(), RgcButtonFX.Variant.Ghost, null, t, 2.5f, false);
                        Log(nb, "ghost button");
                    }
                }
            }
            Transform rate = bl.Find("RateText");
            if (rate != null)
            {
                LE(rate, -1, 22, -1, 0, -1, 22);
                Txt(rate.GetComponent<TMP_Text>(), TextRole.Muted, TextAlignmentOptions.Center, 13f, null, false, 10f);
                Log(rate, "footnote");
            }
        }

        RgcPanelFX fx = Get<RgcPanelFX>(rt.gameObject);
        fx.popOnEnable = true; fx.isModal = true; fx.backdrop = backdrop;
        Log(rt, "update modal");
    }

    private static void UpdateButton(Transform b, RgcButtonFX.Variant variant, string key, string fallback)
    {
        if (b == null) return;
        TMP_Text t = b.GetComponentInChildren<TMP_Text>(true);
        if (t != null)
        {
            Stretch(t.rectTransform, 10, 0, 10, 0);
            Txt(t, TextRole.Button, TextAlignmentOptions.Center, 16f);
            t.text = fallback;
            Localize(t, key, true, 11f);
        }
        Btn(b.GetComponent<Selectable>(), variant, null, t, 1.6f);
        Log(b, "modal button " + variant);
    }

    // ---- HUD: volume + pause -----------------------------------------------------------------------
    private static void StyleHud(Transform info)
    {
        if (info == null) return;
        Transform end = info.Find("EndAnimationPoint"), start = info.Find("StartAnimationPoint");
        // Anchor the HUD travel points to the top edge so the HUD sits 76px from the top at any aspect.
        if (end != null) Place((RectTransform)end, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, -76f), new Vector2(100, 100));
        if (start != null) Place((RectTransform)start, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, 120f), new Vector2(100, 100));

        foreach (string name in new[] { "VolumeScreen", "PauseScreen" })
        {
            Transform hud = info.Find(name);
            if (hud == null) { Skipped.Add(name + " (missing)"); continue; }
            bool volume = name == "VolumeScreen";
            var rt = (RectTransform)hud;
            rt.sizeDelta = new Vector2(volume ? 500 : 540, 100);
            StripLegacyDeep(hud.gameObject);
            Color tone = volume ? RgcTheme.AccentHover : RgcTheme.Warning;
            ApplySkin(rt, RgcTheme.WithAlpha(RgcTheme.SurfaceSolid, 0.94f), RgcTheme.WithAlpha(tone, 0.45f), RgcTheme.WithAlpha(tone, 0.22f), 1.2f, true, 1f);
            rt.GetComponent<Image>().raycastTarget = false;
            AccentTab(rt, 18f, 72f);
            RectTransform tab = Child(rt, "RgcAccentTab");
            tab.GetComponent<Image>().color = tone;
            HLayout(hud.gameObject, 20, 26, 0, 0, 18, TextAnchor.MiddleLeft);

            // Icon badge
            Transform outer = hud.Find("Logo");
            if (outer != null)
            {
                LE(outer, 60, 60, -1, -1, 60, 60);
                DisableLayout(outer.gameObject);
                RectTransform glowDot = Child(outer, "RgcGlow", true, 0);
                Place(glowDot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120, 120));
                Img(glowDot.gameObject, S("rgc_soft_dot"), RgcTheme.WithAlpha(tone, 0.5f), Image.Type.Simple);
                RgcPulse p = Get<RgcPulse>(glowDot.gameObject);
                p.target = glowDot.GetComponent<Image>(); p.minAlpha = 0.25f; p.maxAlpha = 0.6f; p.period = volume ? 2.6f : 1.8f;

                Transform inner = outer.Find("Logo");
                if (inner != null)
                {
                    DisableLayout(inner.gameObject);
                    Stretch((RectTransform)inner);
                    Img(inner.gameObject, S("rgc_chamfer_fill"), volume ? RgcTheme.Accent : RgcTheme.Warning, Image.Type.Sliced, 2f);
                    Transform glyph = inner.Find("Image");
                    if (glyph != null)
                    {
                        Place((RectTransform)glyph, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30));
                        Icon(glyph.gameObject, volume ? Color.white : RgcTheme.BgVoid);
                    }
                }
            }

            if (volume)
            {
                Transform col = hud.Find("Bar+Text");
                if (col != null)
                {
                    LE(col, -1, 60, 1);
                    VLayout(col.gameObject, 0, 0, 6, 6, 10, TextAnchor.MiddleLeft);
                    Transform lbl = col.Find("2 (1)");
                    TMP_Text readout = null;
                    if (lbl != null)
                    {
                        LE(lbl, -1, 20, -1, 0, -1, 20);
                        Txt(lbl.GetComponent<TMP_Text>(), TextRole.Label, TextAlignmentOptions.MidlineLeft, 13f, RgcTheme.TextSecondary, false, 10f);
                        lbl.GetComponent<TMP_Text>().characterSpacing = 18f;
                        readout = NewText((RectTransform)lbl, "RgcReadout", "100%", TextRole.Value, TextAlignmentOptions.MidlineRight, 20f);
                        Place(readout.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(90, 24));
                    }
                    Transform bar = col.Find("Bar");
                    if (bar != null)
                    {
                        LE(bar, -1, 16, -1, 0, -1, 16);
                        Slider s = bar.GetComponent<Slider>();
                        if (s != null)
                        {
                            s.transition = Selectable.Transition.None;
                            s.interactable = false;
                            Navigation nav = s.navigation; nav.mode = Navigation.Mode.None; s.navigation = nav;
                            RgcSliderReadout ro = Get<RgcSliderReadout>(hud.gameObject);
                            ro.slider = s; ro.readout = readout;
                        }
                        Transform bg = bar.Find("Background");
                        if (bg != null) { Stretch((RectTransform)bg); Img(bg.gameObject, S("rgc_segment"), RgcTheme.WithAlpha(RgcTheme.Accent, 0.2f), Image.Type.Tiled, 1f); }
                        Transform fa = bar.Find("Fill Area");
                        if (fa != null)
                        {
                            Stretch((RectTransform)fa);
                            Transform fill = fa.Find("Fill");
                            if (fill != null)
                            {
                                var f = (RectTransform)fill;
                                f.offsetMin = Vector2.zero; f.offsetMax = Vector2.zero;
                                Img(fill.gameObject, S("rgc_segment"), RgcTheme.AccentHover, Image.Type.Tiled, 1f);
                            }
                        }
                    }
                }
            }
            else
            {
                Transform txt = hud.Find("2");
                if (txt != null)
                {
                    LE(txt, -1, 60, 1);
                    Txt(txt.GetComponent<TMP_Text>(), TextRole.Body, TextAlignmentOptions.MidlineLeft, 17f, RgcTheme.TextPrimary, true, 12f);
                }
            }
            Log(hud, "HUD " + name);
        }
    }

    private static void StyleTemplateMenu(Transform template)
    {
        if (template == null) return;
        Transform menu = template.Find("TemplateMenu");
        if (menu != null) MenuRow(menu);
        Skip(template, "inactive editor template (styled for consistency)");
    }

    // ---- Focus ring ------------------------------------------------------------------------------
    private static void EnsureFocusRing(Scene scene)
    {
        GameObject go = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "RgcFocusRing");
        if (go == null)
        {
            go = new GameObject("RgcFocusRing", typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(go, scene);
        }
        RgcFocusRing ring = Get<RgcFocusRing>(go);
        ring.ringSprite = S("rgc_focus_ring");
        ring.ringColor = RgcTheme.AccentHover;
        Canvas c = Get<Canvas>(go);
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.overrideSorting = true;
        c.sortingOrder = 32000;
        Log(go.transform, "focus ring");
    }

    // =========================================================================================
    //  FirstLaunch scene (built by FirstLaunchSceneBuilder with theme parts) - generic pass
    // =========================================================================================
    public static void ApplyFirstLaunchScene()
    {
        Scene scene = EditorSceneManager.OpenScene(FirstLaunchScenePath, OpenSceneMode.Single);
        foreach (GameObject r in scene.GetRootGameObjects())
        {
            StripLegacyDeep(r);
            SweepAndReport(r.transform);
        }
        EnsureFocusRing(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[RGC Theme] FirstLaunch scene checked.");
    }

    // =========================================================================================
    //  Sweep: anything still using the old look is converted to safe defaults and reported.
    // =========================================================================================
    private static readonly HashSet<string> LegacySprites = new HashSet<string> { "button_BG 1", "button_BG2", "button_BG3", "UISprite", "Background", "InputFieldBackground" };

    private static void SweepAndReport(Transform root)
    {
        TMP_FontAsset liberation = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RgcTheme.FontFallbackPath);
        foreach (TMP_Text t in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (t.font == liberation || t.font == null)
            {
                bool dark = t.color.r < 0.35f && t.color.g < 0.35f && t.color.b < 0.35f;
                Txt(t, TextRole.Body, t.alignment, Mathf.Max(13f, t.fontSize), dark ? RgcTheme.TextPrimary : (Color?)null, t.textWrappingMode != TextWrappingModes.NoWrap);
                Skipped.Add($"{PathOf(t.transform)} (generic text fallback)");
            }
        }
        foreach (Image img in root.GetComponentsInChildren<Image>(true))
        {
            if (img.sprite != null && LegacySprites.Contains(img.sprite.name) && img.enabled && img.color.a > 0.01f)
                Skipped.Add($"{PathOf(img.transform)} (still uses legacy sprite '{img.sprite.name}')");
        }
        foreach (Selectable s in root.GetComponentsInChildren<Selectable>(true))
        {
            bool handled = s.GetComponent<RgcButtonFX>() != null || s is Toggle && s.transform.parent != null && s.transform.parent.name == "Content"
                           || s is Scrollbar || s is Slider;
            if (!handled) Skipped.Add($"{PathOf(s.transform)} (selectable without FX: {s.GetType().Name})");
        }
    }

    public static void WriteReport()
    {
        Directory.CreateDirectory("Logs");
        var lines = new List<string> { $"RGC theme report - styled {Styled.Count}, notes {Skipped.Count}", "", "== Styled ==" };
        lines.AddRange(Styled);
        lines.Add(""); lines.Add("== Skipped / notes ==");
        lines.AddRange(Skipped);
        File.WriteAllLines("Logs/rgc_theme_report.txt", lines);
        Debug.Log($"[RGC Theme] Summary: styled {Styled.Count} objects, {Skipped.Count} notes. Report: Logs/rgc_theme_report.txt");
    }

    private static Transform FindRootPath(Scene scene, string path)
    {
        string[] segs = path.Split('/');
        GameObject r = scene.GetRootGameObjects().FirstOrDefault(g => g.name == segs[0]);
        if (r == null) return null;
        return segs.Length == 1 ? r.transform : Find(r.transform, string.Join("/", segs.Skip(1)));
    }
}
