using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Generates the LuciRift HUD sprite kit (chamfered frames, outlines, glows, brackets, tick stripes,
/// slider parts, focus ring, icons) as anti-aliased PNGs from signed-distance functions and imports
/// them as 9-sliced UI sprites. Idempotent: files are overwritten in place so GUIDs stay stable.
/// Menu: RGC -> Theme -> Generate Sprites
/// </summary>
public static class RgcSpriteGenerator
{
    private static readonly string Folder = RgcTheme.SpriteFolder;

    // Shape constants for the master chamfer (cut top-left + bottom-right, like the brand frames)
    private const int ChamferSize = 64;
    private const float ChamferCut = 16f;
    private const int ChamferBorder = 20;

    [MenuItem("RGC/Theme/Generate Sprites")]
    public static void GenerateAll()
    {
        Directory.CreateDirectory(Folder);

        // Frames
        Write("rgc_chamfer_fill", ChamferSize, ChamferSize, (x, y) => White(Fill(ChamferSdf(x, y, 0, 0, ChamferSize, ChamferSize, ChamferCut))), ChamferBorder);
        Write("rgc_chamfer_outline", ChamferSize, ChamferSize, (x, y) => White(Stroke(ChamferSdf(x, y, 0, 0, ChamferSize, ChamferSize, ChamferCut), 2f)), ChamferBorder);
        Write("rgc_chamfer_outline_thin", ChamferSize, ChamferSize, (x, y) => White(Stroke(ChamferSdf(x, y, 0, 0, ChamferSize, ChamferSize, ChamferCut), 1.25f)), ChamferBorder);

        // Outer glow: chamfer inset by 40px with gaussian falloff (border = 40 + 20)
        const int glowPad = 40;
        int gs = ChamferSize + glowPad * 2;
        Write("rgc_chamfer_glow", gs, gs, (x, y) =>
        {
            float d = ChamferSdf(x, y, glowPad, glowPad, glowPad + ChamferSize, glowPad + ChamferSize, ChamferCut);
            float a = d <= 0 ? 1f : Mathf.Exp(-(d * d) / (2f * 13f * 13f));
            return White(a);
        }, glowPad + ChamferBorder);

        // Focus ring: 2px stroke on the shape + soft glow outside it (shape inset 16)
        const int ringPad = 16;
        int rs = ChamferSize + ringPad * 2;
        Write("rgc_focus_ring", rs, rs, (x, y) =>
        {
            float d = ChamferSdf(x, y, ringPad, ringPad, ringPad + ChamferSize, ringPad + ChamferSize, ChamferCut);
            float stroke = Stroke(d, 2.5f);
            float glow = d > 0 ? 0.55f * Mathf.Exp(-(d * d) / (2f * 5f * 5f)) : 0f;
            return White(Mathf.Max(stroke, glow));
        }, ringPad + ChamferBorder);

        // Slider track (pill) + accent gradient fill + diamond handle with baked silver/blue glow
        Write("rgc_track", 32, 12, (x, y) => White(Fill(RoundRectSdf(x, y, 0, 0, 32, 12, 6))), 6, 6, 6, 6);
        Write("rgc_fill_gradient", 64, 8, (x, y) =>
        {
            Color c = Color.Lerp(RgcTheme.Accent, RgcTheme.Hex("6A9BFF"), x / 64f);
            c.a = 1f;
            return c;
        }, 0);
        Write("rgc_handle", 48, 48, (x, y) =>
        {
            float d = DiamondSdf(x, y, 24, 24, 11f);
            Color silver = Color.Lerp(RgcTheme.Hex("A7B3C8"), RgcTheme.Hex("FFFFFF"), Mathf.InverseLerp(13, 35, y));
            float core = Fill(d);
            float rim = Stroke(d, 1.5f);
            Color baseCol = Color.Lerp(silver, RgcTheme.AccentLight, rim * 0.6f);
            float glow = d > 0 ? 0.85f * Mathf.Exp(-(d * d) / (2f * 4.5f * 4.5f)) : 0f;
            Color g = RgcTheme.WithAlpha(RgcTheme.AccentHover, glow);
            return Over(RgcTheme.WithAlpha(baseCol, core), g);
        }, 0);

        // Diamonds (step dots, list checkmark)
        Write("rgc_diamond", 32, 32, (x, y) => White(Fill(DiamondSdf(x, y, 16, 16, 13f))), 0);
        Write("rgc_diamond_outline", 32, 32, (x, y) => White(Stroke(DiamondSdf(x, y, 16, 16, 13f), 2.5f)), 0);

        // HUD decorations
        Write("rgc_bracket", 32, 32, (x, y) =>
        {
            bool h = y >= 30 && x <= 22;   // top bar
            bool v = x <= 2 && y >= 10;    // left bar
            return White(h || v ? 1f : 0f);
        }, 0);
        Write("rgc_ticks", 72, 14, (x, y) =>
        {
            // five forward-slanted bars ("/////")
            float a = 0f;
            for (int i = 0; i < 5; i++)
            {
                float x0 = 2 + i * 14 + (y / 14f) * 6f;
                float cov = Mathf.Clamp01(Mathf.Min(x + 0.5f - x0, x0 + 8f - (x + 0.5f)) + 0.5f);
                a = Mathf.Max(a, cov);
            }
            return White(a);
        }, 0);
        Write("rgc_segment", 12, 16, (x, y) => White(x < 8 ? 1f : 0f), 0, wrap: TextureWrapMode.Repeat);
        Write("rgc_scanline", 4, 4, (x, y) => White(y == 3 ? 1f : 0f), 0, wrap: TextureWrapMode.Repeat);
        Write("rgc_vgradient", 4, 64, (x, y) => White(Mathf.Pow(y / 63f, 1.6f)), 0);
        Write("rgc_hgradient", 64, 4, (x, y) => White(1f - x / 63f), 0);
        Write("rgc_soft_dot", 64, 64, (x, y) =>
        {
            float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(32, 32)) / 32f;
            return White(Mathf.Clamp01(Mathf.Exp(-r * r * 4f) - 0.02f));
        }, 0);

        // Icons (white, tinted at use)
        Write("rgc_icon_chevron_down", 32, 32, (x, y) => White(Fill(Mathf.Min(
            SegmentSdf(x, y, 8, 20, 16, 12) - 1.6f,
            SegmentSdf(x, y, 16, 12, 24, 20) - 1.6f))), 0);
        Write("rgc_icon_chevron_right", 32, 32, (x, y) => White(Fill(Mathf.Min(
            SegmentSdf(x, y, 12, 8, 20, 16) - 1.6f,
            SegmentSdf(x, y, 20, 16, 12, 24) - 1.6f))), 0);
        Write("rgc_icon_chevron_left", 32, 32, (x, y) => White(Fill(Mathf.Min(
            SegmentSdf(x, y, 20, 8, 12, 16) - 1.6f,
            SegmentSdf(x, y, 12, 16, 20, 24) - 1.6f))), 0);
        Write("rgc_icon_close", 32, 32, (x, y) => White(Fill(Mathf.Min(
            SegmentSdf(x, y, 9, 9, 23, 23) - 1.6f,
            SegmentSdf(x, y, 9, 23, 23, 9) - 1.6f))), 0);
        Write("rgc_icon_check", 32, 32, (x, y) => White(Fill(Mathf.Min(
            SegmentSdf(x, y, 7, 16, 13, 10) - 1.8f,
            SegmentSdf(x, y, 13, 10, 25, 22) - 1.8f))), 0);

        AssetDatabase.Refresh();
        Debug.Log("[RGC Theme] Sprites generated in " + Folder);
    }

    public static Sprite Load(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(Folder + name + ".png");
    }

    // ---- Rasterization -------------------------------------------------------------------------

    private static void Write(string name, int w, int h, Func<int, int, Color> pixel,
        int border, int? bottom = null, int? right = null, int? top = null,
        TextureWrapMode wrap = TextureWrapMode.Clamp)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = pixel(x, y);
        tex.SetPixels(px);
        tex.Apply();

        string path = Folder + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.alphaIsTransparency = true;
        ti.alphaSource = TextureImporterAlphaSource.FromInput;
        ti.mipmapEnabled = false;
        ti.wrapMode = wrap;
        ti.filterMode = FilterMode.Bilinear;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.spritePixelsPerUnit = 100f;
        ti.sRGBTexture = true;
        int l = border, b = bottom ?? border, r = right ?? border, t = top ?? border;
        ti.spriteBorder = new Vector4(l, b, r, t);
        var settings = new TextureImporterSettings();
        ti.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteGenerateFallbackPhysicsShape = false;
        ti.SetTextureSettings(settings);
        ti.SaveAndReimport();
    }

    private static Color White(float a) => new Color(1f, 1f, 1f, Mathf.Clamp01(a));

    /// <summary>Anti-aliased coverage for a signed distance (negative = inside).</summary>
    private static float Fill(float d) => Mathf.Clamp01(0.5f - d);

    /// <summary>Coverage of an inner stroke of width w along the shape edge.</summary>
    private static float Stroke(float d, float w) => Mathf.Clamp01(0.5f - d) - Mathf.Clamp01(0.5f - (d + w));

    private static Color Over(Color top, Color bottom)
    {
        float a = top.a + bottom.a * (1f - top.a);
        if (a <= 0.0001f) return new Color(0, 0, 0, 0);
        Color c = (top * top.a + bottom * bottom.a * (1f - top.a)) / a;
        c.a = a;
        return c;
    }

    /// <summary>Convex chamfered rect: cut at top-left and bottom-right corners. Pixel centers sampled.</summary>
    private static float ChamferSdf(int px, int py, float x0, float y0, float x1, float y1, float cut)
    {
        float x = px + 0.5f, y = py + 0.5f;
        const float inv = 0.70710678f;
        float d = Mathf.Max(Mathf.Max(x0 - x, x - x1), Mathf.Max(y0 - y, y - y1));
        d = Mathf.Max(d, (cut - ((x - x0) + (y1 - y))) * inv);   // top-left cut
        d = Mathf.Max(d, (cut - ((x1 - x) + (y - y0))) * inv);   // bottom-right cut
        return d;
    }

    private static float RoundRectSdf(int px, int py, float x0, float y0, float x1, float y1, float r)
    {
        float x = px + 0.5f, y = py + 0.5f;
        float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f;
        float hx = (x1 - x0) * 0.5f - r, hy = (y1 - y0) * 0.5f - r;
        float qx = Mathf.Abs(x - cx) - hx, qy = Mathf.Abs(y - cy) - hy;
        float outside = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude;
        return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
    }

    private static float DiamondSdf(int px, int py, float cx, float cy, float r)
    {
        float x = px + 0.5f, y = py + 0.5f;
        return (Mathf.Abs(x - cx) + Mathf.Abs(y - cy) - r) * 0.70710678f;
    }

    private static float SegmentSdf(int px, int py, float ax, float ay, float bx, float by)
    {
        Vector2 p = new Vector2(px + 0.5f, py + 0.5f), a = new Vector2(ax, ay), b = new Vector2(bx, by);
        Vector2 pa = p - a, ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
        return (pa - ba * h).magnitude;
    }
}
