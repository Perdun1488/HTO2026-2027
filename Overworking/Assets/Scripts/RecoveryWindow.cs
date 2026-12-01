using UnityEngine.UIElements;

public sealed class RecoveryWindow : CampaignJobWindow
{
    private RecoverySession session;
    private int selected = -1;
    private int selectedRound = -1;
    protected override CampaignJobSession Job => session;

    public override void Setup(DesktopManager owner, WindowData data)
    {
        session = owner.Recovery;
        OpenJob(owner, "File Recovery 98", "Восстановление файлов 98");
    }

    protected override void Render()
    {
        if (ShowCode()) return;
        if (selectedRound != session.Round || !session.Available(selected)) selected = -1;
        selectedRound = session.Round;
        Label(Content, session.File, "job-heading");
        Label(Content, T($"File {session.Round + 1}/2   ·   {session.Start} → {session.End}   ·   Target checksum: {session.Target}",
            $"Файл {session.Round + 1}/2   ·   {session.Start} → {session.End}   ·   Целевая сумма: {session.Target}"), "job-copy");
        Label(Content, T("Select a block then an empty slot. Click a filled slot to return its block.",
            "Выберите блок, затем пустой слот. Нажмите занятый слот, чтобы вернуть блок в резерв."), "job-copy");

        var columns = Panel(Content, "job-columns");
        var assembly = Panel(columns, "job-inset");
        Label(assembly, T("Assembly order", "Порядок сборки"));
        for (int i = 0; i < 4; i++)
        {
            int slot = i;
            int id = session.At(i);
            var button = Button(assembly, $"{i + 1}.  " + (id < 0 ? T("[ empty ]", "[ пусто ]") :
                BlockText(id) + (session.Joined(i) ? "  ✓" : "")), () =>
            {
                if (session.At(slot) >= 0) session.Remove(slot);
                else session.Place(selected, slot);
                Refresh();
            }, id >= 0 || selected >= 0);
            button.AddToClassList("job-slot");
            if (session.Joined(i)) button.AddToClassList("job-match");
        }

        var backup = Panel(columns, "job-inset");
        Label(backup, T("Backup blocks", "Резервные блоки"));
        var grid = Panel(backup, "job-grid");
        for (int i = 0; i < session.BlockCount; i++)
        {
            int id = i;
            Button(grid, BlockText(i), () => { selected = selected == id ? -1 : id; Refresh(); },
                session.Available(i), selected == i).AddToClassList("job-slot");
        }
        int joins = (session.Joined(1) ? 1 : 0) + (session.Joined(2) ? 1 : 0) + (session.Joined(3) ? 1 : 0);
        Label(Content, T($"Checksum: {session.Checksum}/{session.Target}   ·   Matched joins: {joins}/3",
            $"Сумма: {session.Checksum}/{session.Target}   ·   Совпало стыков: {joins}/3"), "job-copy");
        Button(Actions, T("Check file", "Проверить"), () => { session.Check(); Refresh(); }, session.Ready);
        Button(Actions, T("Clear", "Очистить"), () => { selected = -1; session.Clear(); Refresh(); });
        HintButton();
        if (session.HintVisible)
            Label(Content, T("Blocks with identical markers may have different values. Compare the checksum before swapping a working join.",
                "У блоков с одинаковыми маркерами могут различаться числа. Сверьте сумму, прежде чем менять уже совпавший стык."), "job-notice");
        switch (session.LastResult)
        {
            case RecoverySession.Result.Bounds: Status(T("The first or last marker is wrong.", "Неверный первый или последний маркер."), true); break;
            case RecoverySession.Result.Join: Status(T("One or more joins do not match.", "Один или несколько стыков не совпали."), true); break;
            case RecoverySession.Result.Checksum: Status(T("The markers match, but the checksum is wrong.", "Маркеры совпали, но контрольная сумма неверна."), true); break;
            case RecoverySession.Result.Next: Status(T("First file restored. Continue with the operations log.", "Первый файл восстановлен. Соберите журнал операций.")); break;
        }
    }

    private string BlockText(int id)
    {
        var block = session.GetBlock(id);
        return $"{id + 1:00}   {block.Left}→{block.Right}   ·   {block.Value}";
    }
}
