using UnityEngine;
using UnityEngine.UIElements;

public sealed class SystemMonitorWindow : DesktopToolkitWindow
{
    private const int Segments = 24;
    private readonly VisualElement[] segments = new VisualElement[Segments];
    private readonly System.Collections.Generic.List<Label> rows = new System.Collections.Generic.List<Label>();
    private double refreshAt;
    private bool localizedRu;

    public override void Setup(DesktopManager owner, WindowData data)
    {
        Open(owner, "RetroMail/SystemMonitor", "");
        var meter = window.Q("ram-meter");
        for (int i = 0; i < Segments; i++)
        {
            var segment = new VisualElement();
            segment.AddToClassList("ram-segment");
            meter.Add(segment);
            segments[i] = segment;
        }
        Render();
    }

    private void Update()
    {
        if (refreshAt > Time.unscaledTimeAsDouble && localizedRu == GameText.Russian) return;
        refreshAt = Time.unscaledTimeAsDouble + 0.2;
        Render();
    }

    private void Render()
    {
        localizedRu = GameText.Russian;
        window.Q<Label>("title").text = DesktopManager.OperatingSystem + " — " + GameText.Choose("System Monitor", "Монитор системы");
        window.Q<Label>("ram-label").text = GameText.Choose("Virtual memory", "Оперативная память");
        int used = desktop.MemoryUsed, total = DesktopManager.TotalMemory;
        bool high = DesktopManager.IsHighMemory(used);
        string unit = GameText.Choose("MB", "МБ");
        var amount = window.Q<Label>("ram-amount");
        amount.text = $"{used} / {total} {unit}";
        amount.EnableInClassList("ram-high", high);
        Color color = high ? new Color32(182, 38, 42, 255)
            : used * 100 >= total * 70 ? new Color32(217, 153, 32, 255)
            : new Color32(41, 136, 66, 255);
        int blocks = Mathf.RoundToInt((float)used * Segments / total);
        for (int i = 0; i < Segments; i++)
            segments[i].style.backgroundColor = i < blocks ? color : (Color)new Color32(202, 202, 202, 255);
        window.Q<Label>("ram-processes-title").text = GameText.Choose("Running processes", "Запущенные процессы");
        var warning = window.Q<Label>("ram-warning");
        warning.text = high ? GameText.Choose("Warning: available memory is low.", "Внимание: недостаточно свободной памяти.") : "";
        warning.style.display = high ? DisplayStyle.Flex : DisplayStyle.None;

        var list = window.Q<ScrollView>("ram-processes");
        int rowIndex = 0;
        foreach (var item in desktop.MemoryProcesses())
        {
            if (rowIndex == rows.Count)
            {
                var row = new Label();
                row.AddToClassList("ram-row");
                list.Add(row);
                rows.Add(row);
            }
            var label = rows[rowIndex++];
            label.text = item.Process + "  ·  " + item.Memory + " " + unit;
            label.EnableInClassList("ram-high", item.Threat);
        }
        for (int i = rows.Count - 1; i >= rowIndex; i--)
        {
            rows[i].RemoveFromHierarchy();
            rows.RemoveAt(i);
        }
    }
}
