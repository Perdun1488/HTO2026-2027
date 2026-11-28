using UnityEngine;
using TMPro;

public class MailSender : MonoBehaviour
{
    [Header("UI Elements")]
    public TMP_InputField recipientInput;
    public TMP_InputField subjectInput;
    public TMP_InputField bodyInput;
    public TextMeshProUGUI statusText;

    [Header("Правильные ответы")]
    public string correctRecipient = "Tech Lead";

    [Tooltip("Текст, который игрок должен ввести в поле Body")]
    public string correctBodyText = "Floccinaucinihilipilification";

    public void SendMail()
    {
        // 1. Проверяем, заполнены ли поля
        if (string.IsNullOrEmpty(recipientInput.text) || string.IsNullOrEmpty(bodyInput.text))
        {
            ShowStatus("Please fill in all fields!", Color.red);
            return;
        }

        // 2. Проверяем получателя (игнорируя пробелы по краям и регистр)
        bool isRecipientCorrect = recipientInput.text.Trim().ToLower() == correctRecipient.ToLower();

        // 3. Проверяем текст (игнорируя пробелы по краям и регистр)
        bool isBodyCorrect = bodyInput.text.Trim().ToLower() == correctBodyText.ToLower();

        // 4. Логика успеха/неудачи
        if (isRecipientCorrect && isBodyCorrect)
        {
            // УСПЕХ! Всё верно
            ShowStatus("Report sent successfully! Task complete.", Color.green);
            Debug.Log("GAME COMPLETED!");

            // Очищаем поля
            recipientInput.text = "";
            subjectInput.text = "";
            bodyInput.text = "";
        }
        else if (!isRecipientCorrect && !isBodyCorrect)
        {
            ShowStatus("Incorrect recipient and text. Please re-read the task.", Color.red);
        }
        else if (!isRecipientCorrect)
        {
            ShowStatus("Incorrect recipient. Check the incoming mail.", Color.red);
        }
        else if (!isBodyCorrect)
        {
            ShowStatus("Incorrect report text. Please copy it exactly from the file.", Color.red);
        }
    }

    private void ShowStatus(string message, Color color)
    {
        statusText.text = message;
        statusText.color = color;
        statusText.gameObject.SetActive(true);
    }
}