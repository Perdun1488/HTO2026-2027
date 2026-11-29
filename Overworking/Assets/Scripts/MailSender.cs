using UnityEngine;
using TMPro;

public class MailSender : MonoBehaviour
{
    [Header("UI Elements")]
    public TMP_InputField recipientInput;
    public TMP_InputField subjectInput;
    public TMP_InputField bodyInput;
    public TextMeshProUGUI statusText;

    [Header("Expected answers")]
    public string correctRecipient = "Tech Lead";

    [Tooltip("Text the player must enter in the message body")]
    public string correctBodyText = "Floccinaucinihilipilification";

    public void SendMail()
    {
        // 1. Check for empty fields.
        if (string.IsNullOrEmpty(recipientInput.text) || string.IsNullOrEmpty(bodyInput.text))
        {
            ShowStatus("Please fill in all fields!", Color.red);
            return;
        }

        // 2. Check the recipient, ignoring surrounding whitespace and case.
        bool isRecipientCorrect = recipientInput.text.Trim().ToLower() == correctRecipient.ToLower();

        // 3. Check the body, ignoring surrounding whitespace and case.
        bool isBodyCorrect = bodyInput.text.Trim().ToLower() == correctBodyText.ToLower();

        // 4. Show the result.
        if (isRecipientCorrect && isBodyCorrect)
        {
            // The report is valid.
            ShowStatus("Report sent successfully! Task complete.", Color.green);
            Debug.Log("GAME COMPLETED!");

            // Clear the fields.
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
        statusText.text = GameText.Get(message);
        statusText.color = color;
        statusText.gameObject.SetActive(true);
    }
}