using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Networking;

[Serializable]
public class GitHubRelease
{
    public string tag_name;
}

public class GitHubUpdateChecker : MonoBehaviour
{
    [FormerlySerializedAs("videoGameCaptureController")] public RicochetGameCaptureController ricochetGameCaptureController;

    // Set by the build (PlayerSettings.bundleVersion; CI writes the release tag into it).
    private string currentVersion => Application.version;
    public string githubUser = "LuciRift";
    public string repoName = "Ricochet-Game-Capture";

    public string latestVersion;
    public GameObject updateBox;

    public IEnumerator CheckForUpdates()
    {
        yield return new WaitForSecondsRealtime(1f);

        if (ricochetGameCaptureController == null ||
            ricochetGameCaptureController.saveSystem == null ||
            !ricochetGameCaptureController.saveSystem.getSetting().checkForUpdates)
        {
            Debug.Log("[RGC Update] Automatic update check is disabled.");
            yield break;
        }

        string url = $"https://api.github.com/repos/{githubUser}/{repoName}/releases/latest";
        using (UnityWebRequest webRequest = UnityWebRequest.Get(url))
        {
            webRequest.timeout = 10;
            webRequest.SetRequestHeader("User-Agent", "Unity-Update-Checker");

            yield return webRequest.SendWebRequest();

            if (webRequest.result == UnityWebRequest.Result.Success)
            {
                GitHubRelease latestRelease = JsonUtility.FromJson<GitHubRelease>(webRequest.downloadHandler.text);
                if (latestRelease != null && !string.IsNullOrEmpty(latestRelease.tag_name))
                {
                    latestVersion = SanitizeVersionString(latestRelease.tag_name);

                    if (IsNewer(latestVersion, currentVersion))
                    {
                        Debug.Log($"[RGC Update] Update available! Current: {currentVersion}, Latest: {latestVersion}");
                        showUpdateBox(true);
                    }
                    else
                    {
                        Debug.Log($"[RGC Update] Up to date ({currentVersion}).");
                    }
                }
            }
            else
            {
                Debug.LogWarning("[RGC Update] Could not check for updates: " + webRequest.error);
            }
        }
    }

    private static string SanitizeVersionString(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "0.0.0";
        string cleaned = raw.Trim().TrimStart('v', 'V');
        int dashIndex = cleaned.IndexOf('-');
        if (dashIndex > 0)
        {
            cleaned = cleaned.Substring(0, dashIndex);
        }
        return cleaned;
    }

    public string getCurrentVersion()
    {
        return currentVersion;
    }

    public void showUpdateBox(bool show)
    {
        if (updateBox != null)
        {
            updateBox.SetActive(show);
        }
    }

    private static bool IsNewer(string latest, string current)
    {
        if (Version.TryParse(SanitizeVersionString(latest), out Version vLatest) &&
            Version.TryParse(SanitizeVersionString(current), out Version vCurrent))
        {
            return vLatest > vCurrent;
        }
        return false;
    }
}
