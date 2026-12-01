using UnityEngine.UIElements;

public sealed class RedactionWindow : CampaignJobWindow
{
    private RedactionSession session;
    private ScrollView document;
    private int displayedDocument = -1;
    protected override CampaignJobSession Job => session;

    public override void Setup(DesktopManager owner, WindowData data)
    {
        session = owner.Redaction;
        document = new ScrollView { mouseWheelScrollSize = WheelScrollSize };
        OpenJob(owner, "Confidential Document", "Конфиденциальный документ");
    }

    protected override void Render()
    {
        if (ShowCode()) return;
        MainScroll.style.display = DisplayStyle.None;
        Workspace.style.display = DisplayStyle.Flex;
        document.AddToClassList("document-scroll");
        float offset = displayedDocument == session.Document ? document.scrollOffset.y : 0f;
        displayedDocument = session.Document;
        document.contentContainer.Clear();
        Workspace.Add(document);
        document.schedule.Execute(() => document.scrollOffset = new UnityEngine.Vector2(0f, offset));
        string recipient = session.Partner ? "PARTNER" : "PUBLIC";
        int version = session.Document + 1;
        Label(Reference, T($"Document {version}/2  ·  Recipient: {recipient}  ·  Policy v{version}",
            $"Документ {version}/2  ·  Получатель: {recipient}  ·  Регламент v{version}"), "job-heading");
        if (session.Partner)
            Label(Reference, T("Policy update: redact internal server addresses for PARTNER as well.",
                "Новый регламент: скрывайте адреса внутренних серверов и от PARTNER."), "job-notice");

        var paper = Panel(document, "job-inset");
        for (int i = 0; i < session.Count; i++)
        {
            var field = session.At(i);
            var row = Panel(paper, "document-field");
            var tags = T(field.Name, field.RussianName) + " [" + field.Category.ToString().ToUpperInvariant() + "]";
            if (field.Required) tags += T(" · Must remain visible", " · Обязательно оставить");
            Label(row, tags, "job-wrap");
            int index = i;
            bool hidden = session.IsHidden(i);
            var button = Button(row, hidden ? T("Redacted", "Скрыто") : T(field.Value, field.RussianValue),
                () => { session.Toggle(index); Refresh(); });
            button.EnableInClassList("document-redacted", hidden);
        }
        var policy = Panel(Workspace, "job-inset");
        policy.AddToClassList("document-policy");
        Label(policy, T("Redaction policy", "Правила публикации"), "job-heading");
        Label(policy, T("PUBLIC can see PUBLIC only. PARTNER can see PUBLIC, INTERNAL and FINANCE.",
            "PUBLIC видит только PUBLIC. PARTNER видит PUBLIC, INTERNAL и FINANCE."), "job-copy");
        Label(policy, T("1. Always redact PERSONAL, SECRET and the director's salary.\n" +
            "2. Always show the project name and final contract value.\n3. For other fields, follow the recipient's rules.",
            "1. Всегда скрывайте PERSONAL, SECRET и зарплату директора.\n" +
            "2. Всегда оставляйте название проекта и итоговую стоимость договора.\n3. Для остальных полей действуют правила получателя."), "job-copy");
        Button(Actions, T("Check document", "Проверить документ"), () => { session.Check(); Refresh(); });
        Button(Actions, T("Clear redactions", "Снять все скрытия"), () => { session.Clear(); Refresh(); });
        HintButton();
        if (session.Exposed + session.UnnecessarilyHidden > 0)
            Status(T($"Last check: {session.Exposed} restricted fields exposed · {session.UnnecessarilyHidden} extra redactions.",
                $"Последняя проверка: раскрыто {session.Exposed} закрытых полей · лишних скрытий: {session.UnnecessarilyHidden}."), true);
        if (session.HintVisible && session.FirstIncorrect >= 0)
        {
            var field = session.At(session.FirstIncorrect);
            bool hide = field.MustHide(session.Partner);
            Status(hide ? T($"Redact: {field.Name}.", $"Скройте поле «{field.RussianName}».") :
                T($"Leave visible: {field.Name}.", $"Оставьте видимым поле «{field.RussianName}»."));
            paper[session.FirstIncorrect].AddToClassList("document-hint");
        }
    }
}
