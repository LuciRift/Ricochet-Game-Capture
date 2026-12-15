using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Builds the Windows player. Menu: RGC -> Build Windows (x64).
/// Command line: Unity.exe -batchmode -quit -projectPath . -executeMethod RgcBuild.BuildWindows
/// </summary>
public static class RgcBuild
{
    private const string OutputDir = "Build/Windows";

    [MenuItem("RGC/Build Windows (x64)")]
    public static void BuildWindows()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        string exePath = Path.Combine(OutputDir, PlayerSettings.productName + ".exe");

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = exePath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;
        Debug.Log($"[RGC Build] {summary.result}: {exePath} ({summary.totalSize / (1024 * 1024)} MB, {summary.totalErrors} errors, {summary.totalWarnings} warnings)");

        if (Application.isBatchMode && summary.result != BuildResult.Succeeded)
        {
            EditorApplication.Exit(1);
        }
    }
}
