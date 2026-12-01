using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Node = NetworkSession.Node;

public sealed class NetworkWindow : CampaignJobWindow
{
    private static readonly Vector2[] positions =
    {
        new Vector2(.05f,.50f), new Vector2(.20f,.50f),
        new Vector2(.35f,.18f), new Vector2(.35f,.50f), new Vector2(.35f,.82f),
        new Vector2(.51f,.18f), new Vector2(.51f,.50f), new Vector2(.51f,.82f),
        new Vector2(.68f,.26f), new Vector2(.68f,.74f), new Vector2(.92f,.26f), new Vector2(.92f,.74f)
    };

    private NetworkSession session;
    private int flow;
    protected override CampaignJobSession Job => session;

    public override void Setup(DesktopManager owner, WindowData data)
    {
        session = owner.Network;
        OpenJob(owner, "Network Repair", "Восстановление сети");
    }

    protected override void Render()
    {
        if (ShowCode()) return;
        Label(Reference, T("Server routing · shared capacity", "Маршруты к серверам · общая ёмкость"), "job-heading");
        Label(Content, T("Choose a stream, then click reachable nodes in order. Shared links must carry the sum of both streams.",
            "Выберите поток и по очереди нажимайте доступные узлы. Общий канал должен выдерживать сумму обоих потоков."), "job-copy");
        var toolbar = Panel(Content, "job-toolbar");
        for (int i = 0; i < 2; i++)
        {
            int stream = i;
            Button(toolbar, $"{NetworkSession.Destination(i)} — {NetworkSession.Demand(i)}",
                () => { flow = stream; Refresh(); }, selected: flow == i);
        }
        string failedLink = session.FailedLink is NetworkSession.Link failedEdge ? $"{failedEdge.From}→{failedEdge.To}" : "";
        string progress = $"{session.OutageCount}/{NetworkSession.RequiredOutages}";
        if (session.Outage)
            Label(Reference, T($"Outage {progress}: {failedLink} is down. Reroute the affected stream and test again.",
                $"Авария {progress}: канал {failedLink} отключён. Перестройте повреждённый маршрут и повторите тест."), "job-notice");
        else
            Label(Reference, T($"Outages handled: {progress}", $"Аварии: {progress}"), "job-copy");

        var graph = Panel(Content, "network-graph");
        graph.generateVisualContent += ctx => DrawGraph(ctx, graph.contentRect.size);
        AddLoadLabels(graph);
        foreach (Node node in Enum.GetValues(typeof(Node)))
        {
            Vector2 position = positions[(int)node];
            var b = Button(graph, node.ToString(), () => { session.Append(flow, node); Refresh(); }, session.CanAppend(flow, node));
            b.AddToClassList("network-node");
            b.style.left = Length.Percent(position.x * 100f);
            b.style.top = Length.Percent(position.y * 100f);
        }

        for (int i = 0; i < 2; i++)
            Label(Content, $"{NetworkSession.Destination(i)} ({NetworkSession.Demand(i)}): " +
                string.Join(" → ", session.Route(i)), "job-copy");

        var loads = Panel(Content, "job-inset");
        Label(loads, T("Links · used / capacity · streams", "Каналы · нагрузка / ёмкость · потоки"));
        var grid = Panel(loads, "network-links");
        foreach (var edge in session.Links)
        {
            bool failed = session.Failed(edge);
            int load = session.Load(edge);
            string streams = (session.Uses(0, edge) ? " S1" : "") + (session.Uses(1, edge) ? " S2" : "");
            string mark = failed ? T(" · DOWN", " · АВАРИЯ") : load > edge.Capacity ? T(" · OVERLOAD", " · ПЕРЕГРУЗКА") : "";
            Label(grid, $"{edge.From}→{edge.To} {load}/{edge.Capacity}{streams}{mark}", mark.Length == 0 ? null : "job-error");
        }
        Button(Actions, T("Undo step", "Шаг назад"), () => { session.Undo(flow); Refresh(); }, session.Route(flow).Count > 1);
        Button(Actions, T("Clear route", "Очистить маршрут"), () => { session.Clear(flow); Refresh(); }, session.Route(flow).Count > 1);
        Button(Actions, T("Test connection", "Тест соединения"), () => { session.Check(); Refresh(); });
        HintButton();
        string feedback = session.LastResult switch
        {
            NetworkSession.Result.Missing => T("Complete both routes to their designated servers.", "Доведите оба маршрута до назначенных серверов."),
            NetworkSession.Result.WrongServer => T("A route reaches the wrong server.", "Маршрут ведёт к другому серверу."),
            NetworkSession.Result.Overload => T("One or more links are overloaded. Check their capacity.", "Каналы перегружены. Сверьте пропускную способность."),
            NetworkSession.Result.Outage => T($"A route still uses the failed link {failedLink}.", $"Маршрут всё ещё проходит через аварийный канал {failedLink}."),
            NetworkSession.Result.LinkFailed => T($"Connection verified. Outage {progress} detected.",
                $"Связь подтверждена. Обнаружена авария {progress}."),
            _ => ""
        };
        Status(feedback, session.LastResult >= NetworkSession.Result.Missing && session.LastResult <= NetworkSession.Result.Overload);
        if (session.HintVisible)
            Status(T("If a shared channel is overloaded, branch onto different links. Undo the affected route up to the failed link.",
                "Если общий канал перегружен, разведите потоки. При аварии вернитесь по маршруту до разрыва."));
    }

