using UnityEngine;

public class DownloadButton : MonoBehaviour
{
    public GameObject fileIconPrefab; // Твой префаб иконки

    public void Download()
    {
        DesktopManager manager = FindObjectOfType<DesktopManager>(true);
        if (manager != null && fileIconPrefab != null)
        {
            manager.SpawnIcon(fileIconPrefab);
            gameObject.SetActive(false);
        }
    }
}