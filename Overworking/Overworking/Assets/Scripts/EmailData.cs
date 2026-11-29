using UnityEngine;

[CreateAssetMenu(fileName = "NewEmail", menuName = "PC/Email Data")]
public class EmailData : ScriptableObject
{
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