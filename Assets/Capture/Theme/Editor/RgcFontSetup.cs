using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// Creates the TextMeshPro SDF font assets for the LuciRift type system:
///   Russo One (display) + Chakra Petch Medium / SemiBold / Bold (UI).
/// Atlases are pre-populated with Latin + German glyphs and stay dynamic for anything else,
/// with Liberation Sans as fallback. Also creates a blue-glow material preset for display text.
/// Menu: RGC -> Theme -> Create Fonts
/// </summary>
public static class RgcFontSetup
{
    private const string Charset =
        " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
        "ÄÖÜäöüßÉÈÊÀÂÇéèêàâçÑñ€£¥•·–—…×°±²³©®™‹›«»„“”‘’";

    [MenuItem("RGC/Theme/Create Fonts")]
    public static void CreateAll()
    {
        TMP_FontAsset fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RgcTheme.FontFallbackPath);

        TMP_FontAsset display = Create("RussoOne-Regular.ttf", RgcTheme.FontDisplayPath, 56, 10, fallback);
        TMP_FontAsset body = Create("ChakraPetch-Medium.ttf", RgcTheme.FontBodyPath, 52, 7, fallback);
        TMP_FontAsset semi = Create("ChakraPetch-SemiBold.ttf", RgcTheme.FontSemiBoldPath, 52, 7, fallback);
        TMP_FontAsset bold = Create("ChakraPetch-Bold.ttf", RgcTheme.FontBoldPath, 52, 7, fallback);

        // Real weights for <b> / FontStyles.Bold and <font-weight=600>
        SetWeight(body, 6, semi);
        SetWeight(body, 7, bold);
        SetWeight(semi, 7, bold);

        if (display != null) CreateGlowMaterial(display);

        AssetDatabase.SaveAssets();
        Debug.Log("[RGC Theme] Font assets ready in " + RgcTheme.FontFolder);
    }

    private static void SetWeight(TMP_FontAsset asset, int weightIndex, TMP_FontAsset typeface)
    {
        if (asset == null || typeface == null) return;
        var so = new SerializedObject(asset);
        SerializedProperty table = so.FindProperty("m_FontWeightTable");
        if (table == null) { Debug.LogWarning("[RGC Theme] Font weight table not found on " + asset.name); return; }
        if (table.arraySize < 10) table.arraySize = 10;
        SerializedProperty regular = table.GetArrayElementAtIndex(weightIndex).FindPropertyRelative("regularTypeface");
        if (regular != null) regular.objectReferenceValue = typeface;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(asset);
    }

    private static TMP_FontAsset Create(string ttfName, string assetPath, int samplingSize, int padding, TMP_FontAsset fallback)
    {
        Font source = AssetDatabase.LoadAssetAtPath<Font>(RgcTheme.FontFolder + ttfName);
        if (source == null)
        {
            Debug.LogError("[RGC Theme] Missing font file " + RgcTheme.FontFolder + ttfName);
            return null;
        }

        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (existing != null)
        {
            // Keep the asset (and its GUID); just make sure glyphs + fallback are present.
            existing.TryAddCharacters(Charset, out _);
            ApplyFallback(existing, fallback);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(source, samplingSize, padding, GlyphRenderMode.SDFAA,
            1024, 1024, AtlasPopulationMode.Dynamic, false);
        string baseName = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        fa.name = baseName;
        AssetDatabase.CreateAsset(fa, assetPath);

        fa.atlasTextures[0].name = baseName + " Atlas";
        AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        fa.material.name = baseName + " Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);

        fa.TryAddCharacters(Charset, out string missing);
        if (!string.IsNullOrEmpty(missing)) Debug.Log($"[RGC Theme] {baseName}: glyphs served by fallback: {missing}");
        ApplyFallback(fa, fallback);

        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        return fa;
    }

    private static void ApplyFallback(TMP_FontAsset fa, TMP_FontAsset fallback)
    {
        if (fallback == null) return;
        if (fa.fallbackFontAssetTable == null) fa.fallbackFontAssetTable = new List<TMP_FontAsset>();
        if (!fa.fallbackFontAssetTable.Contains(fallback)) fa.fallbackFontAssetTable.Add(fallback);
    }

    private static void CreateGlowMaterial(TMP_FontAsset display)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(RgcTheme.FontDisplayGlowPath);
        bool isNew = mat == null;
        if (isNew) mat = new Material(display.material);
        else mat.CopyPropertiesFromMaterial(display.material);

        mat.name = "RussoOne SDF Glow";
        mat.EnableKeyword("UNDERLAY_ON");
        mat.SetColor("_UnderlayColor", RgcTheme.WithAlpha(RgcTheme.AccentHover, 0.75f));
        mat.SetFloat("_UnderlayOffsetX", 0f);
        mat.SetFloat("_UnderlayOffsetY", 0f);
        mat.SetFloat("_UnderlayDilate", 0.25f);
        mat.SetFloat("_UnderlaySoftness", 0.85f);

        if (isNew) AssetDatabase.CreateAsset(mat, RgcTheme.FontDisplayGlowPath);
        EditorUtility.SetDirty(mat);
    }
}
