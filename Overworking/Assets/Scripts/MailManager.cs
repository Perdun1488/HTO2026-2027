using UnityEngine;
using TMPro;

public class MailManager : MonoBehaviour
{
    [Header("Список писем")]
    public Transform contentParent; // Объект Content из Scroll View
    public GameObject emailRowPrefab; // Твой префаб строки
    public EmailData[] allEmails; // Сюда перетащи все свои EmailData в инспекторе
    public UnityEngine.UI.Image attachmentImageUI;

    [Header("Окно чтения (Справа)")]
    public TextMeshProUGUI readSenderText;
    public TextMeshProUGUI readSubjectText;
    public TextMeshProUGUI readBodyText;

    void Start()
    {
        GenerateList();
    }

    // Создает список писем
    private void GenerateList()
    {
        // 1. Очищаем старый список
        foreach (Transform child in contentParent)
        {
            Destroy(child.gameObject);
        }

        // 2. Задаем стартовую высоту (от верха)
        float currentY = -20f;
        float spacing = 20f;    // Расстояние между письмами

        foreach (var email in allEmails)
        {
            GameObject row = Instantiate(emailRowPrefab, contentParent);
            row.GetComponent<EmailRow>().Setup(email, this);

            RectTransform rowRect = row.GetComponent<RectTransform>();

            // 1. Принудительно ставим Pivot в левый верхний угол самого письма
            rowRect.pivot = new Vector2(0f, 1f);

            // Вместо anchorMin/Max (0,1) 
            // Делаем так, чтобы письмо растягивалось по ширине родителя:
            rowRect.anchorMin = new Vector2(0f, 1f); // Левый верх
            rowRect.anchorMax = new Vector2(1f, 1f); // Правый верх (растягиваем по X)

            // Задаем отступы: слева 5, справа 5, сверху 0
            rowRect.offsetMin = new Vector2(5f, rowRect.offsetMin.y); // Отступ слева
            rowRect.offsetMax = new Vector2(-5f, rowRect.offsetMax.y); // Отступ справа

            // Ставим Pivot в левый верх
            rowRect.pivot = new Vector2(0f, 1f);

            // Задаем позицию по Y (спуск вниз)
            rowRect.anchoredPosition = new Vector2(0f, -currentY);

            // 5. Увеличиваем Y для следующего письма
            currentY += spacing;
        }

        // 4. Растягиваем сам Content, чтобы работал скролл
        RectTransform contentRect = contentParent.GetComponent<RectTransform>();
        contentRect.sizeDelta = new Vector2(contentRect.sizeDelta.x, currentY);
    }

    // Вызывается из EmailRow.cs, когда игрок кликает на письмо
    public void ShowEmailContent(EmailData data)
    {
        if (data == null) return;

        // Заполняем текстовые поля
        readSenderText.text = $"{data.senderName} {data.senderEmail}";
        readSubjectText.text = data.subject;
        readBodyText.text = data.bodyText;

        // Проверяем, существует ли вообще объект картинки на сцене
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