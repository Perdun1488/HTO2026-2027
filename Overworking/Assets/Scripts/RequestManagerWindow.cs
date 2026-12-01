using UnityEngine.UIElements;

public class RequestManagerWindow : DesktopToolkitWindow
{
    private RequestSession session;
    private bool showRules;
    private Button copy;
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
        copy = AddReportCopy(window.Q<ScrollView>().contentContainer, () => session.Code);
        session.Changed += Render;
        Render();
    }

    private void Render()
    {
        shownIndex = session.Index;
        var item = session.Current;
        bool done = session.Code != null;
        bool decided = session.Feedback != null;
        var title = item.Type == RequestSession.Kind.Purchase ? GameText.Get("Purchase") :
            item.Type == RequestSession.Kind.Leave ? GameText.Get("Leave") : GameText.Get("Reimbursement");
        window.Q<Label>("number").text = GameText.Format("Request #{0:000}   ·   {1}/{2}", shownIndex+1, shownIndex+1, session.Total);
        window.Q<Label>("kind").text = title;
        window.Q<Label>("employee").text = GameText.Get(item.Employee) + "   /   " + GameText.Get(item.Department);
        window.Q<Label>("detail").text = GameText.Get(item.Description);
        window.Q<Label>("amount").text = item.Type == RequestSession.Kind.Leave ?
            GameText.Format("Duration: {0} days", item.Amount) : GameText.Format("Amount: {0:N0} ₽", item.Amount);
        window.Q<Label>("progress").text = GameText.Format("Processed: {0}/{1}     Errors: {2}", session.Processed, session.Total, session.Errors);
        window.Q<Label>("feedback").text = session.Feedback ?? "";
        window.Q<Button>("approve").SetEnabled(!decided);
        window.Q<Button>("reject").SetEnabled(!decided);
        window.Q("next").style.display = decided && !done ? DisplayStyle.Flex : DisplayStyle.None;
        window.Q("report").style.display = done ? DisplayStyle.Flex : DisplayStyle.None;
        copy.style.display = done ? DisplayStyle.Flex : DisplayStyle.None;
        if (done) window.Q<Label>("report").text = GameText.Format("Report code: {0}\nPayment: {1} ₽. Send the code to HR.", session.Code, session.Reward);
        window.Q("budget").style.display = session.Processed == 5 ? DisplayStyle.Flex : DisplayStyle.None;
        window.Q<Button>("toggle").text = showRules ? GameText.Get("Hide company rules") : GameText.Get("View company rules");
        var rules = window.Q<Label>("rules");
        rules.style.display = showRules ? DisplayStyle.Flex : DisplayStyle.None;
        rules.text = GameText.Format("CORPORATE REGULATIONS   Version 1.{0}\n\n", (session.Processed >= 5 ? 1 : 0)) +
            GameText.Format("1. Maximum purchase amount: {0:N0} ₽.\n", session.Limit) +
            GameText.Get("2. Only IT may purchase electronic equipment.\n") +
            GameText.Get("3. Leave is limited to 14 days.\n") +
            GameText.Get("4. Expense reimbursement is limited to 5,000 ₽.\n") +
            GameText.Get("5. Always approve requests from the director.\n\n") +
            GameText.Get("Reject any request that breaks an applicable rule.\n© HR Department.");
    }

    protected override void OnDestroy()
    {
        if (session != null) session.Changed -= Render;
        base.OnDestroy();
    }
}