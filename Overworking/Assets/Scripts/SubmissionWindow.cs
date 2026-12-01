using System.Collections.Generic;
using UnityEngine.UIElements;
using Version = SubmissionSession.Version;

public sealed class SubmissionWindow : CampaignJobWindow
{
    private static readonly string[] filenames = { "Financial_Report", "Audit", "Confidential", "Network_Status" };
    private static readonly string[] extensions = { ".dat", ".xls", ".txt", ".log" };
    private SubmissionSession session;
    private int selectedSlot;
    private bool reviewing, wrongReview, rejected;
    protected override int Revision => session?.Revision ?? 0;

    public override void Setup(DesktopManager owner, WindowData data)
    {
        session = owner.Submission;
        OpenJob(owner, "Corporate Submission Manager", "Диспетчер итоговых отчётов");
    }

    protected override void Render()
    {
        if (session == null)
        {
            Label(Content, T("No submission has been assigned.", "Итоговый отчёт ещё не назначен."), "job-copy");
            return;
        }
        if (session.Result != SubmissionSession.Ending.None) return;

        window.AddToClassList("submission-job");
        MainScroll.style.display = DisplayStyle.None;
        Workspace.style.display = DisplayStyle.Flex;

        Label(Reference, T("Choose a slot and its file. Check the package, review warnings and submit.",
            "Выберите позицию и файл. Проверьте пакет, разберите предупреждения и отправьте."), "job-copy");

        int added = 0;
        for (int i = 0; i < SubmissionSession.Count; i++)
            if (session.Selection(i) != Version.Missing) added++;
        Label(Reference, T($"Documents added: {added}/{SubmissionSession.Count}", $"Добавлено документов: {added}/{SubmissionSession.Count}"),
            "submission-count").name = "submission-count";

        var files = DocumentList(T("Available files", "Доступные файлы"), "submission-files");
        for (int i = (int)Version.Draft; i <= (int)Version.Current; i++)
        {
            var version = (Version)i;
            Button(files, Filename(selectedSlot, version) + "\n" + Details(selectedSlot, version), () =>
            {
                session.Select(selectedSlot, version);
                reviewing = wrongReview = rejected = false;
                Refresh();
            }, version != Version.Current || session.At(selectedSlot).CurrentVersion > 0,
                selected: session.Selection(selectedSlot) == version).AddToClassList("submission-option");
        }
        Button(files, T("Remove from package", "Убрать из пакета"), () =>
        {
            session.Select(selectedSlot, Version.Missing);
            rejected = false;
            Refresh();
        }, session.Selection(selectedSlot) != Version.Missing);

        var manifest = DocumentList(T("Manifest requirements", "Требования манифеста"), "submission-manifest");
        for (int i = 0; i < SubmissionSession.Count; i++)
        {
            int slot = i;
            var version = session.Selection(i);
            var row = Button(manifest, $"{i + 1}. {filenames[i]}\n" + Requirement(i) + "\n" + Filename(i, version),
                () => SelectSlot(slot), selected: i == selectedSlot);
            row.AddToClassList("submission-option");
            if (i == selectedSlot)
                manifest.schedule.Execute(() =>
                {
                    if (manifest.verticalScroller.highValue > 0f) manifest.ScrollTo(row);
                });
            if ((session.Checked || rejected) && !session.IsCorrect(i))
                Label(manifest, FileIssue(i), "submission-error");
        }
        RenderQuality();
        RenderStatus();
        Button(Actions, T("Check package", "Проверить пакет"), () => { rejected = false; session.Check(); Refresh(); });
        Button(Actions, T("Fix", "Исправить"), Fix, session.Issues > 0 || session.Warnings > 0);
        Button(Actions, T("Submit", "Отправить"), Submit);
    }

    private ScrollView DocumentList(string title, string name)
    {
        var column = Panel(Workspace, "submission-documents");
        Label(column, title, "submission-heading");
        var list = new ScrollView { name = name, horizontalScrollerVisibility = ScrollerVisibility.Hidden,
            mouseWheelScrollSize = WheelScrollSize };
        list.AddToClassList("submission-list");
        column.Add(list);
        return list;
    }

    private void SelectSlot(int slot, bool review = false)
    {
        selectedSlot = slot;
        reviewing = review;
        wrongReview = false;
        Refresh();
    }

    private void Fix()
    {
        for (int i = 0; i < SubmissionSession.Count; i++)
        {
            if (!session.IsCorrect(i)) { SelectSlot(i); return; }
        }
        for (int i = 0; i < SubmissionSession.Count; i++)
        {
            if (session.HasWarning(i)) { SelectSlot(i, true); return; }
        }
    }

