using UnityEngine.UIElements;

public class WindowUI : DesktopToolkitWindow
{
    public override void Setup(DesktopManager owner, WindowData data)
    {
        Open(owner, "RetroMail/FileWindow", data ? data.windowTitle : "Document");
        var body = window.Q<Label>("body");
        body.text = data ? GameText.Get(data.windowContent) : "";
        body.selection.isSelectable = true;
        string report = owner.ReadFirstWork(data);
        if (!string.IsNullOrEmpty(report)) AddReportCopy(window, () => report);
    }

    public void CloseWindow() => Destroy(gameObject);
}
