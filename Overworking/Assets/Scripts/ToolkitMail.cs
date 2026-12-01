using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

public class ToolkitMail : DesktopToolkitWindow
{
    public EmailData[] emails;
    private readonly System.Collections.Generic.HashSet<EmailData> visibleEmails = new System.Collections.Generic.HashSet<EmailData>();
    public string recipient;
    public string answer;

    private VisualElement downloads;
    private EmailData selected;
    private Button insertReport;
    private Button attachmentPicker;
    private VisualElement attachmentList;
    private int foundDocuments;
    private readonly HashSet<int> attachments = new HashSet<int>();
    public override void Setup(DesktopManager owner, WindowData data)
    {
        Open(owner, "RetroMail/Mail", data ? data.windowTitle : "Mail");
        downloads = window.Q("downloads");

        foreach (var mail in emails)
            if (desktop.IsAvailable(mail)) AddEmail(mail);
        foreach (var mail in desktop.DeliveredEmails) AddEmail(mail);
        desktop.EmailDelivered += AddEmail;
        window.Q<Button>("inboxTab").clicked += () => { ShowTab(true); window.Q("mailbox").style.display = DisplayStyle.Flex; };
        window.Q<Button>("composeTab").clicked += () => ShowTab(false);
        window.Q<Button>("send").clicked += Send;
        attachmentPicker = window.Q<Button>("attach-files");
        attachmentList = window.Q("attach-list");
        attachmentPicker.clicked += () =>
        {
            bool open = attachmentList.style.display != DisplayStyle.Flex;
            attachmentList.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            if (open) RefreshAttachments();
        };
        insertReport = window.Q<Button>("report-code");
        insertReport.text = GameText.Choose("Insert report code", "Вставить код отчёта");
        insertReport.clicked += () =>
        {
            if (!desktop.TryGetCurrentReportCode(out string code)) return;
            window.Q<TextField>("to").value = GameText.Choose("HR Department", "Отдел кадров");
            window.Q<TextField>("message").value = code;
        };
        desktop.IconsChanged += RefreshDownload;
        var mailbox = window.Q("mailbox");
        window.Q<Button>("menu").clicked += () => {
            bool collapse = window.Q("inbox").resolvedStyle.display != DisplayStyle.None &&
                mailbox.resolvedStyle.display != DisplayStyle.None;
            ShowTab(true);
            mailbox.style.display = collapse ? DisplayStyle.None : DisplayStyle.Flex;
        };
        ShowTab(true);
    }

    private void Update()
    {
        if (window == null) return;
        RefreshReportButton();
        RefreshAttachmentPicker();
    }

    private void RefreshAttachmentPicker()
    {
        bool available = desktop.Evidence.Found.Count != 0;
        if (foundDocuments != desktop.Evidence.Found.Count)
        {
            foundDocuments = desktop.Evidence.Found.Count;
            if (attachmentList.style.display == DisplayStyle.Flex) RefreshAttachments();
        }
        attachmentPicker.style.display = available ? DisplayStyle.Flex : DisplayStyle.None;
        if (!available) return;
        attachmentPicker.text = GameText.Choose($"Attachments ({attachments.Count})", $"Вложения ({attachments.Count})");
    }

    private void RefreshAttachments()
    {
        attachmentList.Clear();
        if (desktop.Evidence.Found.Contains(3))
        {
            var to = window.Q<TextField>("to");
            attachmentList.Add(new Button(() => to.value = ArchiveEvidence.PressAddress) {
                text = GameText.Choose("To: ", "Кому: ") + ArchiveEvidence.PressAddress
            });
        }
        for (int i = 0; i < ArchiveEvidence.Count; i++)
        {
            if (!desktop.Evidence.Found.Contains(i)) continue;
            int id = i;
            var toggle = new Toggle(ArchiveEvidence.Filename(i)) { value = attachments.Contains(i) };
            toggle.RegisterValueChangedCallback(e =>
            {
                if (e.newValue) attachments.Add(id);
                else attachments.Remove(id);
                RefreshAttachmentPicker();
            });
            attachmentList.Add(toggle);
        }
    }

    private void RefreshReportButton()
    {
        if (insertReport == null) return;
        bool ready = desktop.TryGetCurrentReportCode(out _);
        if (insertReport.enabledSelf != ready) insertReport.SetEnabled(ready);
    }

    private void AddEmail(EmailData mail)
    {
        if (!mail || !visibleEmails.Add(mail)) return;
        var row = new Button(() => Read(mail)) { userData = mail };
        row.AddToClassList("mail-card");
        var display = mail.DisplayVersion;
        row.Add(Avatar(display));
        var identity = new VisualElement();
        identity.AddToClassList("identity");
        identity.Add(new Label(display.senderName));
        var subject = new Label(Subject(display));
        subject.AddToClassList("row-subject");
        identity.Add(subject);
        row.Add(identity);
        window.Q<ScrollView>("messages").Add(row);
        if (!selected) Read(mail);
    }

    private static string Subject(EmailData mail) =>
        string.IsNullOrWhiteSpace(mail.subject) ? mail.name : mail.subject;

    private static VisualElement Avatar(EmailData mail)
    {
        string name = string.IsNullOrWhiteSpace(mail.senderName) ? Subject(mail) : mail.senderName;
        VisualElement avatar = mail.senderIcon ? (VisualElement)new Image { sprite = mail.senderIcon } :
            new Label(name.Substring(0, 1).ToUpperInvariant());
        avatar.AddToClassList("avatar");
        return avatar;
    }
    private static Image Icon(Sprite sprite)
    {
        var icon = new Image { sprite = sprite, pickingMode = PickingMode.Ignore };
        icon.style.width = icon.style.height = 20;
        return icon;
    }

