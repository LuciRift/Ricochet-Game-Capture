using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Player builds.
///   Menu: RGC -> Build Windows (x64) / Build Linux (x64)
///   Command line: Unity.exe -batchmode -quit -projectPath . -executeMethod RgcBuild.BuildWindows
///   Release (used by release.ps1): -executeMethod RgcBuild.BuildRelease -rgcVersion 0.1.0
///     builds Windows to Build/Release/Windows and Linux to Build/Release/Linux, stamped with that version.
/// </summary>
public static class RgcBuild
{
    private const string OutputDir = "Build/Windows";
    private const string LinuxOutputDir = "Build/Linux";
    private const string ReleaseDir = "Build/Release";
    public const string LinuxExecutable = "RicochetGameCapture.x86_64";

    [MenuItem("RGC/Build Windows (x64)")]
    public static void BuildWindows()
    {
        bool ok = Build(BuildTarget.StandaloneWindows64, OutputDir, PlayerSettings.productName + ".exe", clean: false);
        ExitOnFailure(ok);
    }

    [MenuItem("RGC/Build Linux (x64)")]
    public static void BuildLinux()
    {
        bool ok = Build(BuildTarget.StandaloneLinux64, LinuxOutputDir, LinuxExecutable, clean: false);
        ExitOnFailure(ok);
    }

    /// <summary>Clean Windows + Linux builds for a release, with the version from -rgcVersion.</summary>
    public static void BuildRelease()
    {
        string version = GetArg("-rgcVersion");
        string original = PlayerSettings.bundleVersion;
        bool ok = false;
        try
        {
            if (!string.IsNullOrEmpty(version)) PlayerSettings.bundleVersion = version;
            Debug.Log($"[RGC Build] Release build, version {PlayerSettings.bundleVersion}");

            ok = Build(BuildTarget.StandaloneWindows64, ReleaseDir + "/Windows", PlayerSettings.productName + ".exe", clean: true)
                 && Build(BuildTarget.StandaloneLinux64, ReleaseDir + "/Linux", LinuxExecutable, clean: true);
        }
        finally
        {
            // Leave ProjectSettings exactly as committed.
            PlayerSettings.bundleVersion = original;
            AssetDatabase.SaveAssets();
        }
        ExitOnFailure(ok);
    }

    private static bool Build(BuildTarget target, string dir, string fileName, bool clean)
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
        {
            Debug.LogError($"[RGC Build] {target} support is not installed. Add it in Unity Hub (Installs > 6000.7.0f1 > Add modules).");
            return false;
        }

        if (clean && Directory.Exists(dir)) Directory.Delete(dir, true);
        Directory.CreateDirectory(dir);

        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        string path = Path.Combine(dir, fileName);
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = path,
            target = target,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.None
        });

        BuildSummary summary = report.summary;
        Debug.Log($"[RGC Build] {target} {summary.result}: {path} ({summary.totalSize / (1024 * 1024)} MB, {summary.totalErrors} errors, {summary.totalWarnings} warnings)");
        return summary.result == BuildResult.Succeeded;
    }

    private static void ExitOnFailure(bool ok)
    {
        if (Application.isBatchMode && !ok) EditorApplication.Exit(1);
    }

    private static string GetArg(string name)
    {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
        }
        return null;
    }
}
