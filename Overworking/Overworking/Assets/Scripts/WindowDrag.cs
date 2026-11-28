using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class WindowDrag : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    private RectTransform rectTransform;
    private Vector3 offset;
    private Vector2 grabPosition;
    private Vector2 startPosition;
    private bool canDrag = true;

    private DesktopManager desktop;
    private RectTransform[] parts;
    private readonly Vector3[] corners = new Vector3[4];
    private Vector3 originalScale;

    public void SetDesktop(DesktopManager owner)
    {
        desktop = owner;
        originalScale = rectTransform.localScale;
        parts = GetComponentsInChildren<RectTransform>(true);
    }

    private void LateUpdate()
    {
        if (!desktop) return;
        Rect area = desktop.VisibleDesktop();
        if (area.width <= 0 || area.height <= 0) return;
        Vector2 min = Vector2.positiveInfinity;
        Vector2 max = Vector2.negativeInfinity;
        foreach (var part in parts)
        {
            part.GetWorldCorners(corners);
            min = Vector2.Min(min, corners[0]);
            max = Vector2.Max(max, corners[2]);
        }
        Vector2 size = max - min;
        float factor = Mathf.Min(originalScale.x / rectTransform.localScale.x,
            area.width / size.x, area.height / size.y);
        Vector2 pivot = rectTransform.position;
        if (!Mathf.Approximately(factor, 1f))
        {
            rectTransform.localScale *= factor;
            min = pivot + (min - pivot) * factor;
            max = pivot + (max - pivot) * factor;
        }
        Vector2 shift = new Vector2(Mathf.Max(area.xMin - min.x, 0) + Mathf.Min(area.xMax - max.x, 0),
            Mathf.Max(area.yMin - min.y, 0) + Mathf.Min(area.yMax - max.y, 0));
        Vector3 scale = rectTransform.parent.lossyScale;
        rectTransform.anchoredPosition += new Vector2(shift.x / scale.x, shift.y / scale.y);
    }

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        // Всегда поднимаем окно наверх при клике
        transform.SetAsLastSibling();

        // Проверяем, что находится строго под мышкой, перебирая все элементы UI под курсором
        canDrag = true;
        var results = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);

        foreach (var result in results)
        {
            // Если под мышкой оказалась кнопка или поле ввода — запрещаем тащить
            if (result.gameObject.GetComponent<Button>() != null ||
                result.gameObject.GetComponent<Toggle>() != null ||
                result.gameObject.GetComponent<TMP_InputField>() != null ||
                result.gameObject.GetComponent<InputField>() != null)
            {
                canDrag = false;
                break;
            }

            // Если мы дошли до нашего окна, значит, под ним ничего кликабельного нет
            if (result.gameObject == gameObject)
            {
                break;
            }
        }

        if (!canDrag) return;

        if (desktop)
        {
            grabPosition = eventData.position;
            startPosition = rectTransform.anchoredPosition;
            return;
        }

        // Считаем смещение для перетаскивания
        Vector3 worldPoint;
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
            rectTransform,
            eventData.position,
            eventData.pressEventCamera,
            out worldPoint))
        {
            offset = rectTransform.position - worldPoint;
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (desktop && canDrag)
        {
            Vector2 delta = eventData.position - grabPosition;
            Vector3 scale = rectTransform.parent.lossyScale;
            rectTransform.anchoredPosition = startPosition + new Vector2(delta.x / scale.x, delta.y / scale.y);
            return;
        }

        // Если начали клик на кнопке — не тащим окно
        if (!canDrag) return;

        Vector3 worldPoint;
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
            rectTransform,
            eventData.position,
            eventData.pressEventCamera,
            out worldPoint))
        {
            rectTransform.position = worldPoint + offset;
        }
    }
}
