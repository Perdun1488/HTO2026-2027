using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class EmailRow : MonoBehaviour
{
    public TextMeshProUGUI senderText;
    public TextMeshProUGUI subjectText;
    public UnityEngine.UI.Image avatarImage;

    private EmailData emailData;
    private MailManager manager;

    public void Setup(EmailData data, MailManager mailManager)
    {
        emailData = data;
        manager = mailManager;

        senderText.text = data.senderName;
        subjectText.text = data.subject;

        if (avatarImage != null && data.senderIcon != null)
        {
            avatarImage.sprite = data.senderIcon;
        }
    }

    // Привяжи к OnClick этой кнопки
    public void OnClick()
    {
        manager.ShowEmailContent(emailData);
    }
}