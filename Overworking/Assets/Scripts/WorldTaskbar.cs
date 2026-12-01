using UnityEngine;
using UnityEngine.UI;

internal sealed class WorldTaskbar : MonoBehaviour
{
    private DesktopManager desktop;
    private Text balance, clock;
    private double nextRefresh;

    public static void Attach(RectTransform surface, DesktopManager desktop)
    {
        var rect = Region(surface, "World Taskbar", Vector2.zero, new Vector2(1, 0.076f));
        var view = rect.gameObject.AddComponent<WorldTaskbar>();
        view.desktop = desktop;

        var group = rect.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        Fill(rect, new Color32(192, 192, 192, 255));
        Fill(Region(rect, "Highlight", new Vector2(0, 0.91f), Vector2.one), Color.white);
        var start = Region(rect, "Start", new Vector2(0.016f, 0.10f), new Vector2(0.22f, 0.84f));
        Fill(start, new Color32(96, 96, 96, 255));
        Fill(Region(start, "Face", new Vector2(0.015f, 0.055f), new Vector2(0.975f, 0.97f)),
            new Color32(218, 218, 218, 255));
        var emblem = Fill(Region(start, "Emblem", new Vector2(0.023f, 0.08f), new Vector2(0.30f, 0.92f)), Color.white);
        emblem.sprite = DesktopIcons.Load("Start");
        emblem.preserveAspect = true;
        var caption = Caption(start, "Caption", new Vector2(0.30f, 0), new Vector2(0.98f, 1));
        caption.fontStyle = FontStyle.Bold;
        caption.text = DesktopManager.StartCaption;

        view.balance = Caption(rect, "Balance", new Vector2(0.61f, 0.10f), new Vector2(0.82f, 0.84f));
        view.clock = Caption(rect, "Clock", new Vector2(0.83f, 0.10f), new Vector2(0.98f, 0.84f));
        view.Refresh();
    }

    private void OnEnable() => nextRefresh = 0;

    private void LateUpdate()
    {
        if (!desktop || Time.unscaledTimeAsDouble < nextRefresh) return;
        nextRefresh = Time.unscaledTimeAsDouble + 0.15;
        Refresh();
    }

    private void Refresh()
    {
        balance.text = desktop.TaskbarBalance;
        clock.text = desktop.TaskbarClock;
    }

    private static RectTransform Region(RectTransform parent, string name, Vector2 min, Vector2 max)
    {
        var child = new GameObject(name, typeof(RectTransform));
        child.layer = parent.gameObject.layer;
        var rect = (RectTransform)child.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static Image Fill(RectTransform region, Color color)
    {
        var image = region.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Text Caption(RectTransform parent, string name, Vector2 min, Vector2 max)
    {
        var text = Region(parent, name, min, max).gameObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 22;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 8;
        text.resizeTextMaxSize = 22;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color32(26, 26, 26, 255);
        text.raycastTarget = false;
        return text;
    }
}
