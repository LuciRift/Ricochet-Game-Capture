using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Serialization;

[Serializable]
public class rgcSettings
{
    public string captureCardName = "No Capture Card";
    public float fps = 60f;
    public string aspectRatio = "16:9";
    public int resolutionHight = 1080;
    public int resolutionWight = 1920;

    public string audioInput = "";
    public string audioOutput = "";
    public float audioVolume = 1f;
    public float audioLatency = 0.08f;
    public float audioBufferSize = 1.0f;
    public bool restartAudio = true;
    public float autoRestartAudioEverySeconds = 1800f;
    public int savedAudioAPI = 0;

    public int lastRangeMode = 0;
    public float lastBrightness = 0f;
    public float lastContrast = 1f;
    public float lastSaturation = 1f;

    public bool settingsOpen = true;
    public bool checkForUpdates = true;

    // UI language code (e.g. "en", "de"); empty means use the default language.
    public string language = "";

    // Accessibility: collapse UI slide/scale animations into short fades.
    public bool reduceMotion = false;
}

public class SaveSystem : MonoBehaviour
{
    private string _filePath;
    private rgcSettings _loadedSettings;
    private bool _isLoaded;

    public bool HasExistingSettingsFile { get; private set; }

    [FormerlySerializedAs("vgcc")] public RicochetGameCaptureController rgcc;

    void Start()
    {
        EnsureLoaded();
    }

    private string GetSettingsFilePath()
    {
        if (!string.IsNullOrEmpty(_filePath))
        {
            return _filePath;
        }

        string baseDir = (rgcc != null && !string.IsNullOrEmpty(rgcc.applicationPath))
            ? rgcc.applicationPath
            : Application.persistentDataPath;

        _filePath = Path.Combine(baseDir, "Settings.json");
        return _filePath;
    }

    public void EnsureLoaded()
    {
        if (_isLoaded && _loadedSettings != null)
        {
            return;
        }
        loadSettings();
    }

