using UnityEngine;
using UnityEngine.UIElements;

public sealed class StoreUtilityWindow : DesktopToolkitWindow
{
    private enum Utility { FreeVirus, AdBlock, RamDownloader, SystemOptimizer }
    [SerializeField] private Utility utility;
    private Label detail, status;
    private Button action;
    private ProgressBar progress;
    private int freed;

    internal bool RequiresAvailableMemory => utility != Utility.SystemOptimizer;

    private string Title => utility switch
    {
        Utility.FreeVirus => "FreeVirus",
        Utility.AdBlock => "AdBlock",
        Utility.RamDownloader => GameText.Get("RAM Downloader"),
        _ => GameText.Get("System Optimizer")
    };

    public override void Setup(DesktopManager owner, WindowData data)
    {
        Open(owner, "RetroMail/StoreUtility", Title);
        if (utility == Utility.SystemOptimizer) window.AddToClassList("optimizer");
        detail = window.Q<Label>("utility-detail");
        status = window.Q<Label>("utility-status");
        action = window.Q<Button>("utility-action");
        progress = window.Q<ProgressBar>("utility-progress");
        bool runsProgress = utility == Utility.FreeVirus || utility == Utility.RamDownloader;
        action.style.display = runsProgress ? DisplayStyle.None : DisplayStyle.Flex;
        progress.style.display = runsProgress || utility == Utility.SystemOptimizer ? DisplayStyle.Flex : DisplayStyle.None;
        action.clicked += () =>
        {
            if (desktop.ShiftOver) return;
            if (utility == Utility.AdBlock) desktop.Antivirus.ActivateAdBlock();
            else if (utility == Utility.SystemOptimizer) freed = desktop.Antivirus.OptimizeMemory();
        };
        if (utility == Utility.FreeVirus) desktop.StartFreeVirus(this);
        if (utility == Utility.RamDownloader) desktop.Antivirus.StartRamDownload();
        Render();
    }

    private void Update() => Render();

    private void Render()
    {
        var antivirus = desktop.Antivirus;
        window.Q<Label>("title").text = Title;
        switch (utility)
        {
            case Utility.FreeVirus:
                ShowProgress(antivirus.FreeVirusStarted);
                detail.text = GameText.Choose("Quick system scan", "Быстрая проверка системы");
                status.text = antivirus.FreeVirusConsumed
                    ? GameText.Choose("Scan complete. Your computer is protected.", "Проверка завершена. Ваш компьютер защищён.")
                    : GameText.Choose("Scanning system files…", "Проверка системных файлов…");
                break;
            case Utility.AdBlock:
                detail.text = GameText.Choose("Reduces how often advertisements appear.", "Снижает частоту появления рекламы.");
                action.text = GameText.Choose("Activate", "Активировать");
                action.SetEnabled(!antivirus.AdBlockActive);
                status.text = antivirus.AdBlockActive
                    ? GameText.Choose("AdBlock is active (30–40 seconds).", "AdBlock активен (30–40 секунд).") : "";
                break;
            case Utility.RamDownloader:
                ShowProgress(antivirus.RamDownloadStarted);
                detail.text = GameText.Choose("RAM Booster 98 · 128 MB download", "RAM Booster 98 · загрузка 128 МБ");
                status.text = antivirus.RamDownloadComplete
                    ? GameText.Choose("Download complete.", "Загрузка завершена.")
                    : GameText.Choose("Downloading virtual memory…", "Загрузка виртуальной памяти…");
                break;
            case Utility.SystemOptimizer:
                int used = desktop.MemoryUsed, wait = antivirus.OptimizationWait;
                detail.text = GameText.Choose($"Memory used   {used} / {DesktopManager.TotalMemory} MB",
                    $"Занято памяти   {used} / {DesktopManager.TotalMemory} МБ");
                progress.value = desktop.MemoryPercent;
                progress.title = desktop.MemoryPercent + "%";
                action.text = GameText.Choose("Optimize", "Оптимизировать");
                action.SetEnabled(wait == 0 && antivirus.VirusMemory > 0);
                status.text = wait > 0
                    ? GameText.Choose($"Next optimization in {wait} s", $"До следующей оптимизации: {wait} с")
                    : GameText.Choose("Ready to optimize memory.", "Готово к оптимизации памяти.");
                if (freed > 0 && wait > 0)
                    status.text += GameText.Choose($" · Freed {freed} MB", $" · Освобождено {freed} МБ");
                break;
        }
    }

    private void ShowProgress(double started)
    {
        progress.value = 100 * Mathf.Clamp01((float)((desktop.Antivirus.Clock - started) / 4));
        progress.title = Mathf.FloorToInt(progress.value) + "%";
    }
}
