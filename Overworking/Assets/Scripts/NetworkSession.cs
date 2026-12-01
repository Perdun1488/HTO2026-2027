using System;
using System.Collections.Generic;

public sealed class NetworkSession : CampaignJobSession
{
    public enum Node { PC, A, B, C, D, E, F, G, H, I, S1, S2 }
    public enum Result { Ready, Missing, WrongServer, Outage, Overload, LinkFailed, Success }
    public readonly struct Link
    {
        public readonly Node From, To;
        public readonly int Capacity;
        public Link(Node from, Node to, int capacity) { From = from; To = to; Capacity = capacity; }
    }

    private readonly List<Link> links = new List<Link>
    {
        new Link(Node.PC,Node.A,5), new Link(Node.A,Node.B,3), new Link(Node.A,Node.C,3), new Link(Node.A,Node.D,2),
        new Link(Node.B,Node.E,3), new Link(Node.B,Node.F,2), new Link(Node.C,Node.E,2), new Link(Node.C,Node.F,3),
        new Link(Node.D,Node.F,2), new Link(Node.D,Node.G,2), new Link(Node.E,Node.H,3), new Link(Node.E,Node.I,2),
        new Link(Node.F,Node.H,3), new Link(Node.F,Node.I,2), new Link(Node.G,Node.I,2), new Link(Node.H,Node.S1,3),
        new Link(Node.H,Node.S2,2), new Link(Node.I,Node.S2,2), new Link(Node.I,Node.S1,2),
        new Link(Node.PC,Node.D,5), new Link(Node.G,Node.S2,2)
    };

    private readonly List<Node>[] routes = { new List<Node> { Node.PC }, new List<Node> { Node.PC } };
    public IReadOnlyList<Link> Links => links;
    public IReadOnlyList<Node> Route(int flow) => routes[flow];
    public static int Demand(int flow) => 3 - flow;
    public static Node Destination(int flow) => flow == 0 ? Node.S1 : Node.S2;
    public const int RequiredOutages = 3;
    private readonly List<Link> failedLinks = new List<Link>();
    public int OutageCount => failedLinks.Count;
    public Link? FailedLink => OutageCount == 0 ? null : failedLinks[OutageCount - 1];
    public bool Outage => OutageCount != 0;
    public Result LastResult { get; private set; }
    public override int ArtifactVersion => Code == null ? 0 : 2;

    public bool Failed(Link edge) => failedLinks.Exists(link => SameLink(edge, link));

    private static bool SameLink(Link left, Link right) => left.From == right.From && left.To == right.To;

    public bool Uses(int flow, Link edge)
    {
        var route = routes[flow];
        for (int i = 1; i < route.Count; i++)
            if (route[i - 1] == edge.From && route[i] == edge.To) return true;
        return false;
    }

    public int Load(Link edge) => (Uses(0, edge) ? Demand(0) : 0) + (Uses(1, edge) ? Demand(1) : 0);

    public bool CanAppend(int flow, Node node)
    {
        if (Code != null || (uint)flow >= routes.Length) return false;
        var route = routes[flow];
        var tail = route[route.Count - 1];
        if (route.Count >= 7 || route.Contains(node) || tail >= Node.S1 ||
            (node >= Node.S1 && node != Destination(flow))) return false;
        return links.Exists(edge => edge.From == tail && edge.To == node && !Failed(edge));
    }

    public void Append(int flow, Node node)
    {
        if (!CanAppend(flow, node)) return;
        routes[flow].Add(node);
        Edited();
    }

    public void Undo(int flow)
    {
        if (Code != null || (uint)flow >= routes.Length || routes[flow].Count <= 1) return;
        routes[flow].RemoveAt(routes[flow].Count - 1);
        Edited();
    }

    public void Clear(int flow)
    {
        if (Code != null || (uint)flow >= routes.Length || routes[flow].Count <= 1) return;
        routes[flow].RemoveRange(1, routes[flow].Count - 1);
        Edited();
    }

    private void Edited()
    {
        LastResult = Result.Ready;
        Touch();
    }

    public void Check()
    {
        if (Code != null) return;
        LastResult = Validate();
        if (LastResult != Result.Success)
        {
            Reject();
            return;
        }

        if (OutageCount == RequiredOutages) Finish("NET");
        else
        {
            failedLinks.Add(ChooseOutage());
            LastResult = Result.LinkFailed;
            NextPhase();
        }
    }

    private Link ChooseOutage()
    {
        // The expanded graph has a valid candidate for every reachable route pair
        // through all three outages. Check against previous failures as well.
        var candidates = links.FindAll(link => !Failed(link) && Load(link) > 0 && HasCompatibleRoutes(link));
        return candidates[UnityEngine.Random.Range(0, candidates.Count)];
    }

    private bool HasCompatibleRoutes(Link excluded)
    {
        var first = ValidPaths(0, excluded);
        var second = ValidPaths(1, excluded);
        foreach (var route in first)
            foreach (var other in second)
                if (!route.Exists(link => link.Capacity < 5 && other.Exists(edge => SameLink(link, edge)))) return true;
        return false;
    }

    private List<List<Link>> ValidPaths(int flow, Link excluded)
    {
        var result = new List<List<Link>>();
        var path = new List<Link>();
        var visited = new HashSet<Node> { Node.PC };

        void Visit(Node node)
        {
            if (node == Destination(flow))
            {
                result.Add(new List<Link>(path));
                return;
            }
            if (node >= Node.S1 || path.Count == 6) return;
            foreach (var edge in links)
            {
                if (edge.From != node || edge.Capacity < Demand(flow) || Failed(edge) || SameLink(edge, excluded) || !visited.Add(edge.To))
                    continue;
                path.Add(edge);
                Visit(edge.To);
                path.RemoveAt(path.Count - 1);
                visited.Remove(edge.To);
            }
        }

        Visit(Node.PC);
        return result;
    }

    private Result Validate()
    {
        foreach (var link in links)
            if (Failed(link) && Load(link) > 0) return Result.Outage;

        for (int flow = 0; flow < routes.Length; flow++)
        {
            var route = routes[flow];
            Node tail = route[route.Count - 1];
            if (tail < Node.S1) return Result.Missing;
            if (tail != Destination(flow)) return Result.WrongServer;
        }

        foreach (var link in links)
            if (Load(link) > link.Capacity) return Result.Overload;

        return Result.Success;
    }
}
