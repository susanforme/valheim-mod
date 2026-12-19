using System;
using System.Collections.Generic;

namespace AllInOne;

internal enum LineMode { Balanced, Ordered, Priority }
internal readonly record struct LineLink(ZDOID From, ZDOID To);

internal sealed class LineBox
{
    internal ZDOID Id;
    internal bool Input = true, Output = true;
    internal int Reserve;
    internal string Item = "";
    internal LineBox Copy() => (LineBox)MemberwiseClone();
}

// Edges belong to the line, not to both endpoints. Their order is the priority
// order. A draft never shares editable lists or box settings with the live graph.
internal sealed class LinePlan
{
    internal long Id;
    internal int Revision;
    internal string Name = "";
    internal ZDOID Anchor;
    internal bool Paused;
    internal LineMode Mode;
    internal List<ZDOID> Nodes = new();
    internal List<LineLink> Links = new();
    internal List<LineBox> Boxes = new();

    // Only an empty line uses a workbench as its anchor. It never participates
    // in automation. The first real member takes over as the normal anchor.
    internal bool Empty => Nodes.Count == 0;
    internal IEnumerable<ZDOID> Addresses => Empty ? new[] { Anchor } : Nodes;

    internal LineBox Box(ZDOID id)
    {
        foreach (var box in Boxes) if (box.Id == id) return box;
        return null;
    }

    internal LinePlan Copy()
    {
        var copy = (LinePlan)MemberwiseClone();
        copy.Nodes = new(Nodes);
        copy.Links = new(Links);
        copy.Boxes = Boxes.ConvertAll(box => box.Copy());
        return copy;
    }

    internal bool Valid()
    {
        if (Id <= 0 || Revision < 0 || string.IsNullOrEmpty(Name) || !LineCargo.Valid(Name, 32) ||
            (uint)Mode > (uint)LineMode.Priority || Nodes.Count > 256 || Anchor == default ||
            Boxes.Count > Nodes.Count || Links.Count > 512) return false;
        var nodes = new HashSet<ZDOID>(Nodes);
        if (nodes.Count != Nodes.Count || nodes.Contains(default) || !Empty && !nodes.Contains(Anchor)) return false;
        var boxes = new HashSet<ZDOID>();
        foreach (var box in Boxes)
            if (!nodes.Contains(box.Id) || !boxes.Add(box.Id) || box.Reserve is < 0 or > 1000000 ||
                !LineCargo.Valid(box.Item, 128)) return false;
        var unique = new HashSet<LineLink>();
        foreach (var edge in Links)
            if (edge.From == edge.To || !nodes.Contains(edge.From) || !nodes.Contains(edge.To) ||
                boxes.Contains(edge.From) && boxes.Contains(edge.To) || !unique.Add(edge)) return false;
        return true;
    }

    internal void Write(ZPackage packet)
    {
        packet.Write(Id);
        packet.Write(Revision);
        packet.Write(Name);
        packet.Write(Anchor);
        packet.Write(Paused);
        packet.Write((int)Mode);
        packet.Write(Nodes.Count);
        foreach (var node in Nodes) packet.Write(node);
        packet.Write(Links.Count);
        foreach (var edge in Links)
        {
            packet.Write(edge.From);
            packet.Write(edge.To);
        }
        packet.Write(Boxes.Count);
        foreach (var box in Boxes)
        {
            packet.Write(box.Id);
            packet.Write(box.Input);
            packet.Write(box.Output);
            packet.Write(box.Reserve);
            packet.Write(box.Item);
        }
    }

    internal static LinePlan Read(ZPackage packet, Func<ZPackage, ZDOID> readId = null)
    {
        ZDOID Node() => readId == null ? packet.ReadZDOID() : readId(packet);
        var plan = new LinePlan
        {
            Id = packet.ReadLong(), Revision = packet.ReadInt(), Name = packet.ReadString(),
            Anchor = Node(), Paused = packet.ReadBool(), Mode = (LineMode)packet.ReadInt()
        };
        int count = packet.ReadInt();
        if (count is < 0 or > 256) return null;
        for (int i = 0; i < count; i++) plan.Nodes.Add(Node());
        count = packet.ReadInt();
        if (count is < 0 or > 512) return null;
        for (int i = 0; i < count; i++) plan.Links.Add(new(Node(), Node()));
        count = packet.ReadInt();
        if (count < 0 || count > plan.Nodes.Count) return null;
        for (int i = 0; i < count; i++)
            plan.Boxes.Add(new()
            {
                Id = Node(), Input = packet.ReadBool(), Output = packet.ReadBool(),
                Reserve = packet.ReadInt(), Item = packet.ReadString()
            });
        return plan.Valid() ? plan : null;
    }
}

// Rebuild indexes only when an authoritative snapshot changes. The hot paths
// (station updates and inventory access) never scan all lines in the world.
internal static class LineGraph
{
    internal static int Version { get; private set; }
    internal static IReadOnlyList<LinePlan> Plans { get; private set; } = Array.Empty<LinePlan>();
    private static readonly List<LinePlan> Empty = new();
    internal static readonly List<LinePlan> EmptyPlans = new();
    private static readonly Dictionary<ZDOID, List<LinePlan>> Memberships = new();
    private static readonly HashSet<ZDOID> Benches = new();
    internal static bool References(ZDOID id) => Memberships.ContainsKey(id) || Benches.Contains(id);
    private static readonly HashSet<ZDOID> Boxes = new(), Outputs = new(), Running = new();
    private static readonly HashSet<LineLink> Active = new();

    private static readonly Dictionary<ZDOID, List<ZDOID>> Outgoing = new();
    internal static IReadOnlyList<ZDOID> Targets(ZDOID id) =>
        Outgoing.TryGetValue(id, out var targets) ? targets : Array.Empty<ZDOID>();

    internal static List<LinePlan> At(ZDOID id) => Memberships.TryGetValue(id, out var value) ? value : Empty;
    internal static bool IsBox(ZDOID id) => Boxes.Contains(id);
    internal static bool HasOutputs(ZDOID id) => Outputs.Contains(id);
    internal static bool Connected(ZDOID from, ZDOID to) => Active.Contains(new(from, to));
    internal static bool Paused(ZDOID id) => Memberships.ContainsKey(id) && !Running.Contains(id);

    internal static void Replace(IReadOnlyList<LinePlan> plans)
    {
        Plans = plans ?? Array.Empty<LinePlan>();
        Memberships.Clear();
        EmptyPlans.Clear();
        Benches.Clear();
        Active.Clear();
        Outputs.Clear();
        Outgoing.Clear();
        Running.Clear();
        Boxes.Clear();
        foreach (var plan in Plans)
        {
            if (plan.Empty)
            {
                EmptyPlans.Add(plan);
                Benches.Add(plan.Anchor);
                continue;
            }
            foreach (var id in plan.Nodes)
            {
                if (!Memberships.TryGetValue(id, out var owners)) Memberships[id] = owners = new();
                owners.Add(plan);
                if (!plan.Paused) Running.Add(id);
            }
            foreach (var box in plan.Boxes) Boxes.Add(box.Id);
            foreach (var link in plan.Links)
            {
                Outputs.Add(link.From);
                if (plan.Paused || !Active.Add(link)) continue;
                if (!Outgoing.TryGetValue(link.From, out var targets)) Outgoing[link.From] = targets = new();
                targets.Add(link.To);
            }
        }
        Version++;
        LineBoxes.Reset();
    }
}
