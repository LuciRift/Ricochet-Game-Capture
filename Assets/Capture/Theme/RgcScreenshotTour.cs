using System;
using System.Collections;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Automated UI screenshot tour for visual QA. Inactive unless the player is started with
///   -rgcShots "C:\path\to\output"   [-rgcLang de]
/// It walks every screen (first-launch wizard steps, side panel, card settings, video/audio adjustments,
/// retro settings, update popup, dropdown list, volume HUD, pause screen, hover/focus states),
/// saves a PNG of each and quits. It never changes saved settings on purpose.
/// </summary>
public class RgcScreenshotTour : MonoBehaviour
{
    private string _outDir;
    private string _lang;
    private int _index;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        string dir = GetArg("-rgcShots");
        if (string.IsNullOrEmpty(dir)) return;

        var go = new GameObject("RgcScreenshotTour");
        DontDestroyOnLoad(go);
        var tour = go.AddComponent<RgcScreenshotTour>();
        tour._outDir = dir;
        tour._lang = GetArg("-rgcLang");
        Directory.CreateDirectory(dir);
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

    private IEnumerator Start()
    {
        yield return WaitReal(2.5f);

        if (!string.IsNullOrEmpty(_lang))
        {
            LocalizationManager.SetLanguage(_lang, persistIfSettingsExist: false);
            yield return WaitReal(0.5f);
        }

        if (SceneManager.GetActiveScene().name == "FirstLaunch")
        {
            yield return FirstLaunchTour();
            // Finishing the wizard loads the main scene.
            yield return WaitReal(3.0f);
        }

        yield return MainSceneTour();

        Debug.Log($"[RGC Tour] Captured {_index} screenshot(s) to {_outDir}");
        Application.Quit();
    }

    private IEnumerator FirstLaunchTour()
    {
        var controller = FindAnyObjectByType<FirstLaunchController>();
        if (controller == null) yield break;

        yield return Shot("wizard_1_video");
        HoverFirst(controller.nextButton);
        yield return Shot("wizard_1_next_hover");
        Unhover(controller.nextButton);

        for (int step = 2; step <= 3; step++)
        {
            Click(controller.nextButton);
            yield return WaitReal(0.6f);
            yield return Shot($"wizard_{step}");
        }

        if (controller.audioOutputCustomButton != null)
        {
            Click(controller.audioOutputCustomButton);
            yield return WaitReal(0.4f);
            yield return Shot("wizard_3_custom");
        }

        Click(controller.nextButton); // Finish -> main scene
    }

