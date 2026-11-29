using UnityEngine;

public class CameraZooming : MonoBehaviour
{
    [Header("UI canvases")]
    public GameObject worldCanvas;
    public GameObject screenCanvas;

    void Start()
    {
        if (screenCanvas != null) screenCanvas.SetActive(false);
    }

    public void OnZoomInFinished()
    {
        if (screenCanvas != null) screenCanvas.SetActive(true);

        if (worldCanvas != null) worldCanvas.SetActive(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void OnZoomOutFinished()
    {
        if (screenCanvas != null) screenCanvas.SetActive(false);

        if (worldCanvas != null) worldCanvas.SetActive(true);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}