    private void ShowTab(bool inbox)
    {
        window.Q("inbox").style.display = inbox ? DisplayStyle.Flex : DisplayStyle.None;
        window.Q("compose").style.display = inbox ? DisplayStyle.None : DisplayStyle.Flex;
        window.Q("inboxTab").EnableInClassList("selected", inbox);
        window.Q("composeTab").EnableInClassList("selected", !inbox);
        RefreshDownload();
        RefreshReportButton();
    }

    private void Read(EmailData mail)
    {
        selected = mail;
        desktop.MarkRead(mail);
        var display = mail.DisplayVersion;
        window.Q<Label>("sender").text = display.senderName;
        window.Q<Label>("address").text = display.senderEmail;
        var portrait = window.Q("portrait");
        portrait.Clear();
        portrait.Add(Avatar(display));
        foreach (var row in window.Q<ScrollView>("messages").Children())
            row.EnableInClassList("current", ReferenceEquals(row.userData, mail));
        window.Q<ScrollView>("reader").scrollOffset = Vector2.zero;
        window.Q<Label>("subject").text = Subject(display);
        window.Q<Label>("body").text = display.bodyText;


        RefreshDownload();
    }

    private void RefreshDownload()
    {
        downloads.Clear();
        if (!selected) return;
        AddDownload(selected.attachmentPrefab);
        if (selected.additionalAttachments != null)
            foreach (var file in selected.additionalAttachments) AddDownload(file);
    }

    private void AddDownload(GameObject file)
    {
        if (!file) return;
        bool available = !desktop.HasIcon(file);
        var button = new Button(() => desktop.SpawnIcon(file));
        button.text = selected.additionalAttachments != null && selected.additionalAttachments.Length > 0
            ? file.name : GameText.Get("Download attachment");
        if (!available) button.text += GameText.Get(" (Downloaded)");
        if (selected.attachmentIcon) button.Add(Icon(selected.attachmentIcon));
        button.SetEnabled(available);
        downloads.Add(button);
    }
    private void Send()
    {
        if (desktop.ShiftOver) return;
        var to = window.Q<TextField>("to");
        var body = window.Q<TextField>("message");
        var status = window.Q<Label>("status");
        string address = (to.value ?? "").Trim();
        string message = (body.value ?? "").Trim();
        if (ArchiveEvidence.IsPress(address))
        {
            if (!desktop.TrySendEvidence(address, attachments))
            {
                status.text = GameText.Choose("The recipient rejected this message.", "Получатель отклонил сообщение.");
                status.style.color = (Color)new Color32(145,0,0,255);
            }
            return;
        }
        if (string.Equals(address, "admin", StringComparison.OrdinalIgnoreCase))
        {
            switch (message.ToLowerInvariant())
            {
                case "money":
                    desktop.AddTestMoney();
                    status.text = GameText.Format("Admin: +1000 ₽. Balance: {0} ₽.", desktop.Balance);
                    break;
                case "virus":
                    desktop.AddTestVirus();
                    status.text = GameText.Format("Admin: virus added. Active threats: {0}.", desktop.Antivirus.ActiveCount);
                    break;
                case "next":
                    if (desktop.AllAssignmentsComplete)
                    {
                        status.text = GameText.Get("All tasks are already complete.");
                        status.style.color = Color.black;
                        return;
                    }
                    int deliveredCount = System.Linq.Enumerable.Count(desktop.DeliveredEmails);
                    desktop.CompleteAssignment();
                    if (!desktop.AllAssignmentsComplete && deliveredCount == System.Linq.Enumerable.Count(desktop.DeliveredEmails))
                    {
                        status.text = GameText.Choose("Finish the active assignment before advancing.", "Сначала завершите текущее задание.");
                        status.style.color = (Color)new Color32(145,0,0,255);
                        return;
                    }
                    status.text = GameText.Get("Admin: task complete.");
                    break;
                default:
                    status.text = GameText.Get("Unknown admin command.");
                    status.style.color = (Color)new Color32(145,0,0,255);
                    return;
            }
            to.value = body.value = window.Q<TextField>("topic").value = "";
            status.style.color = (Color)new Color32(0,95,0,255);
            return;
        }
        bool validTo = string.Equals(address, recipient, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(address, "Отдел кадров", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(address, "HR Department", StringComparison.OrdinalIgnoreCase);
        bool validBody = desktop.IsExpectedReply(message);
        bool accepted = validTo && validBody;
        if (string.IsNullOrWhiteSpace(to.value) || string.IsNullOrWhiteSpace(body.value))
            status.text = GameText.Get("Please enter a recipient and message.");
        else if (accepted)
        {
            int reward = desktop.PayReport(message);
            RefreshReportButton();
            attachments.Clear();
            attachmentList.style.display = DisplayStyle.None;
            status.text = GameText.Format("Report accepted. Earned: {0} ₽. Balance: {1} ₽.", reward, desktop.Balance);
            to.value = body.value = window.Q<TextField>("topic").value = "";
        }
        else if (!validTo && !validBody) status.text = GameText.Get("Incorrect recipient and text. Please re-read the task.");
        else status.text = validTo ? GameText.Get("Incorrect report text. Please copy it exactly from the file.") : GameText.Get("Incorrect recipient. Check the incoming mail.");
        status.style.color = accepted ? (Color)new Color32(0,95,0,255) : (Color)new Color32(145,0,0,255);
    }

    protected override void OnDestroy()
    {
        if (desktop)
        {
            desktop.IconsChanged -= RefreshDownload;
            desktop.EmailDelivered -= AddEmail;
        }
        base.OnDestroy();
    }
}
