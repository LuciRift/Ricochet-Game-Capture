using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-shot LuciRift UI pipeline: sprites, fonts, Retro panel, localization wiring, SampleScene theme,
/// FirstLaunch wizard, build order. Menu: RGC -> Theme -> Run Full Pipeline.
/// Batch: -executeMethod RgcPipeline.RunAll (themes only) or RgcPipeline.RunAllAndBuild.
/// </summary>
public static class RgcPipeline
{
    private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
    private const string FirstLaunchScenePath = "Assets/Scenes/FirstLaunch.unity";

    [MenuItem("RGC/Theme/Run Full Pipeline")]
    public static void RunAll()
    {
        Step("Generate sprites", RgcSpriteGenerator.GenerateAll);
        Step("Create fonts", RgcFontSetup.CreateAll);
        Step("Build Retro Support UI", RetroSupportSceneBuilder.BuildRetroSupportUI);
        Step("Wire SampleScene localization", LocalizationSceneBuilder.WireSampleSceneLocalization);
        Step("Theme SampleScene", () =>
        {
            RgcUiKit.Styled.Clear(); RgcUiKit.Skipped.Clear(); RgcUiKit.ClearCache();
            RgcThemeApplier.ApplySampleScene();
        });
        Step("Build FirstLaunch wizard", FirstLaunchSceneBuilder.BuildFirstLaunchUI);
        Step("Theme FirstLaunch", RgcThemeApplier.ApplyFirstLaunchScene);
        Step("Build order", SetBuildOrder);
        RgcThemeApplier.WriteReport();
        AssetDatabase.SaveAssets();
        Debug.Log("[RGC Pipeline] Done.");
    }

    public static void RunAllAndBuild()
    {
        RunAll();
        RgcBuild.BuildWindows();
    }

    private static void SetBuildOrder()
    {
        var scenes = new List<EditorBuildSettingsScene>();
        if (File.Exists(FirstLaunchScenePath)) scenes.Add(new EditorBuildSettingsScene(FirstLaunchScenePath, true));
        scenes.Add(new EditorBuildSettingsScene(SampleScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static void Step(string name, System.Action action)
    {
        Debug.Log($"[RGC Pipeline] >> {name}");
        try
        {
            action();
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[RGC Pipeline] Step '{name}' failed: {ex}");
            if (Application.isBatchMode) EditorApplication.Exit(2);
            throw;
        }
    }
}
