using TMPro;
using UnityEngine;

public class UpdateBox : MonoBehaviour
{
    public GitHubUpdateChecker gitHubUpdateChecker;
    public TMP_Text versionText;

    public void OnEnable()
    {
        if (gitHubUpdateChecker != null && versionText != null)
        {
            string format = LocalizationManager.Get("update.version_transition", "{0}  \u203A  {1}");
            try
            {
                versionText.text = string.Format(format, gitHubUpdateChecker.getCurrentVersion(), gitHubUpdateChecker.latestVersion);
            }
            catch (System.FormatException)
            {
                versionText.text = $"{gitHubUpdateChecker.getCurrentVersion()}  \u203A  {gitHubUpdateChecker.latestVersion}";
            }
        }
        Cursor.visible = true;
    }

    public void onButtonClickClose()
    {
        closeUpdateWindow();
    }

    public void downloadFromGitHub()
    {
        Application.OpenURL("https://github.com/LuciRift/Ricochet-Game-Capture/releases");
    }

    public void downloadFromItchIo()
    {
        Application.OpenURL("https://github.com/LuciRift/Ricochet-Game-Capture/releases");
    }

    public void onButtonClickNeverCheckForUpdates()
    {
        if (gitHubUpdateChecker != null &&
            gitHubUpdateChecker.ricochetGameCaptureController != null &&
            gitHubUpdateChecker.ricochetGameCaptureController.saveSystem != null)
        {
            SaveSystem save = gitHubUpdateChecker.ricochetGameCaptureController.saveSystem;
            rgcSettings rgcSettings = save.getSetting();
            rgcSettings.checkForUpdates = false;
            save.setSetting(rgcSettings);
            save.saveSettingsToJson();
        }

        closeUpdateWindow();
        Debug.Log("[RGC Update] User disabled automatic update checks.");
    }

    public void closeUpdateWindow()
    {
        if (gitHubUpdateChecker != null && gitHubUpdateChecker.updateBox != null)
        {
            gitHubUpdateChecker.updateBox.SetActive(false);
        }
    }
}
