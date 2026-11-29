using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MainMenuController : MonoBehaviour
{
    public Canvas menu, settings;
    public Text newGame, openSettings, exit;
    [SerializeField] private RectTransform monitorScreen;
    [Header("Settings camera flight")]
    [SerializeField] private AnimationClip settingsFlight;
    [Tooltip("Optional camera destination. When empty, frame the object named Monitor.")]
    [SerializeField] private Transform settingsView;
    [SerializeField, Range(0f, 1f)] private float flightProgress;
    private Camera menuCamera;
    private Pose overview, closeup;
    private float flightTime;
    private bool travelling, opening;
    private bool loading;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterMenu()
    {
        SceneManager.sceneLoaded -= AttachMenu;
        SceneManager.sceneLoaded += AttachMenu;
    }

    private static void AttachMenu(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "MainMenu") return;
        Canvas host = null;
        bool alreadyAttached = false;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.GetComponentInChildren<MainMenuController>(true)) alreadyAttached = true;
            foreach (var canvas in root.GetComponentsInChildren<Canvas>(true))
                if (canvas.name == "MenuCanvas" && !canvas.GetComponentInParent<MainMenuController>())
                    if (!host || canvas.GetComponentInParent<Camera>()) host = canvas;
        }
        if (!alreadyAttached && !host)
        {
            host = new GameObject("MenuCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            SceneManager.MoveGameObjectToScene(host.gameObject, scene);
            host.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = host.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.75f;
        }
        if (!alreadyAttached)
            Instantiate(Resources.Load<GameObject>("MainMenuInterface"), host.transform, false);
        if (!FindObjectOfType<EventSystem>())
        {
            var events = new GameObject("Menu EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            SceneManager.MoveGameObjectToScene(events, scene);
        }
    }

    private void Start()
    {
        menuCamera = GetComponentInParent<Camera>() ?? GetComponentInParent<Canvas>().rootCanvas.worldCamera;
        if (!menuCamera)
            foreach (var root in gameObject.scene.GetRootGameObjects())
                foreach (var candidate in root.GetComponentsInChildren<Camera>())
                    if (candidate.name == "MainMenuCamera") menuCamera = candidate;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        settings.gameObject.SetActive(false);
        if (monitorScreen)
        {
            var rect = (RectTransform)settings.transform;
            rect.SetParent(monitorScreen, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
            rect.anchoredPosition3D = Vector3.back * 0.5f;
            monitorScreen.GetComponentInParent<Canvas>().worldCamera = menuCamera;
            settings.worldCamera = menuCamera;
        }
        settings.GetComponent<CrtSettingsPanel>().SetOwner(this);
        RefreshLanguage();
    }

    public void NewGame()
    {
        if (loading || travelling || settings.gameObject.activeSelf) return;
        loading = true;
        SceneManager.LoadSceneAsync("Game");
    }

    public void Settings()
    {
        if (loading || travelling || settings.gameObject.activeSelf) return;
        if (!menuCamera || !settingsFlight || !TryGetCloseup(out closeup))
        {
            ShowSettings(true);
            return;
        }
        overview = new Pose(menuCamera.transform.position, menuCamera.transform.rotation);
        flightTime = 0f;
        BeginFlight(true);
    }

    private bool TryGetCloseup(out Pose pose)
    {
        if (settingsView)
        {
            pose = new Pose(settingsView.position, settingsView.rotation);
            return true;
        }
        if (monitorScreen && menuCamera)
        {
            var corners = new Vector3[4];
            monitorScreen.GetWorldCorners(corners);
            Vector3 up = corners[1] - corners[0], right = corners[3] - corners[0];
            Vector3 forward = Vector3.Cross(right, up).normalized;
            Vector3 center = (corners[0] + corners[2]) * 0.5f;
            float halfHeight = Mathf.Max(up.magnitude, right.magnitude / menuCamera.aspect) * 0.5f;
            float distance = Mathf.Max(menuCamera.nearClipPlane + 0.05f,
                1.16f * halfHeight / Mathf.Tan(menuCamera.fieldOfView * 0.5f * Mathf.Deg2Rad));
            pose = new Pose(center - forward * distance, Quaternion.LookRotation(forward, up));
            return true;
        }
        foreach (var root in gameObject.scene.GetRootGameObjects())
        foreach (var target in root.GetComponentsInChildren<Transform>())
        {
            if (!string.Equals(target.name, "Monitor", System.StringComparison.OrdinalIgnoreCase)) continue;
            var mesh = target.GetComponentInChildren<Renderer>();
            Vector3 center = mesh ? mesh.bounds.center : target.position;
            Vector3 direction = center - menuCamera.transform.position;
            float distance = direction.magnitude;
            if (distance < 0.01f) continue;
            float radius = mesh ? mesh.bounds.extents.magnitude : distance * 0.15f;
            float framing = radius / Mathf.Sin(menuCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float gap = Mathf.Min(distance, Mathf.Max(menuCamera.nearClipPlane + radius, framing));
            pose = new Pose(center - direction.normalized * gap, Quaternion.LookRotation(direction, menuCamera.transform.up));
            return true;
        }
        pose = default;
        return false;
    }

    public void Back()
    {
        if (loading || travelling || !settings.gameObject.activeSelf) return;
        if (flightTime > 0f && menuCamera) BeginFlight(false);
        else ShowSettings(false);
    }

    private void BeginFlight(bool toSettings)
    {
        opening = toSettings;
        travelling = true;
        menu.gameObject.SetActive(false);
        settings.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (!travelling) return;
        float end = opening ? settingsFlight.length : 0f;
        flightTime = Mathf.MoveTowards(flightTime, end, Time.unscaledDeltaTime);
        settingsFlight.SampleAnimation(gameObject, flightTime);
        var t = flightTime == 0f ? 0f : flightProgress;
        menuCamera.transform.SetPositionAndRotation(Vector3.Lerp(overview.position, closeup.position, t),
            Quaternion.Slerp(overview.rotation, closeup.rotation, t));
        if (flightTime != end) return;
        travelling = false;
        ShowSettings(opening);
    }

    private void ShowSettings(bool show)
    {
        if (loading) return;
        menu.gameObject.SetActive(!show);
        settings.gameObject.SetActive(show);
    }

    public void RefreshLanguage()
    {
        bool ru = PlayerPrefs.GetString(WorkstationPreferences.LanguageKey, "en") == "ru";
        newGame.text = ru ? "Новая игра" : "New Game";
        openSettings.text = ru ? "Настройки" : "Settings";
        exit.text = ru ? "Выход" : "Exit";
    }

    public void Exit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
