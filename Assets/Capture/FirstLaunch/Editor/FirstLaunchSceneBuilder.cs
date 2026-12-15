using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static RgcUiKit;

/// <summary>
/// Builds Assets/Scenes/FirstLaunch.unity: the 3-step Ricochet Game Capture setup wizard in the
/// LuciRift style (night-sky backdrop, chamfered glass card, diamond step tracker, glowing step
/// numbers, choice tiles, themed dropdown rows cloned from SampleScene's CaptureCardsMenu).
/// Creates the scene if needed. Run after the theme has been applied to SampleScene so the
/// cloned dropdown rows are already themed.
/// Menu: RGC -> Build FirstLaunch UI
/// </summary>
public static class FirstLaunchSceneBuilder
{
    private const string FirstLaunchScenePath = "Assets/Scenes/FirstLaunch.unity";
    private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";

    private const float CardW = 1040f, CardH = 740f, HeaderH = 112f, FooterH = 100f, Pad = 56f;

    [MenuItem("RGC/Build FirstLaunch UI")]
    public static void BuildFirstLaunchUI()
    {
        if (!System.IO.File.Exists(SampleScenePath))
        {
            ShowDialogIfInteractive("RGC Builder", $"SampleScene not found at {SampleScenePath}.");
            return;
        }

        if (!System.IO.File.Exists(FirstLaunchScenePath))
        {
            Scene created = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(created, FirstLaunchScenePath);
        }

        ClearCache();
        Scene firstLaunchScene = EditorSceneManager.OpenScene(FirstLaunchScenePath, OpenSceneMode.Single);
        Scene sampleScene = EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Additive);

        try
        {
            GameObject captureCardsTemplate = FindObjectInScene(sampleScene, "CaptureCardsMenu");
            if (captureCardsTemplate == null)
            {
                ShowDialogIfInteractive("RGC Builder", "Could not find 'CaptureCardsMenu' in SampleScene.unity.");
                return;
            }

            Sprite backdropSprite = LoadFirstSpriteAtPath("Assets/Capture/Images/no signal.jpg");
            Sprite gamepadIcon = LoadFirstSpriteAtPath("Assets/Capture/Images/gamepad (2).png");
            Sprite audioIcon = LoadFirstSpriteAtPath("Assets/Capture/Images/wave-sound.png");
            Sprite headphonesIcon = LoadFirstSpriteAtPath("Assets/Capture/Images/headphones.png");
            Sprite refreshIcon = LoadFirstSpriteAtPath("Assets/Capture/Images/refresh.png");
            Sprite enFlagSprite = LoadFirstSpriteAtPath("Assets/Capture/Images/Languages/en.png");
            Sprite deFlagSprite = LoadFirstSpriteAtPath("Assets/Capture/Images/Languages/de.png");

            SceneManager.SetActiveScene(firstLaunchScene);
            EnsureCameraAndFmodListener(firstLaunchScene);
            EnsureEventSystem(firstLaunchScene);

            GameObject existingCanvas = FindObjectInScene(firstLaunchScene, "FirstLaunchCanvas");
            if (existingCanvas != null) Object.DestroyImmediate(existingCanvas);

            // 1. Canvas
            GameObject canvasGo = new GameObject("FirstLaunchCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            SceneManager.MoveGameObjectToScene(canvasGo, firstLaunchScene);
            canvasGo.layer = LayerMask.NameToLayer("UI");
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            FirstLaunchController controller = canvasGo.AddComponent<FirstLaunchController>();
            RectTransform canvasRt = (RectTransform)canvasGo.transform;

            // 2. Night-sky backdrop with a dimming veil and vignette edges
            RectTransform backdrop = Child(canvasRt, "Backdrop", false);
            Stretch(backdrop);
            Image bdImg = Img(backdrop.gameObject, backdropSprite, Color.white, Image.Type.Simple);
            bdImg.preserveAspect = false;
            RectTransform veil = Child(canvasRt, "Veil", false);
            Stretch(veil);
            Img(veil.gameObject, null, RgcTheme.WithAlpha(RgcTheme.BgVoid, 0.55f));

            // 3. Wizard card
            RectTransform card = Child(canvasRt, "WizardCard", false);
            Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(CardW, CardH));
            ApplySkin(card, RgcTheme.WithAlpha(RgcTheme.SurfaceSolid, 0.96f), RgcTheme.BorderStrong, RgcTheme.WithAlpha(RgcTheme.Accent, 0.28f), 1f, true, 0.8f);
            card.GetComponent<Image>().raycastTarget = true;
            AccentTab(card, 24f, 120f);
            Brackets(card, RgcTheme.WithAlpha(RgcTheme.AccentHover, 0.6f), -14f, 22f);
            RectTransform sheen = Child(card, "RgcSheen");
            Place(sheen, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 220));
            Img(sheen.gameObject, S("rgc_vgradient"), RgcTheme.WithAlpha(RgcTheme.AccentHover, 0.07f), Image.Type.Simple);

