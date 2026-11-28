using UnityEngine;

public class FileInteractable : MonoBehaviour
{
    public WindowData fileData;
    public GameObject application;

    public void OnClick()
    {

        DesktopManager manager = FindObjectOfType<DesktopManager>(true);

        if (manager != null)
        {
            if (application) manager.OpenApplication(application);
            else if (fileData) manager.OpenWindow(fileData); // Открываем окно с ТЗ
            // Иконку НЕ удаляем! Пусть висит на рабочем столе.
        }
    }
}