    private IEnumerator MainSceneTour()
    {
        var rgc = FindAnyObjectByType<RicochetGameCaptureController>();
        if (rgc == null) yield break;

        rgc.openSettingsMenu(true);
        yield return WaitReal(0.8f);
        yield return Shot("main_panel");

        // Hover + keyboard focus states on the first panel buttons
        Button[] panelButtons = rgc.settingsMenu != null ? rgc.settingsMenu.GetComponentsInChildren<Button>(false) : new Button[0];
        if (panelButtons.Length > 0)
        {
            HoverFirst(panelButtons[0]);
            if (panelButtons.Length > 3) EventSystem.current?.SetSelectedGameObject(panelButtons[3].gameObject);
            yield return WaitReal(0.4f);
            yield return Shot("main_panel_hover_focus");
            Unhover(panelButtons[0]);
            EventSystem.current?.SetSelectedGameObject(null);
        }

        // Open the first dropdown list in the side panel
        TMP_Dropdown dd = rgc.settingsMenu != null ? rgc.settingsMenu.GetComponentInChildren<TMP_Dropdown>(false) : null;
        if (dd != null)
        {
            dd.Show();
            yield return WaitReal(0.5f);
            yield return Shot("main_dropdown_open");
            dd.Hide();
            yield return WaitReal(0.4f);
        }

        // Card settings panel
        var openCard = FindAnyObjectByType<OpenCaptureCardSettingsButton>(FindObjectsInactive.Include);
        if (openCard != null)
        {
            openCard.clickButton();
            yield return WaitReal(0.8f);
            yield return Shot("card_settings");
        }

        // Retro settings
        var retro = FindAnyObjectByType<RetroSettingsUIController>(FindObjectsInactive.Include);
        if (retro != null)
        {
            // The popup loop can close the card drawer; reopen it so the retro panel is on screen.
            ScreenAnimation drawer = retro.settingsRetroPanel != null && retro.settingsRetroPanel.transform.parent != null
                ? retro.settingsRetroPanel.transform.parent.GetComponent<ScreenAnimation>() : null;
            if (drawer != null && !drawer.IsOpen && openCard != null)
            {
                openCard.clickButton();
                yield return WaitReal(0.8f);
            }
            retro.OpenRetroSettings();
            yield return WaitReal(0.8f);
            yield return Shot("retro_settings");
            retro.CloseRetroSettings();
            yield return WaitReal(0.5f);
        }


        // Each custom settings popup (Video Adjustments, Audio Adjustments, Sample Rate, ...)
        var seenPopups = new System.Collections.Generic.HashSet<GameObject>();
        foreach (var mgr in FindObjectsByType<CustomSettingsManager>(FindObjectsInactive.Include))
        {
            if (mgr == null || mgr.settingsObject == null || !seenPopups.Add(mgr.settingsObject)) continue;
            if (mgr.gameObject.activeInHierarchy)
            {
                mgr.OnButtonSettingsMenuWithAnimation();
                yield return WaitReal(0.8f);
                yield return Shot("popup_" + Safe(mgr.settingsObject.name));
                mgr.CloseWithAnimation();
                yield return WaitReal(0.5f);
                continue;
            }

            ScreenAnimation popupAnim = mgr.settingsObject.GetComponent<ScreenAnimation>();
            Transform popupParent = mgr.settingsObject.transform.parent;
            if (popupAnim == null || popupParent == null || !popupParent.gameObject.activeInHierarchy) continue;
            popupAnim.show(true);
            yield return WaitReal(0.8f);
            yield return Shot("popup_" + Safe(mgr.settingsObject.name));
            popupAnim.show(false);
            yield return WaitReal(0.5f);
        }

        if (openCard != null)
        {
            openCard.CloseIfOpen();
            yield return WaitReal(0.5f);
        }

        // Update popup
        if (rgc.updateChecker != null && rgc.updateChecker.updateBox != null)
        {
            rgc.updateChecker.latestVersion = "0.1.0";
            rgc.updateChecker.showUpdateBox(true);
            yield return WaitReal(0.8f);
            yield return Shot("update_popup");
            rgc.updateChecker.showUpdateBox(false);
            yield return WaitReal(0.5f);
        }

        // Clean capture view (no signal) with the panel closed
        rgc.openSettingsMenu(false);
        StartCapture capture = FindAnyObjectByType<StartCapture>(FindObjectsInactive.Include);
        bool forcedNoSignal = false;
        if (capture != null && capture.noCaptureCardConnected != null && !capture.noCaptureCardConnected.activeSelf)
        {
            capture.noCaptureCardConnected.SetActive(true);
            forcedNoSignal = true;
        }
        yield return WaitReal(0.8f);
        yield return Shot("no_signal");
        if (forcedNoSignal) capture.noCaptureCardConnected.SetActive(false);

        // Volume HUD
        if (rgc.volumeBarManager != null)
        {
            rgc.volumeBarManager.updateVolumeBar();
            yield return WaitReal(0.5f);
            yield return Shot("volume_hud");
        }

        // Pause screen
        if (rgc.pauseScreen != null)
        {
            yield return WaitReal(2.5f);
            rgc.pauseScreen.SetActive(true);
            yield return WaitReal(0.8f);
            yield return Shot("pause_screen");
            rgc.pauseScreen.SetActive(false);
        }
    }

    private IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        _index++;
        string file = Path.Combine(_outDir, $"{_index:00}_{name}.png");
        ScreenCapture.CaptureScreenshot(file);
        yield return WaitReal(0.3f);
    }

    private static IEnumerator WaitReal(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
    }

    private static void Click(Button button)
    {
        if (button != null && button.isActiveAndEnabled && button.interactable) button.onClick.Invoke();
    }

    private static void HoverFirst(Selectable s)
    {
        if (s == null || EventSystem.current == null) return;
        ExecuteEvents.Execute(s.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerEnterHandler);
    }

    private static void Unhover(Selectable s)
    {
        if (s == null || EventSystem.current == null) return;
        ExecuteEvents.Execute(s.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerExitHandler);
    }

    private static string Safe(string s)
    {
        foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
        return s.Trim().Replace(' ', '_').Replace("(", "").Replace(")", "").Replace("'", "");
    }
}