            // 4. Header: logo + brand + step tracker
            RectTransform header = Child(card, "HeaderBar", false);
            Place(header, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, HeaderH));

            RectTransform halo = Child(header, "LogoHalo");
            Place(halo, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(Pad + 30, 0), new Vector2(130, 130));
            Img(halo.gameObject, S("rgc_soft_dot"), RgcTheme.WithAlpha(RgcTheme.Accent, 0.45f), Image.Type.Simple);
            RectTransform logo = Child(header, "Logo");
            Place(logo, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(Pad + 30, 0), new Vector2(60, 60));
            Icon(logo.gameObject, Color.white, LogoSprite);

            TMP_Text brand = NewText(header, "Title", "RICOCHET GAME CAPTURE", TextRole.Display, TextAlignmentOptions.MidlineLeft, 26f);
            Place(brand.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(Pad + 80, 13), new Vector2(520, 32));
            brand.characterSpacing = 4f;
            Chrome(brand);

            TMP_Text sub = NewText(header, "Subtitle", "Setup Wizard", TextRole.Hint, TextAlignmentOptions.MidlineLeft, 13f, RgcTheme.AccentLight);
            sub.characterSpacing = 30f;
            Place(sub.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(Pad + 82, -16), new Vector2(520, 18));
            Localize(sub, "firstLaunch.subtitle", true, 10f);

            TMP_Text stepCounter = NewText(header, "StepCounter", "Step 1 of 3", TextRole.Hint, TextAlignmentOptions.MidlineRight, 12f, RgcTheme.TextSecondary);
            stepCounter.characterSpacing = 22f;
            Place(stepCounter.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-Pad, 16), new Vector2(260, 18));
            controller.stepCounterText = stepCounter;

            Image[] dots = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                float x = -Pad - 7 - (2 - i) * 44f;
                if (i < 2)
                {
                    RectTransform link = Child(header, $"StepLink_{i + 1}");
                    Place(link, new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(x + 10, -14), new Vector2(24, 2));
                    Img(link.gameObject, null, RgcTheme.BorderStrong);
                }
                RectTransform dot = Child(header, $"StepDot_{i + 1}");
                Place(dot, new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, -14), new Vector2(16, 16));
                dots[i] = Img(dot.gameObject, S(i == 0 ? "rgc_diamond" : "rgc_diamond_outline"), i == 0 ? RgcTheme.AccentHover : RgcTheme.BorderStrong, Image.Type.Simple);
            }
            controller.stepDots = dots;
            controller.activeStepDotSprite = S("rgc_diamond");
            controller.inactiveStepDotSprite = S("rgc_diamond_outline");
            Divider(header, "Divider", Pad - 16, 0);

            // 5. Footer: back / language chips + next
            RectTransform footer = Child(card, "FooterBar", false);
            Place(footer, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, FooterH));
            Divider(footer, "Divider", Pad - 16, 0, true);

            Button backBtn = NewButton(footer, "BackButton", "Back", RgcButtonFX.Variant.Secondary, new Vector2(170, 52), S("rgc_icon_chevron_left"), false, out TMP_Text backLbl);
            Place((RectTransform)backBtn.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(Pad, 0), new Vector2(170, 52));
            Localize(backLbl, "firstLaunch.back", true, 12f);
            backBtn.gameObject.SetActive(false);
            controller.backButton = backBtn;

            RectTransform langContainer = Child(footer, "LanguageButtons", false);
            Place(langContainer, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(Pad, 0), new Vector2(200, 48));
            controller.englishLanguageButton = NewLanguageChip(langContainer, "LanguageButton_EN", "EN", enFlagSprite, 0f);
            controller.germanLanguageButton = NewLanguageChip(langContainer, "LanguageButton_DE", "DE", deFlagSprite, 104f);
            controller.languageButtonsContainer = langContainer.gameObject;

            Button nextBtn = NewButton(footer, "NextButton", "Next", RgcButtonFX.Variant.Primary, new Vector2(280, 54), S("rgc_icon_chevron_right"), true, out TMP_Text nextLbl);
            Place((RectTransform)nextBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-Pad, 0), new Vector2(280, 54));
            controller.nextButton = nextBtn;
            controller.nextButtonLabel = nextLbl;

            // 6. Step content area
            RectTransform content = Child(card, "StepContent", false);
            Stretch(content, Pad, FooterH + 20, Pad, HeaderH + 30);
            float contentW = CardW - Pad * 2f;

            // --- STEP 1: CAPTURE CARD (VIDEO) ---
            RectTransform step1 = StepContainer(content, "Step1_CaptureCard");
            controller.step1VideoPanel = step1.gameObject;
            StepIntro(step1, "01", "firstLaunch.video.title", "Select your Capture Card", "firstLaunch.video.subtitle", "Choose the video input device connected to your console or PC.");

            const float colTop = -128f;
            float previewW = 400f, previewH = 225f, rightX = previewW + 40f, rightW = contentW - rightX;

            RectTransform previewFrame = Child(step1, "VideoPreviewFrame", false);
            Place(previewFrame, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, colTop), new Vector2(previewW, previewH));
            previewFrame.pivot = new Vector2(0, 1);
            previewFrame.anchoredPosition = new Vector2(0, colTop);
            ApplySkin(previewFrame, RgcTheme.BgVoid, RgcTheme.BorderStrong, null, 2f);
            Brackets(previewFrame, RgcTheme.WithAlpha(RgcTheme.AccentHover, 0.8f), 8f, 18f);

            RectTransform previewRaw = Child(previewFrame, "VideoPreviewImage", false);
            Stretch(previewRaw, 3, 3, 3, 3);
            RawImage raw = Get<RawImage>(previewRaw.gameObject);
            raw.color = Color.white;
            raw.raycastTarget = false;
            raw.enabled = false;
            controller.videoPreviewImage = raw;

            TMP_Text placeholder = NewText(previewFrame, "VideoPreviewPlaceholder", "Video preview hidden", TextRole.Small, TextAlignmentOptions.Center, 15f, RgcTheme.TextSecondary, true);
            Stretch(placeholder.rectTransform, 24, 16, 24, 16);
            controller.videoPreviewPlaceholderText = placeholder;

            TMP_Text previewTag = NewText(previewFrame, "PreviewTag", "Preview", TextRole.Hint, TextAlignmentOptions.MidlineLeft, 11f, RgcTheme.AccentLight);
            Place(previewTag.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, -26), new Vector2(200, 16));

            // Right column: device row, status, preview toggle + refresh
            GameObject videoRow = CloneCaptureCardsMenu(captureCardsTemplate, "VideoDropdownRow", step1, gamepadIcon, "Capture Card", "firstLaunch.video.badge",
                new Vector2(rightX, colTop), rightW, out TMP_Dropdown videoDropdown);
            controller.captureCardDropdown = videoDropdown;

            TMP_Text videoStatus = NewText(step1, "VideoStatus", "", TextRole.Small, TextAlignmentOptions.TopLeft, 15f, RgcTheme.TextSecondary, true);
            Place(videoStatus.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(rightX, colTop - 100f), new Vector2(rightW, 48));
            controller.videoStatusText = videoStatus;

            Toggle previewToggle = NewCheckbox(step1, "ShowPreviewToggle", "Show Video Preview", out Image checkboxBg, out GameObject checkmarkObj, out TMP_Text toggleLbl);
            Place((RectTransform)previewToggle.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(rightX, colTop - 165f), new Vector2((rightW - 12f) * 0.5f, 52));
            Localize(toggleLbl, "firstLaunch.video.show_preview", true, 11f);
            controller.videoPreviewToggle = previewToggle;
            controller.videoPreviewCheckboxBg = checkboxBg;
            controller.videoPreviewCheckmark = checkmarkObj;

            Button refreshBtn = NewButton(step1, "RefreshDevicesButton", "Refresh Devices", RgcButtonFX.Variant.Secondary, new Vector2((rightW - 12f) * 0.5f, 52), refreshIcon, false, out TMP_Text refreshLbl);
            Place((RectTransform)refreshBtn.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(rightX + (rightW + 12f) * 0.5f, colTop - 165f), new Vector2((rightW - 12f) * 0.5f, 52));
            Localize(refreshLbl, "firstLaunch.video.refresh", true, 11f);
            controller.refreshDevicesButton = refreshBtn;

            videoRow.transform.SetAsLastSibling(); // its list must render above the controls below it

            // --- STEP 2: CAPTURE CARD AUDIO ---
            RectTransform step2 = StepContainer(content, "Step2_CaptureCardAudio");
            controller.step2AudioInputPanel = step2.gameObject;
            StepIntro(step2, "02", "firstLaunch.audio_in.title", "Capture Card Audio", "firstLaunch.audio_in.subtitle", "Should RGC detect your capture card's audio automatically, or would you like to pick it yourself?");

            controller.audioInputAutoButton = ChoiceTile(step2, "AutoDetectAudioButton", "firstLaunch.audio_in.auto_button", "Auto-Detect (Recommended)", S("rgc_icon_check"), 0, contentW);
            controller.audioInputManualButton = ChoiceTile(step2, "ManualAudioButton", "firstLaunch.audio_in.manual_button", "Select Manually", audioIcon, 1, contentW);
            controller.audioInputAutoIcon = StatusCallout(step2, "AudioInputStatusBox", "AudioInputAutoIcon", audioIcon, contentW, out TMP_Text audioInStatus);
            controller.audioInputStatusText = audioInStatus;

            GameObject audioInRow = CloneCaptureCardsMenu(captureCardsTemplate, "AudioInputManualRow", step2, audioIcon, "Capture Audio", "firstLaunch.audio_in.badge",
                new Vector2(0, -364f), contentW, out TMP_Dropdown audioInDropdown);
            controller.audioInputManualRow = audioInRow;
            controller.audioInputDropdown = audioInDropdown;

            // --- STEP 3: AUDIO OUTPUT ---
            RectTransform step3 = StepContainer(content, "Step3_AudioOutput");
            controller.step3AudioOutputPanel = step3.gameObject;
            StepIntro(step3, "03", "firstLaunch.audio_out.title", "Select Audio Output", "firstLaunch.audio_out.subtitle", "Should RGC use your Windows default audio output, or would you like to choose a custom device?");

            controller.audioOutputDefaultButton = ChoiceTile(step3, "DefaultOutputButton", "firstLaunch.audio_out.default_button", "Use System Default", headphonesIcon, 0, contentW);
            controller.audioOutputCustomButton = ChoiceTile(step3, "CustomOutputButton", "firstLaunch.audio_out.custom_button", "Select Custom Output", S("rgc_icon_chevron_down"), 1, contentW);
            controller.audioOutputDefaultIcon = StatusCallout(step3, "AudioOutputStatusBox", "AudioOutputDefaultIcon", headphonesIcon, contentW, out TMP_Text audioOutStatus);
            controller.audioOutputStatusText = audioOutStatus;

            GameObject audioOutRow = CloneCaptureCardsMenu(captureCardsTemplate, "AudioOutputCustomRow", step3, headphonesIcon, "Audio Output", "firstLaunch.audio_out.badge",
                new Vector2(0, -364f), contentW, out TMP_Dropdown audioOutDropdown);
            controller.audioOutputCustomRow = audioOutRow;
            controller.audioOutputDropdown = audioOutDropdown;

            step1.gameObject.SetActive(true);
            step2.gameObject.SetActive(false);
            step3.gameObject.SetActive(false);

            // Entrance choreography for the card
            RgcPanelFX cardFx = Get<RgcPanelFX>(card.gameObject);
            cardFx.popOnEnable = true;
            cardFx.staggerItems.Clear();
            cardFx.staggerItems.Add(header);
            cardFx.staggerItems.Add(content);
            cardFx.staggerItems.Add(footer);

            EditorSceneManager.MarkSceneDirty(firstLaunchScene);
            EditorSceneManager.SaveScene(firstLaunchScene);

            Debug.Log("[RGC Builder] Successfully built the themed FirstLaunch wizard.");
            ShowDialogIfInteractive("RGC Builder", "FirstLaunch wizard has been rebuilt and saved!");
        }
        finally
        {
            if (sampleScene.IsValid() && sampleScene.isLoaded)
            {
                EditorSceneManager.CloseScene(sampleScene, true);
            }
        }
    }

    // ---- Building blocks -----------------------------------------------------------------------

    private static RectTransform StepContainer(RectTransform parent, string name)
    {
        RectTransform rt = Child(parent, name, false);
        Stretch(rt);
        return rt;
    }

    /// <summary>Big glowing step number + headline + subtitle, top-aligned.</summary>
    private static void StepIntro(RectTransform step, string number, string titleKey, string title, string subKey, string subtitle)
    {
        TMP_Text num = NewText(step, "StepNumber", number, TextRole.Display, TextAlignmentOptions.TopLeft, 64f, RgcTheme.AccentHover);
        Place(num.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(-4, 8), new Vector2(110, 76));
        if (DisplayGlow != null) num.fontSharedMaterial = DisplayGlow;

        TMP_Text head = NewText(step, "Headline", title, TextRole.Display, TextAlignmentOptions.TopLeft, 32f);
        Place(head.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(112, -2), new Vector2(-112, 40));
        Chrome(head);
        Localize(head, titleKey, true, 22f);

        TMP_Text sub = NewText(step, "Subtitle", subtitle, TextRole.BodySecondary, TextAlignmentOptions.TopLeft, 17f, null, true);
        Place(sub.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(114, -46), new Vector2(-114, 52));
        Localize(sub, subKey, true, 13f);
    }

    private static Button NewButton(RectTransform parent, string name, string label, RgcButtonFX.Variant variant, Vector2 size, Sprite icon, bool iconRight, out TMP_Text labelText)
    {
        RectTransform rt = Child(parent, name, false);
        rt.sizeDelta = size;
        Img(rt.gameObject, null, RgcTheme.Clear, Image.Type.Simple, 1f, true);
        Button btn = Get<Button>(rt.gameObject);

        Image iconImg = null;
        if (icon != null)
        {
            RectTransform ic = Child(rt, "Icon");
            Place(ic, new Vector2(iconRight ? 1 : 0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(iconRight ? -26 : 26, 0), new Vector2(18, 18));
            iconImg = Icon(ic.gameObject, RgcTheme.AccentHover, icon);
        }

        labelText = NewText(rt, "Label", label, TextRole.Button, icon != null && !iconRight ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center, 16f);
        if (icon != null && !iconRight) Stretch(labelText.rectTransform, 48, 0, 14, 0);
        else if (icon != null) Stretch(labelText.rectTransform, 20, 0, 44, 0);
        else Stretch(labelText.rectTransform, 14, 0, 14, 0);

        Btn(btn, variant, iconImg, labelText, 1.6f);
        return btn;
    }

    private static Button NewLanguageChip(RectTransform parent, string name, string code, Sprite flag, float x)
    {
        RectTransform rt = Child(parent, name, false);
        Place(rt, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(94, 48));
        Img(rt.gameObject, null, RgcTheme.Clear, Image.Type.Simple, 1f, true);
        Button btn = Get<Button>(rt.gameObject);

        RectTransform f = Child(rt, "Flag");
        Place(f, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(30, 20));
        Icon(f.gameObject, Color.white, flag);

        TMP_Text label = NewText(rt, "Code", code, TextRole.Button, TextAlignmentOptions.MidlineLeft, 15f);
        Stretch(label.rectTransform, 56, 0, 8, 0);
        label.characterSpacing = 8f;

        Btn(btn, RgcButtonFX.Variant.Chip, null, label, 2f);
        return btn;
    }

    private static Toggle NewCheckbox(RectTransform parent, string name, string label, out Image checkboxBg, out GameObject checkmarkObj, out TMP_Text labelComponent)
    {
        RectTransform rt = Child(parent, name, false);
        Img(rt.gameObject, null, RgcTheme.Clear, Image.Type.Simple, 1f, true);
        Toggle toggle = Get<Toggle>(rt.gameObject);

        RectTransform box = Child(rt, "CheckboxBox");
        Place(box, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(24, 24));
        checkboxBg = Img(box.gameObject, null, RgcTheme.SurfaceField);
        // Crisp 2px frame drawn from four strips (sprite outlines alias badly at 24px).
        Edge(box, "RgcEdgeTop", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 2));
        Edge(box, "RgcEdgeBottom", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 2));
        Edge(box, "RgcEdgeLeft", new Vector2(0, 0), new Vector2(0, 1), new Vector2(2, 0));
        Edge(box, "RgcEdgeRight", new Vector2(1, 0), new Vector2(1, 1), new Vector2(2, 0));

        RectTransform check = Child(box, "Checkmark");
        Stretch(check, 3, 3, 3, 3);
        Icon(check.gameObject, Color.white, S("rgc_icon_check"));
        check.gameObject.SetActive(false);
        checkmarkObj = check.gameObject;

        labelComponent = NewText(rt, "Label", label, TextRole.Button, TextAlignmentOptions.MidlineLeft, 15f);
        Stretch(labelComponent.rectTransform, 54, 0, 12, 0);

        toggle.graphic = null; // FirstLaunchController drives the box color + checkmark
        toggle.isOn = false;
        Btn(toggle, RgcButtonFX.Variant.Chip, null, labelComponent, 2f);
        return toggle;
    }

    private static void Edge(RectTransform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 size)
    {
        RectTransform e = Child(parent, name);
        Place(e, aMin, aMax, new Vector2((aMin.x + aMax.x) * 0.5f, (aMin.y + aMax.y) * 0.5f), Vector2.zero, size);
        Img(e.gameObject, null, RgcTheme.BorderActive);
    }

    /// <summary>Large selectable choice tile; FirstLaunchController marks the chosen one as active.</summary>
    private static Button ChoiceTile(RectTransform step, string name, string key, string label, Sprite icon, int column, float contentW)
    {
        float w = (contentW - 20f) * 0.5f;
        RectTransform rt = Child(step, name, false);
        Place(rt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(column * (w + 20f), -128f), new Vector2(w, 96));
        Img(rt.gameObject, null, RgcTheme.Clear, Image.Type.Simple, 1f, true);
        Button btn = Get<Button>(rt.gameObject);

        RectTransform badge = Child(rt, "Badge");
        Place(badge, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(50, 0), new Vector2(48, 48));
        Img(badge.gameObject, S("rgc_chamfer_outline_thin"), RgcTheme.WithAlpha(Color.white, 0.25f), Image.Type.Sliced, 3f);
        RectTransform ic = Child(badge, "Icon");
        Stretch(ic, 12, 12, 12, 12);
        Image iconImg = Icon(ic.gameObject, RgcTheme.AccentHover, icon);

        TMP_Text lbl = NewText(rt, "Label", label, TextRole.Button, TextAlignmentOptions.MidlineLeft, 18f, null, true);
        Stretch(lbl.rectTransform, 92, 8, 20, 8);
        Localize(lbl, key, true, 13f);

        Btn(btn, RgcButtonFX.Variant.Tile, iconImg, lbl, 1.2f);
        return btn;
    }

    /// <summary>Status callout under the choice tiles: icon (toggled by the controller) + message.</summary>
    private static GameObject StatusCallout(RectTransform step, string name, string iconName, Sprite icon, float contentW, out TMP_Text status)
    {
        RectTransform box = Child(step, name, false);
        Place(box, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -248f), new Vector2(contentW, 92));
        ApplySkin(box, RgcTheme.WithAlpha(RgcTheme.SurfaceRaised, 0.7f), RgcTheme.Border, null, 2f);
        RectTransform bar = Child(box, "RgcBar");
        Place(bar, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, new Vector2(3, -16));
        Img(bar.gameObject, null, RgcTheme.AccentHover);

        RectTransform ic = Child(box, iconName, false);
        Place(ic, new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-40, 0), new Vector2(32, 32));
        Icon(ic.gameObject, RgcTheme.WithAlpha(RgcTheme.AccentHover, 0.9f), icon);

        status = NewText(box, "Status", "", TextRole.Small, TextAlignmentOptions.MidlineLeft, 16f, RgcTheme.TextSecondary, true);
        Stretch(status.rectTransform, 28, 8, 76, 8);
        status.enableAutoSizing = true;
        status.fontSizeMin = 12f;
        return ic.gameObject;
    }

    private static GameObject CloneCaptureCardsMenu(GameObject template, string instanceName, RectTransform parent, Sprite iconSprite,
        string labelText, string labelLocalizationKey, Vector2 topLeft, float width, out TMP_Dropdown dropdown)
    {
        GameObject clone = Object.Instantiate(template, parent);
        clone.name = instanceName;
        clone.SetActive(true);

        foreach (Dropdown d in clone.GetComponentsInChildren<Dropdown>(true)) Object.DestroyImmediate(d);
        foreach (DropdownAudioFMOD d in clone.GetComponentsInChildren<DropdownAudioFMOD>(true)) Object.DestroyImmediate(d);
        foreach (DropdownOutputSourcesFMOD d in clone.GetComponentsInChildren<DropdownOutputSourcesFMOD>(true)) Object.DestroyImmediate(d);
        foreach (LocalizedText lt in clone.GetComponentsInChildren<LocalizedText>(true)) Object.DestroyImmediate(lt);

        RectTransform rt = clone.GetComponent<RectTransform>();
        Place(rt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), topLeft, new Vector2(width, 86f));
        LayoutElement le = clone.GetComponent<LayoutElement>();
        if (le != null) le.ignoreLayout = true;

        Transform logoTransform = clone.transform.Find("TextLayout/Icon/Logo");
        if (logoTransform != null && iconSprite != null)
        {
            Image logoImg = logoTransform.GetComponent<Image>();
            if (logoImg != null) logoImg.sprite = iconSprite;
        }

        Transform infoTextTransform = clone.transform.Find("TextLayout/Icon/Logo/InfoText (TMP)");
        if (infoTextTransform != null)
        {
            TMP_Text infoTmp = infoTextTransform.GetComponent<TMP_Text>();
            if (infoTmp != null)
            {
                infoTmp.text = labelText;
                Localize(infoTmp, labelLocalizationKey, true, 10f);
            }
        }

        dropdown = clone.GetComponentInChildren<TMP_Dropdown>(true);
        if (dropdown != null)
        {
            SerializedObject so = new SerializedObject(dropdown);
            SerializedProperty calls = so.FindProperty("m_OnValueChanged.m_PersistentCalls.m_Calls");
            if (calls != null)
            {
                calls.ClearArray();
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        return clone;
    }

    // ---- Scene plumbing ------------------------------------------------------------------------

    private static GameObject FindObjectInScene(Scene scene, string targetName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == targetName) return root;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == targetName) return t.gameObject;
            }
        }
        return null;
    }

    private static void EnsureCameraAndFmodListener(Scene scene)
    {
        Camera cam = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            cam = root.GetComponentInChildren<Camera>(true);
            if (cam != null) break;
        }

        if (cam == null)
        {
            GameObject camGo = new GameObject("Main Camera", typeof(Camera));
            SceneManager.MoveGameObjectToScene(camGo, scene);
            camGo.tag = "MainCamera";
            cam = camGo.GetComponent<Camera>();
        }

        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = RgcTheme.BgVoid;

        AudioListener unityListener = cam.GetComponent<AudioListener>();
        if (unityListener != null) Object.DestroyImmediate(unityListener);
        if (cam.GetComponent<FMODUnity.StudioListener>() == null) cam.gameObject.AddComponent<FMODUnity.StudioListener>();
    }

    private static void EnsureEventSystem(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.GetComponentInChildren<EventSystem>(true) != null) return;
        }

        GameObject esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        SceneManager.MoveGameObjectToScene(esGo, scene);
    }

    private static Sprite LoadFirstSpriteAtPath(string assetPath)
    {
        Sprite direct = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (direct != null) return direct;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(assetPath))
        {
            if (o is Sprite sprite) return sprite;
        }
        return null;
    }

    private static void ShowDialogIfInteractive(string title, string message)
    {
        if (!Application.isBatchMode) EditorUtility.DisplayDialog(title, message, "OK");
    }
}
