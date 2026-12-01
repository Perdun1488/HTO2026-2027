using UnityEngine;

public class CameraZooming : MonoBehaviour
{
    [Header("UI canvases")]
    public GameObject worldCanvas;
    public GameObject screenCanvas;
    [SerializeField] private RectTransform worldMonitorSurface;
    [SerializeField] private DesktopManager desktop;

    private System.Action zoomOutComplete;
    public bool IsZoomingOut => zoomOutComplete != null;

    void Start()
    {
        if (screenCanvas != null) screenCanvas.SetActive(false);
        if (worldMonitorSurface && desktop) WorldTaskbar.Attach(worldMonitorSurface, desktop);
    }

    public void OnZoomInFinished()
    {
        if (zoomOutComplete != null) return;
        if (screenCanvas != null) screenCanvas.SetActive(true);

        if (worldCanvas != null) worldCanvas.SetActive(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public bool BeginZoomOut(System.Action onFinished)
    {
        if (zoomOutComplete != null) return false;
        zoomOutComplete = onFinished;
        if (screenCanvas != null) screenCanvas.SetActive(false);
        if (worldCanvas != null) worldCanvas.SetActive(true);
        return true;
    }

    public void OnZoomOutFinished()
    {
        var completed = zoomOutComplete;
        if (completed == null) return;

        zoomOutComplete = null;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        completed();
    }
}