using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class DialogueManager : MonoBehaviour
{
    [SerializeField, Range(35, 45)] private float charactersPerSecond = 40f;
    private GameObject card;
    private Text speaker, body, progress, nextCaption, prompt;
    private IReadOnlyList<string> lines;
    private Action finished;
    private int index, visibleCharacters;
    private float elapsed;

    public bool Play(string name, IReadOnlyList<string> dialogue, Action onFinished)
    {
        if (lines != null || dialogue == null || dialogue.Count == 0) return false;
        BuildCanvas();
        SetPrompt(false);
        lines = dialogue;
        finished = onFinished;
        index = 0;
        speaker.text = name;
        card.SetActive(true);
        ShowLine();
        return true;
    }

    public void SetPrompt(bool visible)
    {
        if (visible) BuildCanvas();
        if (!prompt) return;
        prompt.gameObject.SetActive(visible);
        if (visible) prompt.text = GameText.Choose("Click to answer the phone", "Нажмите ЛКМ, чтобы ответить");
    }

    private void Update()
    {
        if (lines == null || visibleCharacters >= lines[index].Length) return;
        elapsed += Time.unscaledDeltaTime;
        Reveal(Mathf.FloorToInt(elapsed * charactersPerSecond));
    }

    private void ShowLine()
    {
        visibleCharacters = 0;
        elapsed = 0f;
        body.text = string.Empty;
        progress.text = $"{index + 1} / {lines.Count}";
        UpdateCaption();
    }

    private void Reveal(int count)
    {
        count = Mathf.Clamp(count, 0, lines[index].Length);
        if (count == visibleCharacters) return;
        visibleCharacters = count;
        body.text = lines[index].Substring(0, count);
        UpdateCaption();
    }

    private void Advance()
    {
        if (lines == null) return;
        if (visibleCharacters < lines[index].Length) Reveal(lines[index].Length);
        else if (index + 1 < lines.Count)
        {
            index++;
            ShowLine();
        }
        else
        {
            var callback = finished;
            lines = null;
            finished = null;
            card.SetActive(false);
            callback?.Invoke();
        }
    }

    private void UpdateCaption() => nextCaption.text = index + 1 == lines.Count && visibleCharacters == lines[index].Length
        ? GameText.Choose("End call", "Завершить разговор")
        : GameText.Choose("Next", "Далее");

    private void BuildCanvas()
    {
        if (card) return;
        var root = new GameObject("Phone dialogue canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 150;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;

        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var amber = new Color32(224, 172, 119, 255);
        var light = new Color32(255, 232, 209, 255);
        var border = Region(root.transform, "Dialogue frame", new Vector2(.19f, .055f), new Vector2(.81f, .28f), Vector2.zero, Vector2.zero);
        card = border.gameObject;
        border.gameObject.AddComponent<Image>().color = amber;
        var surface = Region(border, "Dialogue panel", Vector2.zero, Vector2.one, new Vector2(2, 2), new Vector2(-2, -2));
        surface.gameObject.AddComponent<Image>().color = new Color32(28, 22, 22, 241);
        speaker = Caption(surface, "Speaker", font, amber, 27, new Vector2(0, .73f), Vector2.one, new Vector2(23, 0), new Vector2(-23, 0));
        speaker.fontStyle = FontStyle.Bold;
        var rule = Region(surface, "Amber divider", new Vector2(0, .73f), new Vector2(1, .73f), new Vector2(23, 0), new Vector2(-23, 1));
        rule.gameObject.AddComponent<Image>().color = new Color32(128, 88, 59, 255);
        body = Caption(surface, "Line", font, light, 28, new Vector2(0, .28f), new Vector2(1, .73f), new Vector2(23, 0), new Vector2(-23, -15));
        body.alignment = TextAnchor.UpperLeft;
        progress = Caption(surface, "Line number", font, amber, 22, Vector2.zero, new Vector2(.5f, .27f), new Vector2(23, 0), Vector2.zero);

        var next = Region(surface, "Next line", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-302, 14), new Vector2(-23, 61));
        var face = next.gameObject.AddComponent<Image>();
        face.color = new Color32(123, 75, 43, 255);
        var button = next.gameObject.AddComponent<Button>();
        button.targetGraphic = face;
        button.onClick.AddListener(Advance);
        nextCaption = Caption(next, "Next label", font, light, 24, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        nextCaption.alignment = TextAnchor.MiddleCenter;
        card.SetActive(false);

        prompt = Caption(root.transform, "Answer phone prompt", font, light, 25, new Vector2(.2f, .09f), new Vector2(.8f, .145f), Vector2.zero, Vector2.zero);
        prompt.alignment = TextAnchor.MiddleCenter;
        var shadow = prompt.gameObject.AddComponent<Shadow>();
        shadow.effectDistance = new Vector2(2, -2);
        prompt.gameObject.SetActive(false);
    }

    private static RectTransform Region(Transform parent, string name, Vector2 min, Vector2 max, Vector2 insetMin, Vector2 insetMax)
    {
        var region = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        region.SetParent(parent, false);
        region.anchorMin = min;
        region.anchorMax = max;
        region.offsetMin = insetMin;
        region.offsetMax = insetMax;
        return region;
    }

    private static Text Caption(Transform parent, string name, Font font, Color color, int size,
        Vector2 min, Vector2 max, Vector2 insetMin, Vector2 insetMax)
    {
        var text = Region(parent, name, min, max, insetMin, insetMax).gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAnchor.MiddleLeft;
        text.raycastTarget = false;
        return text;
    }
}