    private void RenderQuality()
    {
        var quality = Panel(Workspace, "submission-quality");
        quality.name = "submission-quality";
        Label(quality, T("Quality control", "Контроль качества"), "submission-heading");
        if (session.Warnings == 0)
        {
            Label(quality, T("No warnings.", "Предупреждений нет."), "submission-note");
            return;
        }

        Label(quality, T("Open each warning and confirm its version for the full bonus.",
            "Для полной премии подтвердите версию в каждом предупреждении."), "submission-note");
        for (int i = 0; i < SubmissionSession.Count; i++)
        {
            if (!session.HasWarning(i)) continue;
            int slot = i;
            var item = session.At(i);
            var reasons = new List<string>(2);
            if (item.Mistakes > 0) reasons.Add(T($"Failed checks: {item.Mistakes}", $"Ошибки: {item.Mistakes}"));
            if (item.Hints > 0) reasons.Add(T($"Hints used: {item.Hints}", $"Подсказки: {item.Hints}"));
            var warning = Button(quality, $"{i + 1}. {filenames[i]}\n{string.Join(" · ", reasons)}", () => SelectSlot(slot, true),
                selected: reviewing && i == selectedSlot);
            warning.name = $"submission-review-{i}";
            warning.AddToClassList("submission-option");
        }
        if (!reviewing || !session.HasWarning(selectedSlot)) return;
        var review = Panel(quality, "submission-review");
        var versionNumber = session.At(selectedSlot).CurrentVersion;
        string instruction = wrongReview
            ? T($"Wrong version. Choose v{versionNumber}.", $"Неверная версия. Выберите v{versionNumber}.")
            : T($"Confirm v{versionNumber}.", $"Подтвердите v{versionNumber}.");
        Label(review, instruction + "\n" + Requirement(selectedSlot), wrongReview ? "submission-error" : "submission-note");
        var options = Panel(review, "job-toolbar");
        for (int i = (int)Version.Draft; i <= (int)Version.Current; i++)
        {
            var version = (Version)i;
            Button(options, "v" + Number(selectedSlot, version), () =>
            {
                wrongReview = !session.Review(selectedSlot, version);
                reviewing = wrongReview;
                if (!wrongReview) rejected = false;
                Refresh();
            });
        }
    }

    private void Submit()
    {
        if (desktop.SubmitCampaign()) return;
        rejected = true;
        Refresh();
    }

    private void RenderStatus()
    {
        if (session.Issues > 0 && (session.Checked || rejected))
        {
            var missing = new List<int>();
            var drafts = new List<int>();
            var previous = new List<int>();
            for (int i = 0; i < SubmissionSession.Count; i++)
            {
                if (session.IsCorrect(i)) continue;
                var group = session.Selection(i) switch { Version.Draft => drafts, Version.Previous => previous, _ => missing };
                group.Add(i + 1);
            }
            var causes = new List<string>(3);
            if (missing.Count > 0) causes.Add(T("Missing: ", "Нет файла: ") + string.Join(", ", missing));
            if (drafts.Count > 0) causes.Add(T("Draft: ", "Черновик: ") + string.Join(", ", drafts));
            if (previous.Count > 0) causes.Add(T("Outdated: ", "Устаревшая версия: ") + string.Join(", ", previous));
            string prefix = rejected ? T("Rejected. ", "Пакет отклонён. ") : "";
            Status(prefix + string.Join(" · ", causes) + T(". Choose current files and check again.",
                ". Выберите актуальные файлы и проверьте пакет ещё раз."), true);
        }
        else if (!session.Checked)
            Status(T("Run a package check before submitting.", "Проверьте пакет перед отправкой."), rejected);
        else
            Status(session.Warnings > 0
                ? T("Package valid. Review warnings to receive the full bonus.", "Пакет готов. Разберите предупреждения для полной премии.")
                : T("Package valid. Ready to submit.", "Пакет проверен. Его можно отправлять."));
    }

    private string FileIssue(int slot) => session.Selection(slot) switch
    {
        Version.Draft => T("Draft is unchecked. Choose the current file.", "Черновик не проверен. Выберите актуальный файл."),
        Version.Previous => T("Version is outdated. Choose the current file.", "Версия устарела. Выберите актуальный файл."),
        _ => T("Missing file. Add the current file.", "Файла нет. Добавьте актуальный файл.")
    };

    private string Filename(int slot, Version version) => version == Version.Missing ? T("[ empty ]", "[ пусто ]") :
        $"{filenames[slot]}_v{Number(slot, version)}{extensions[slot]}";

    private int Number(int slot, Version version) => version == Version.Current ? session.At(slot).CurrentVersion :
        version == Version.Previous ? 1 : 0;

    private static string Details(int slot, Version version) => version switch
    {
        Version.Current => Requirement(slot),
        Version.Previous => slot == 3 ? T("Before outage · outdated", "До аварии · устарел") : T("Outdated · unapproved", "Устарел · не утверждён"),
        _ => T("Draft · unchecked", "Черновик · не проверен")
    };

    private static string Requirement(int slot) => slot switch
    {
        0 => T("Integrity OK", "Целостность подтверждена"),
        1 => T("Verified audit", "Таблица проверена"),
        2 => T("Approved for publication", "Разрешён к публикации"),
        _ => T("Post-outage · route verified", "После аварии · маршрут проверен")
    };
}