    private void AddLoadLabels(VisualElement graph)
    {
        var captions = new List<Label>();
        foreach (var edge in session.Links)
        {
            var caption = Label(graph, $"{session.Load(edge)}/{edge.Capacity}", "network-capacity");
            caption.tooltip = $"{edge.From}→{edge.To}: {caption.text}";
            caption.EnableInClassList("network-capacity-alert", session.Failed(edge) || session.Load(edge) > edge.Capacity);
            captions.Add(caption);
        }
        graph.RegisterCallback<GeometryChangedEvent>(_ =>
        {
            Vector2 size = graph.contentRect.size;
            var occupied = new List<Rect>();
            foreach (var point in positions)
            {
                Vector2 center = Vector2.Scale(point, size);
                occupied.Add(new Rect(center.x - 16, center.y - 12, 32, 24));
            }
            for (int i = 0; i < captions.Count; i++)
            {
                var edge = session.Links[i];
                Vector2 start = Vector2.Scale(positions[(int)edge.From], size);
                Vector2 end = Vector2.Scale(positions[(int)edge.To], size);
                Rect label = FindCaptionPosition(start, end, size, occupied);
                captions[i].style.left = label.xMin;
                captions[i].style.top = label.yMin;
                occupied.Add(label);
            }
        });
    }

    private static Rect FindCaptionPosition(Vector2 start, Vector2 end, Vector2 size, List<Rect> occupied)
    {
        Vector2 side = Vector2.Perpendicular((end - start).normalized);
        Rect label = new Rect();
        foreach (float offset in new[] { -8f, 8f, -18f, 18f, -26f, 26f })
        {
            foreach (float along in new[] { .5f, .38f, .62f, .26f, .74f })
            {
                Vector2 p = Vector2.Lerp(start, end, along) + side * offset;
                label = new Rect(Mathf.Clamp(p.x - 11, 0, size.x - 22), Mathf.Clamp(p.y - 7, 0, size.y - 14), 22, 14);
                if (!occupied.Exists(r => r.Overlaps(label))) return label;
            }
        }
        return label;
    }

    private void DrawGraph(MeshGenerationContext ctx, Vector2 size)
    {
        var painter = ctx.painter2D;
        painter.lineWidth = 1f;
        painter.strokeColor = new Color32(41, 67, 47, 255);
        for (int x = 0; x < size.x; x += 16) Line(painter, new Vector2(x, 0), new Vector2(x, size.y));
        for (int y = 0; y < size.y; y += 16) Line(painter, new Vector2(0, y), new Vector2(size.x, y));
        foreach (var edge in session.Links)
        {
            Vector2 start = Vector2.Scale(positions[(int)edge.From], size);
            Vector2 end = Vector2.Scale(positions[(int)edge.To], size);
            Vector2 direction = (end - start).normalized;
            Vector2 side = Vector2.Perpendicular(direction);
            start += direction * 16f;
            end -= direction * 18f;
            bool first = session.Uses(0, edge), second = session.Uses(1, edge);
            bool bad = session.Failed(edge) || session.Load(edge) > edge.Capacity;
            painter.lineWidth = first || second || bad ? 2.5f : 1.5f;
            painter.strokeColor = bad ? new Color32(255, 105, 105, 255) : first ? new Color32(140, 240, 118, 255) :
                second ? new Color32(124, 193, 255, 255) : new Color32(139, 154, 144, 255);
            Line(painter, start, end);
            Line(painter, end - direction * 6 + side * 3, end);
            Line(painter, end - direction * 6 - side * 3, end);
            if (session.Failed(edge))
            {
                Vector2 center = (start + end) * 0.5f;
                Line(painter, center - direction * 5 - side * 5, center + direction * 5 + side * 5);
                Line(painter, center - direction * 5 + side * 5, center + direction * 5 - side * 5);
            }
            else if (first && second && !bad)
            {
                painter.strokeColor = new Color32(124, 193, 255, 255);
                Line(painter, start + side * 3, end + side * 3);
            }
        }
    }

    private static void Line(Painter2D painter, Vector2 a, Vector2 b)
    {
        painter.BeginPath();
        painter.MoveTo(a);
        painter.LineTo(b);
        painter.Stroke();
    }
}
