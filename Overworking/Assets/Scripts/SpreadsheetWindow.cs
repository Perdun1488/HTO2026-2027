using UnityEngine.UIElements;

public sealed class SpreadsheetWindow : CampaignJobWindow
{
    private SpreadsheetSession session;
    private int selectedRow = -1;
    private SpreadsheetSession.Column selectedColumn;
    protected override CampaignJobSession Job => session;

    public override void Setup(DesktopManager owner, WindowData data)
    {
        session = owner.Spreadsheet;
        OpenJob(owner, "Spreadsheet Auditor", "Проверка таблицы");
    }

    protected override void Render()
    {
        if (ShowCode()) return;
        Label(Reference, T("Prefix: R — 10% discount, 0% tax  ·  W — 20%, 10%  ·  S — 0%, 20%\n" +
            "Total = quantity × price × (100 − discount) ÷ 100 × (100 + tax) ÷ 100",
            "Префикс: R — скидка 10%, налог 0%  ·  W — 20%, 10%  ·  S — 0%, 20%\n" +
            "Итог = количество × цена × (100 − скидка) ÷ 100 × (100 + налог) ÷ 100"), "job-copy");
        var header = Panel(Reference, "job-table");
        header.AddToClassList("sheet-header");
        float viewportWidth = MainScroll.contentViewport.layout.width;
        if (viewportWidth > 0f) header.style.width = viewportWidth;
        MainScroll.contentViewport.UnregisterCallback<GeometryChangedEvent>(AlignHeader);
        MainScroll.contentViewport.RegisterCallback<GeometryChangedEvent>(AlignHeader);
        var table = Panel(Content, "sheet-rows");
        foreach (var cell in new[] { "ID", T("Qty.", "Кол-во"), T("Price", "Цена"), T("Discount", "Скидка"), T("Tax", "Налог"), T("Total", "Итог") })
            Label(header, cell, "job-table-head");
        for (int i = 0; i < session.Count; i++)
        {
            int index = i;
            var order = session.At(i);
            var row = Panel(table, "job-table");
            Label(row, order.Id);
            Label(row, order.Quantity.ToString());
            Label(row, order.Price.ToString());
            for (int j = 0; j < 3; j++)
            {
                var column = (SpreadsheetSession.Column)j;
                Button(row, Format(column, order.Value(column)), () =>
                {
                    selectedRow = index;
                    selectedColumn = column;
                    Refresh();
                }, selected: selectedRow == i && selectedColumn == column);
            }
        }
        var editor = Panel(Footer, "job-inset");
        editor.AddToClassList("sheet-editor");
        if (selectedRow < 0)
            Label(editor, T("Select a discount, tax or total cell to edit.", "Выберите ячейку скидки, налога или итога."));
        else
        {
            var order = session.At(selectedRow);
            var columnName = selectedColumn == SpreadsheetSession.Column.Discount ? T("Discount", "Скидка") :
                selectedColumn == SpreadsheetSession.Column.Tax ? T("Tax", "Налог") : T("Total", "Итог");
            Label(editor, T($"{order.Id} · {columnName} · Base: {order.Base}", $"{order.Id} · {columnName} · База: {order.Base}"));
            var options = Panel(editor, "job-toolbar");
            foreach (int option in order.Options(selectedColumn))
                Button(options, Format(selectedColumn, option), () => { session.Edit(selectedRow, selectedColumn, option); Refresh(); });
        }
        Button(Actions, T("Check table", "Проверить таблицу"), () => { session.Check(); Refresh(); });
        HintButton();
        if (session.HintVisible && session.FirstIncorrect != null)
            Status(T($"Review order {session.FirstIncorrect}.", $"Перепроверьте заказ {session.FirstIncorrect}."), true);
        else if (session.LastIncorrect > 0)
            Status(T($"Rows with errors: {session.LastIncorrect}.", $"Строк с ошибками: {session.LastIncorrect}."), true);
    }

    private void AlignHeader(GeometryChangedEvent e)
    {
        var header = Reference.Q(className: "sheet-header");
        if (header != null) header.style.width = e.newRect.width;
    }

    private static string Format(SpreadsheetSession.Column column, int value) =>
        column == SpreadsheetSession.Column.Total ? $"{value} ₽" : $"{value}%";
}
