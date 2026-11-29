using System;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public sealed class WorkstationPreferences
{
    private const string Key = "Overworking.Preferences.v1";
    public const string LanguageKey = "Overworking.Language";
    public int width, height, quality, frameRate, volume, sensitivity;
    public bool fullscreen, shadows, ssao, post, glow, grain, invert, russian;

    public static float LookScale { get; private set; } = 1f;
    public static float VerticalDirection { get; private set; } = 1f;

    public static WorkstationPreferences Defaults()
    {
        return new WorkstationPreferences {
            width = Display.main.systemWidth, height = Display.main.systemHeight,
            fullscreen = true, quality = QualitySettings.names.Length - 1, frameRate = 0,
            volume = 100, sensitivity = 100, shadows = true, post = true
        };
    }

    public static WorkstationPreferences Read()
    {
        var p = Defaults();
        p.width = Screen.width;
        p.height = Screen.height;
        p.fullscreen = Screen.fullScreen;
        p.quality = QualitySettings.GetQualityLevel();
        p.shadows = QualitySettings.shadows != ShadowQuality.Disable;
        p.frameRate = QualitySettings.vSyncCount > 0 ? 0 : Application.targetFrameRate;
        if (PlayerPrefs.HasKey(Key)) JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(Key), p);
        p.russian = PlayerPrefs.GetString(LanguageKey, "en") == "ru";
        return p;
    }

    public void Commit()
    {
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
        PlayerPrefs.SetString(LanguageKey, russian ? "ru" : "en");
        GameText.Russian = russian;
        PlayerPrefs.Save();
        Apply();
    }

    private void Apply()
    {
        if (width > 0 && height > 0 && (Screen.width != width || Screen.height != height || Screen.fullScreen != fullscreen))
            Screen.SetResolution(width, height, fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        int level = Mathf.Clamp(quality, 0, QualitySettings.names.Length - 1);
        if (level != QualitySettings.GetQualityLevel()) QualitySettings.SetQualityLevel(level);
        if (!shadows) QualitySettings.shadows = ShadowQuality.Disable;
        else if (QualitySettings.shadows == ShadowQuality.Disable) QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.vSyncCount = frameRate == 0 ? 1 : 0;
        Application.targetFrameRate = frameRate > 0 ? frameRate : -1;
        AudioListener.volume = Mathf.Clamp01(volume / 100f);
        LookScale = Mathf.Clamp(sensitivity, 25, 200) / 100f;
        VerticalDirection = invert ? -1f : 1f;
        ApplyEffects(SceneManager.GetActiveScene());
    }

    private void ApplyEffects(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
        foreach (var camera in root.GetComponentsInChildren<Camera>(true))
        {
            if (!camera.CompareTag("MainCamera") && camera.name != "MainMenuCamera") continue;
            var effect = camera.GetComponent<WorkstationImageEffects>();
            if (!effect && (ssao || (post && (glow || grain)))) effect = camera.gameObject.AddComponent<WorkstationImageEffects>();
            if (effect) effect.Configure(ssao, post && glow, post && grain);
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
