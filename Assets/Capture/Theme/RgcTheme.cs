using UnityEngine;

/// <summary>
/// LuciRift / Ricochet Game Capture design tokens. Single source of truth for colors, type, shape
/// and motion. Shared by runtime FX components and the editor theme tools.
/// Brand: night-navy void, electric royal blue + glow, chrome/silver type, chamfered HUD frames.
/// </summary>
public static class RgcTheme
{
    // ---- Color ---------------------------------------------------------------------------------
    public static readonly Color BgVoid        = Hex("03050B");
    public static readonly Color Surface       = Hex("0A1020", 0.94f);
    public static readonly Color SurfaceSolid  = Hex("0A1020");
    public static readonly Color SurfaceRaised = Hex("101A31");
    public static readonly Color SurfaceHover  = Hex("15223F");
    public static readonly Color SurfaceField  = Hex("0C1529");
    public static readonly Color Border        = Hex("1C2C4E");
    public static readonly Color BorderStrong  = Hex("2A3F6B");
    public static readonly Color BorderActive  = Hex("2F6BFF");
    public static readonly Color Accent        = Hex("1F5BFF");
    public static readonly Color AccentHover   = Hex("3D7BFF");
    public static readonly Color AccentPressed = Hex("1847CC");
    public static readonly Color AccentLight   = Hex("8FB2FF");
    public static readonly Color AccentGlow    = Hex("2F6BFF", 0.35f);
    public static readonly Color TextPrimary   = Hex("EEF2F8");
    public static readonly Color TextSecondary = Hex("B8C3D6");
    public static readonly Color TextMuted     = Hex("8592AB");
    public static readonly Color TextOnAccent  = Hex("FFFFFF");
    public static readonly Color Chrome        = Hex("DCE3EE");
    public static readonly Color ChromeDark    = Hex("8E9AB0");
    public static readonly Color Danger        = Hex("FF4D5E");
    public static readonly Color DangerHover   = Hex("FF6B79");
    public static readonly Color Success       = Hex("2BD99F");
    public static readonly Color Warning       = Hex("FFB547");
    public static readonly Color WarningText   = Hex("FFD08A");
    public static readonly Color Backdrop      = Hex("03050B", 0.72f);
    public static readonly Color Clear         = new Color(1f, 1f, 1f, 0f);

    // ---- Type ----------------------------------------------------------------------------------
    public const string FontFolder          = "Assets/Capture/Fonts/";
    public const string FontDisplayPath     = FontFolder + "RussoOne SDF.asset";
    public const string FontBodyPath        = FontFolder + "ChakraPetch-Medium SDF.asset";
    public const string FontSemiBoldPath    = FontFolder + "ChakraPetch-SemiBold SDF.asset";
    public const string FontBoldPath        = FontFolder + "ChakraPetch-Bold SDF.asset";
    public const string FontDisplayGlowPath = FontFolder + "RussoOne SDF Glow.mat";
    public const string FontFallbackPath    = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

    public const float SizeDisplay   = 28f;
    public const float SizeTitle     = 22f;
    public const float SizeBody      = 16f;
    public const float SizeLabel     = 13f;
    public const float SizeSmall     = 14f;
    public const float LabelTracking = 12f;   // TMP character spacing (em/100)

    // ---- Shape & spacing -----------------------------------------------------------------------
    public const string SpriteFolder = "Assets/Capture/Images/Theme/";
    public const float Chamfer       = 12f;
    public const float MinTarget     = 44f;
    public const float Space1 = 4f, Space2 = 8f, Space3 = 12f, Space4 = 16f, Space6 = 24f, Space8 = 32f;

    // ---- Motion (seconds) ----------------------------------------------------------------------
    public const float HoverIn      = 0.15f;
    public const float HoverOut     = 0.10f;
    public const float PressScale   = 0.96f;
    public const float PanelOpen    = 0.26f;
    public const float PanelClose   = 0.18f;
    public const float StaggerStep  = 0.03f;

    /// <summary>When true all motion collapses to short fades. Mirrors rgcSettings.reduceMotion.</summary>
    public static bool ReduceMotion;

    public static float Dur(float seconds) => ReduceMotion ? Mathf.Min(seconds, 0.08f) : seconds;

    public static Color Hex(string hex, float alpha = 1f)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color c);
        c.a = alpha;
        return c;
    }

    public static Color WithAlpha(Color c, float a)
    {
        c.a = a;
        return c;
    }
}
