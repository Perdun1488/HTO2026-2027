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

    [Header("Визуал")]
    public Sprite senderIcon; // Аватарка
    public Sprite attachmentIcon; // Картинка ТЗ (если есть)
}