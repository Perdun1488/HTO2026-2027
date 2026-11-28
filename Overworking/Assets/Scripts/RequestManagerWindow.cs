using UnityEngine.UIElements;

public class RequestManagerWindow : DesktopToolkitWindow
{
    private RequestSession session;
    private bool showRules;
    private int shownIndex;

    public override void Setup(DesktopManager owner, WindowData data)
    {
        Open(owner, "RetroMail/Requests", "RequestManager.exe");
        session = owner.Requests;
        window.Q<Button>("approve").clicked += () => owner.DecideRequest(shownIndex, true);
        window.Q<Button>("reject").clicked += () => owner.DecideRequest(shownIndex, false);
        window.Q<Button>("next").clicked += session.Next;
        window.Q<Button>("toggle").clicked += () => { showRules = !showRules; Render(); };
        window.Q<Label>("report").selection.isSelectable = true;
        session.Changed += Render;
        Render();
    }

    private void Render()
    {
        shownIndex = session.Index;
        var item = session.Current;
        bool done = session.Code != null;
        bool decided = session.Feedback != null;
        var title = item.Type == RequestSession.Kind.Purchase ? "Покупка" :
            item.Type == RequestSession.Kind.Leave ? "Отпуск" : "Компенсация";
        window.Q<Label>("number").text = $"Заявка №{shownIndex+1:000}   ·   {shownIndex+1}/{session.Total}";
        window.Q<Label>("kind").text = title;
        window.Q<Label>("employee").text = item.Employee + "   /   " + item.Department;
        window.Q<Label>("detail").text = item.Description;
        window.Q<Label>("amount").text = item.Type == RequestSession.Kind.Leave ?
            $"Продолжительность: {item.Amount} дн." : $"Сумма: {item.Amount:N0} ₽";
        window.Q<Label>("progress").text = $"Обработано: {session.Processed}/{session.Total}     Ошибок: {session.Errors}";
        window.Q<Label>("feedback").text = session.Feedback ?? "";
        window.Q<Button>("approve").SetEnabled(!decided);
        window.Q<Button>("reject").SetEnabled(!decided);
        window.Q("next").style.display = decided && !done ? DisplayStyle.Flex : DisplayStyle.None;
        window.Q("report").style.display = done ? DisplayStyle.Flex : DisplayStyle.None;
        if (done) window.Q<Label>("report").text = $"Код отчёта: {session.Code}\nОплата по отчёту: {session.Reward} ₽. Отправьте код в HR.";
        window.Q("budget").style.display = session.Processed == 5 ? DisplayStyle.Flex : DisplayStyle.None;
        window.Q<Button>("toggle").text = showRules ? "Скрыть регламент" : "Открыть CompanyRules";
        var rules = window.Q<Label>("rules");
        rules.style.display = showRules ? DisplayStyle.Flex : DisplayStyle.None;
        rules.text = $"CORPORATE REGULATIONS   Version 1.{(session.Processed >= 5 ? 1 : 0)}\n\n" +
            $"1. Максимальная стоимость покупки — {session.Limit:N0} ₽.\n" +
            "2. Электронное оборудование разрешено приобретать только отделу IT.\n" +
            "3. Продолжительность отпуска не должна превышать 14 дней.\n" +
            "4. Компенсация расходов не должна превышать 5 000 ₽.\n" +
            "5. Заявки от директора одобряются независимо от остальных правил.\n\n" +
            "При нарушении хотя бы одного применимого правила заявка должна быть отклонена.\n© HR Department.";
    }

    protected override void OnDestroy()
    {
        if (session != null) session.Changed -= Render;
        base.OnDestroy();
    }
}