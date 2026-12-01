using UnityEngine;
using UnityEngine.UIElements;

public sealed class KasperWindow : DesktopToolkitWindow
{
    private Label license, system, status, log, percent, files, threats;
    private Button scan, remove, buy;
    private VisualElement fill;
    private int lastPercent = -1, lastWait = -1, lastActive = -1, lastRemaining = -1, lastBalance = -1;
    private string lastStatus;
    private bool lastRussian;
    private KasperSession session => desktop.Antivirus;

    public override void Setup(DesktopManager owner, WindowData data)
    {
        Open(owner, "RetroMail/Kasper", "Kasper Antivirus 95", 0.8f);
        license = window.Q<Label>("license");
        system = window.Q<Label>("system");
        status = window.Q<Label>("status");
        log = window.Q<Label>("log");
        percent = window.Q<Label>("percent");
        files = window.Q<Label>("files");
        threats = window.Q<Label>("threats");
        fill = window.Q("fill");
        scan = window.Q<Button>("scan");
        remove = window.Q<Button>("remove");
        buy = window.Q<Button>("buy");
        scan.clicked += () => session.StartScan(session.Clock);
        remove.clicked += session.RemoveDetected;
        buy.clicked += () => desktop.TryRenewKasper();
        Update();
    }

    private void Update()
    {
        if (window == null) return;
        double now = session.Clock;
        int progress = session.Percent(now), wait = session.WaitSeconds(now);
        if (lastPercent == progress && lastWait == wait && lastActive == session.ActiveCount &&
            lastRemaining == session.Remaining && lastStatus == session.Status && lastBalance == desktop.Balance &&
            lastRussian == GameText.Russian) return;
        lastRussian = GameText.Russian;
        lastPercent = progress;
        lastWait = wait;
        lastActive = session.ActiveCount;
        lastRemaining = session.Remaining;
        lastBalance = desktop.Balance;
        lastStatus = session.Status;
        bool licensed = session.Remaining > 0;
        license.text = licensed ? GameText.Format("Registered ({0}/5)", session.Remaining) : GameText.Get("Not registered");
        license.EnableInClassList("danger", !licensed);
        system.text = session.ActiveCount > 0 ? GameText.Get("At risk") : GameText.Get("Protected");
        system.EnableInClassList("danger", session.ActiveCount > 0);
        fill.style.width = Length.Percent(progress);
        percent.text = progress + "%";
        files.text = GameText.Format("Files scanned: {0}", 1280 * progress / 100);
        threats.text = GameText.Format("Threats found: {0}", session.FoundCount);
        log.text = session.Log;
        status.text = session.Status;
        scan.text = wait > 0 && !session.Scanning ? GameText.Format("Start scan ({0}s)", wait) : GameText.Get("Start scan");
        scan.SetEnabled(!session.Scanning && wait == 0);
        remove.SetEnabled(session.CanRemove);
        buy.style.display = licensed ? DisplayStyle.None : DisplayStyle.Flex;
        buy.SetEnabled(!licensed && desktop.Balance >= KasperSession.LicensePrice);
    }
}