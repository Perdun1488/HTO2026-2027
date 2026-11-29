using UnityEngine;

[CreateAssetMenu(fileName = "NewEmail", menuName = "PC/Email Data")]
public class EmailData : ScriptableObject
{
    [Tooltip("Russian copy for the sender, subject and body. Configure attachments and delivery on the original email.")]
    public EmailData russianVersion;
    public EmailData DisplayVersion => GameText.Russian && russianVersion ? russianVersion : this;

    [Header("Delivery")]
    public bool availableAtStart;
    [Tooltip("Desktop file icon prefab. Leave empty for a message without a file.")]
    public GameObject attachmentPrefab;
    public GameObject[] additionalAttachments;

    public string senderName;
    public string senderEmail;
    public string subject;
    [TextArea(10, 20)] public string bodyText;

    [Header("Appearance")]
    public Sprite senderIcon; // Sender avatar
    public Sprite attachmentIcon; // Optional attachment icon
}