using UnityEngine;
using TMPro;

public class MailManager : MonoBehaviour
{
    [Header("Message list")]
    public Transform contentParent; // Scroll view content
    public GameObject emailRowPrefab; // Message row prefab
    public EmailData[] allEmails; // Assign email assets in the Inspector.
    public UnityEngine.UI.Image attachmentImageUI;

    [Header("Reading pane (right)")]
    public TextMeshProUGUI readSenderText;
    public TextMeshProUGUI readSubjectText;
    public TextMeshProUGUI readBodyText;

    void Start()
    {
        GenerateList();
    }

    // Build the message list.
    private void GenerateList()
    {
        // 1. Clear the previous list.
        foreach (Transform child in contentParent)
        {
            Destroy(child.gameObject);
        }

        // 2. Set the initial offset from the top.
        float currentY = -20f;
        float spacing = 20f;    // Message spacing

        foreach (var email in allEmails)
        {
            GameObject row = Instantiate(emailRowPrefab, contentParent);
            row.GetComponent<EmailRow>().Setup(email, this);

            RectTransform rowRect = row.GetComponent<RectTransform>();

            // 1. Set the message pivot to the top left.
            rowRect.pivot = new Vector2(0f, 1f);

            // Instead of anchoring both ends at (0,1), 
            // stretch the row across the parent.
            rowRect.anchorMin = new Vector2(0f, 1f); // Top left
            rowRect.anchorMax = new Vector2(1f, 1f); // Top right (stretch horizontally)

            // Set margins to 5 on each side and 0 at the top.
            rowRect.offsetMin = new Vector2(5f, rowRect.offsetMin.y); // Left margin
            rowRect.offsetMax = new Vector2(-5f, rowRect.offsetMax.y); // Right margin

            // Set the pivot to the top left.
            rowRect.pivot = new Vector2(0f, 1f);

            // Position the row below the previous one.
            rowRect.anchoredPosition = new Vector2(0f, -currentY);

            // 5. Advance the offset for the next message.
            currentY += spacing;
        }

        // 4. Resize the content to enable scrolling.
        RectTransform contentRect = contentParent.GetComponent<RectTransform>();
        contentRect.sizeDelta = new Vector2(contentRect.sizeDelta.x, currentY);
    }

    // Called by EmailRow when the player selects a message.
    public void ShowEmailContent(EmailData data)
    {
        if (data == null) return;

        var display = data.DisplayVersion;
        // Populate the text fields.
        readSenderText.text = $"{display.senderName} {display.senderEmail}";
        readSubjectText.text = display.subject;
        readBodyText.text = display.bodyText;

        // Check that the scene contains the image object.
        if (attachmentImageUI != null)
        {
            if (data.attachmentIcon != null)
            {
                attachmentImageUI.gameObject.SetActive(true);
                attachmentImageUI.sprite = data.attachmentIcon;
            }
            else
            {
                attachmentImageUI.gameObject.SetActive(false);
            }
        }
    }
}