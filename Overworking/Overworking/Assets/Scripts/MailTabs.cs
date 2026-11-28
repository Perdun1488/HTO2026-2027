using UnityEngine;
using UnityEngine.UI;

public class MailTabs : MonoBehaviour
{
    [Header("Ссылки на вкладки")]
    public Button tabInput;   // Кнопка "Входящие"
    public Button tabOutput;  // Кнопка "Исходящие"

    [Header("Спрайты (Картинки)")]
    public Sprite inputActive;
    public Sprite inputInactive;
    public Sprite outputActive;
    public Sprite outputInactive;

    [Header("Контент (Окна)")]
    public GameObject contentInput;  // Окно с входящими
    public GameObject contentOutput; // Окно с исходящими

    void Start()
    {
        // В самом начале делаем активной вкладку "Входящие"
        OpenOutput();
    }

    // Привяжи к кнопке "Входящие" (OnClick)
    public void OpenInput()
    {
        // 1. Показываем контент
        contentInput.SetActive(true);
        contentOutput.SetActive(false);

        // 2. Меняем картинки на кнопках
        tabInput.image.sprite = inputActive;
        tabOutput.image.sprite = outputInactive;
    }

    // Привяжи к кнопке "Исходящие" (OnClick)
    public void OpenOutput()
    {
        // 1. Показываем контент
        contentInput.SetActive(false);
        contentOutput.SetActive(true);

        // 2. Меняем картинки на кнопках
        tabInput.image.sprite = inputInactive;
        tabOutput.image.sprite = outputActive;
    }
}