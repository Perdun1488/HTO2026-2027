using System;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public sealed class WorkstationPreferences
{
    private const string Key = "Overworking.Preferences.v1";
    public const string LanguageKey = "Overworking.Language";
    public int width, height, quality, frameRate, volume, sensitivity;
    public int environmentVolume, interfaceVolume;
    public int displayMode;
    public bool shadows, ssao, post, glow, grain, invert, russian, volumetric;
    // Kept for reading saved settings made before the display-mode selector.
    public bool fullscreen;

    public static float LookScale { get; private set; } = 1f;
    public static float VerticalDirection { get; private set; } = 1f;

    public static WorkstationPreferences Defaults()
    {
        return new WorkstationPreferences {
            width = 1920, height = 1080, displayMode = (int)FullScreenMode.FullScreenWindow,
            quality = QualitySettings.names.Length - 1, frameRate = 0,
            volume = 100, environmentVolume = 100, interfaceVolume = 100,
            sensitivity = 100, shadows = true, post = true, volumetric = true
        };
    }

    public static WorkstationPreferences Read()
    {
        var p = Defaults();
        p.width = Screen.width;
        p.height = Screen.height;
        p.fullscreen = Screen.fullScreen;
        p.displayMode = (int)Screen.fullScreenMode;
        p.quality = QualitySettings.GetQualityLevel();
        p.shadows = QualitySettings.shadows != ShadowQuality.Disable;
        p.frameRate = QualitySettings.vSyncCount > 0 ? 0 : Application.targetFrameRate;
        if (PlayerPrefs.HasKey(Key))
        {
            p.displayMode = -1;
            try { JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(Key), p); }
            catch (ArgumentException) { p = Defaults(); }
            if (p.displayMode < 0)
                p.displayMode = (int)(p.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }
        if (p.displayMode == (int)FullScreenMode.MaximizedWindow)
            p.displayMode = (int)FullScreenMode.Windowed;
        p.russian = PlayerPrefs.GetString(LanguageKey, "en") == "ru";
        return p;
    }

    public void Commit()
    {
        fullscreen = displayMode != (int)FullScreenMode.Windowed;
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
        PlayerPrefs.SetString(LanguageKey, russian ? "ru" : "en");
        GameText.Russian = russian;
        PlayerPrefs.Save();
        Apply();
    }

    private void Apply()
    {
        var mode = (FullScreenMode)displayMode;
        if (width > 0 && height > 0 && (Screen.width != width || Screen.height != height || Screen.fullScreenMode != mode))
            Screen.SetResolution(width, height, mode);
        int level = Mathf.Clamp(quality, 0, QualitySettings.names.Length - 1);
        if (level != QualitySettings.GetQualityLevel()) QualitySettings.SetQualityLevel(level);
        if (!shadows) QualitySettings.shadows = ShadowQuality.Disable;
        else if (QualitySettings.shadows == ShadowQuality.Disable) QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.vSyncCount = frameRate == 0 ? 1 : 0;
        Application.targetFrameRate = frameRate > 0 ? frameRate : -1;
        AudioListener.volume = Mathf.Clamp01(volume / 100f);
        LookScale = Mathf.Clamp(sensitivity, 10, 200) / 100f;
        VerticalDirection = invert ? -1f : 1f;
        var scene = SceneManager.GetActiveScene();
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var audio in root.GetComponentsInChildren<GameAudio>(true))
                audio.ApplyLevels(Mathf.Clamp01(environmentVolume / 100f), Mathf.Clamp01(interfaceVolume / 100f));
            foreach (var renderer in root.GetComponentsInChildren<VolumetricLightRenderer>(true))
                renderer.enabled = volumetric;
        }
        ApplyEffects(scene);
    }

    private void ApplyEffects(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
        foreach (var camera in root.GetComponentsInChildren<Camera>(true))
        {
            if (!camera.CompareTag("MainCamera") && camera.name != "MainMenuCamera" && camera.name != "MenuCamera") continue;
            var effect = camera.GetComponent<WorkstationImageEffects>();
            if (!effect && post && (ssao || glow || grain)) effect = camera.gameObject.AddComponent<WorkstationImageEffects>();
            if (effect) effect.Configure(post && ssao, post && glow, post && grain);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        GameText.Russian = PlayerPrefs.GetString(LanguageKey, "en") == "ru";
        LookScale = VerticalDirection = 1f;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (PlayerPrefs.HasKey(Key)) Read().Apply();
    }
}
