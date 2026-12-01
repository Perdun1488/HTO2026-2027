using System;
using UnityEngine;
using UnityEngine.UIElements;

public abstract class CampaignJobWindow : DesktopToolkitWindow
{
    protected VisualElement Reference { get; private set; }
    protected VisualElement Content { get; private set; }
    protected VisualElement Actions { get; private set; }
    private Label status;
    protected VisualElement Footer { get; private set; }
    protected VisualElement Workspace { get; private set; }
    protected ScrollView MainScroll { get; private set; }
    private string englishTitle, russianTitle;
    private int observedRevision = -1;
    private bool observedRussian;
    protected virtual int Revision => Job.Revision;
    protected virtual CampaignJobSession Job => null;
    protected static string T(string english, string russian) => GameText.Choose(english, russian);

    protected void OpenJob(DesktopManager owner, string englishTitle, string russianTitle)
    {
        this.englishTitle = englishTitle;
        this.russianTitle = russianTitle;
        Open(owner, "RetroMail/CampaignJob", T(englishTitle, russianTitle), 0.78f);
        Reference = window.Q("job-reference");
        MainScroll = window.Q<ScrollView>("job-content");
        Workspace = window.Q("job-workspace");
        Content = MainScroll.contentContainer;
        Footer = window.Q("job-editor");
        Actions = window.Q("job-actions");
        status = window.Q<Label>("job-status");
        Refresh();
    }

    private void Update()
    {
        if (window != null && (observedRevision != Revision || observedRussian != GameText.Russian)) Refresh();
    }

    protected void Refresh()
    {
        observedRevision = Revision;
        observedRussian = GameText.Russian;
        window.Q<Label>("title").text = T(englishTitle, russianTitle);
        Reference.Clear();
        Content.Clear();
        Footer.Clear();
        Workspace.Clear();
        MainScroll.style.display = DisplayStyle.Flex;
        Workspace.style.display = DisplayStyle.None;
        window.EnableInClassList("job-finished", false);
        Actions.Clear();
        Status("");
        Render();
    }

    protected abstract void Render();

    protected bool ShowCode()
    {
        if (Job.Code == null) return false;
        Label(Content, T("Work complete", "Работа завершена"), "job-heading");
        window.EnableInClassList("job-finished", true);
        var result = Panel(Content, "job-result");
        Label(result, Job.Code, "job-code").selection.isSelectable = true;
        AddReportCopy(result, () => Job.Code);
        Label(Content, T("Send this code to HR using Mail → Outgoing.", "Отправьте код в отдел кадров через Почта → Исходящие."), "job-copy");
        return true;
    }

    protected void Status(string message, bool error = false)
    {
        status.text = message;
        status.EnableInClassList("job-error", error);
    }

    protected void HintButton() =>
        Button(Actions, T("Hint", "Подсказка"), Job.RevealHint, Job.CanHint);

    protected static VisualElement Panel(VisualElement parent, string className)
    {
        var element = new VisualElement();
        element.AddToClassList(className);
        parent.Add(element);
        return element;
    }

    protected static Label Label(VisualElement parent, string text, string className = null)
    {
        var label = new Label(text);
        if (className != null) label.AddToClassList(className);
        parent.Add(label);
        return label;
    }

    protected static Button Button(VisualElement parent, string text, Action action, bool enabled = true, bool selected = false)
    {
        var button = new Button(action) { text = text };
        button.SetEnabled(enabled);
        button.EnableInClassList("selected", selected);
        parent.Add(button);
        return button;
    }
}