    public void loadSettings()
    {
        string path = GetSettingsFilePath();
        HasExistingSettingsFile = File.Exists(path);

        if (HasExistingSettingsFile)
        {
            try
            {
                string json = File.ReadAllText(path);
                rgcSettings parsed = JsonUtility.FromJson<rgcSettings>(json);
                if (parsed != null)
                {
                    _loadedSettings = parsed;
                    _isLoaded = true;
                    RgcTheme.ReduceMotion = parsed.reduceMotion;
                    Debug.Log($"[RGC Settings] Loaded Settings.json from: {path}");
                    return;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[RGC Settings] Failed to parse Settings.json ({ex.Message}). Falling back to defaults.");
            }
        }
        else
        {
            Debug.Log("[RGC Settings] No Settings.json found. Using default settings.");
        }

        _loadedSettings = new rgcSettings();
        _isLoaded = true;
    }

    public void applySettings()
    {
        EnsureLoaded();
        if (rgcc == null || _loadedSettings == null) return;

        Debug.Log("[RGC Settings] Applying saved settings atomically...");

        // 1. Apply Video Capture ONCE (prevents 3x WebCamTexture recreation & VRAM leaks on startup)
        if (rgcc.startCapture != null)
        {
            if (rgcc.startCapture.aspectRatioDropdown != null)
            {
                rgcc.startCapture.aspectRatioDropdown.selectedAspectRatio =
                    string.IsNullOrEmpty(_loadedSettings.aspectRatio) ? "16:9" : _loadedSettings.aspectRatio;
            }

            rgcc.startCapture.ApplyCaptureSettings(
                _loadedSettings.captureCardName,
                _loadedSettings.resolutionWight,
                _loadedSettings.resolutionHight,
                _loadedSettings.fps);
        }

        // 2. Apply Shader Color Settings ONCE
        if (rgcc.colorController != null)
        {
            rgcc.colorController.ApplyColorSettings(
                _loadedSettings.lastRangeMode,
                _loadedSettings.lastBrightness,
                _loadedSettings.lastContrast,
                _loadedSettings.lastSaturation);
        }

        // 3. Apply FMOD Audio Settings ONCE (output device first, then single capture start)
        if (rgcc.audioPureFMOD != null)
        {
            List<string> outputs = rgcc.audioPureFMOD.getOutputSources();
            int outputIndex = !string.IsNullOrEmpty(_loadedSettings.audioOutput)
                ? outputs.IndexOf(_loadedSettings.audioOutput)
                : -1;

            List<string> inputs = rgcc.audioPureFMOD.getAudioSources();
            int inputIndex = (!string.IsNullOrEmpty(_loadedSettings.audioInput) && _loadedSettings.audioInput != "No Audio Input")
                ? inputs.IndexOf(_loadedSettings.audioInput)
                : -1;

            rgcc.audioPureFMOD.ApplyAudioConfig(
                outputIndex,
                inputIndex,
                _loadedSettings.audioLatency,
                _loadedSettings.audioBufferSize,
                _loadedSettings.audioVolume);
        }
    }

    public void saveSettingsToJson()
    {
        EnsureLoaded();
        if (rgcc == null || _loadedSettings == null) return;

        // Save capture settings if a card is active, otherwise preserve resolution/FPS and record "No Capture Card"
        if (rgcc.startCapture != null)
        {
            if (rgcc.startCapture.webCameraTexture != null)
            {
                _loadedSettings.captureCardName = rgcc.startCapture.webCameraTexture.deviceName;
                _loadedSettings.fps = rgcc.startCapture.targetFPSFloat > 0f
                    ? rgcc.startCapture.targetFPSFloat
                    : rgcc.startCapture.webCameraTexture.requestedFPS;
                _loadedSettings.resolutionWight = rgcc.startCapture.webCameraTexture.requestedWidth;
                _loadedSettings.resolutionHight = rgcc.startCapture.webCameraTexture.requestedHeight;
            }
            else
            {
                _loadedSettings.captureCardName = "No Capture Card";
                if (rgcc.startCapture.targetFPSFloat > 0f)
                {
                    _loadedSettings.fps = rgcc.startCapture.targetFPSFloat;
                }
                if (rgcc.startCapture.requestedWidth > 0 && rgcc.startCapture.requestedHeight > 0)
                {
                    _loadedSettings.resolutionWight = rgcc.startCapture.requestedWidth;
                    _loadedSettings.resolutionHight = rgcc.startCapture.requestedHeight;
                }
            }

            if (rgcc.startCapture.aspectRatioDropdown != null)
            {
                _loadedSettings.aspectRatio = rgcc.startCapture.aspectRatioDropdown.selectedAspectRatio;
            }
        }

        if (rgcc.colorController != null)
        {
            _loadedSettings.lastRangeMode = rgcc.colorController.lastRangeMode;
            _loadedSettings.lastContrast = rgcc.colorController.lastContrast;
            _loadedSettings.lastBrightness = rgcc.colorController.lastBrightness;
            _loadedSettings.lastSaturation = rgcc.colorController.lastSaturation;
        }

        if (rgcc.audioPureFMOD != null)
        {
            _loadedSettings.audioLatency = rgcc.audioPureFMOD.targetLatencySeconds;
            _loadedSettings.audioBufferSize = rgcc.audioPureFMOD.bufferSizeSeconds;
            _loadedSettings.audioInput = rgcc.audioPureFMOD.lastUsedAudioSource ?? string.Empty;
            _loadedSettings.audioVolume = rgcc.audioPureFMOD.volume;
            _loadedSettings.audioOutput = rgcc.audioPureFMOD.lastUsedAudioOutput ?? string.Empty;
        }

        _loadedSettings.settingsOpen = rgcc.getSettingsMenuOpen();

        try
        {
            string path = GetSettingsFilePath();
            string json = JsonUtility.ToJson(_loadedSettings);
            File.WriteAllText(path, json);
            HasExistingSettingsFile = true;
            Debug.Log($"[RGC Settings] Saved settings to {path}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[RGC Settings] Failed to write Settings.json: {ex.Message}");
        }
    }

    private void OnApplicationQuit()
    {
        saveSettingsToJson();
    }

    public rgcSettings getSetting()
    {
        EnsureLoaded();
        return _loadedSettings;
    }

    public void setSetting(rgcSettings settings)
    {
        if (settings != null)
        {
            _loadedSettings = settings;
            _isLoaded = true;
        }
    }

    public bool settingsExist()
    {
        return File.Exists(GetSettingsFilePath());
    }
}
