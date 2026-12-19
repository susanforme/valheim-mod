using System;
using System.Collections.Generic;

namespace AllInOne;

// Build once per graph revision. A chest edge reserves that direction at both
// ends, even while paused or unloaded. Otherwise a nearby unlinked station
// could silently take over, e.g. when the assigned furnace is switched off.
internal static class LineBoxes
{
    private static readonly HashSet<ZDOID> Senders = new(), Receivers = new();
    private static readonly Dictionary<LineLink, List<LineBox>> Routes = new();
    private static readonly Dictionary<ZDOID, List<LineBox>> Defaults = new();
    private static bool indexed;

    internal static void Reset()
    {
        indexed = false;
        Senders.Clear();
        Receivers.Clear();
        Routes.Clear();
        Defaults.Clear();
    }

    private static bool Active
    {
        get
        {
            if (LineGraph.Plans.Count == 0 || !LineSettings.Active) return false;
            if (indexed) return true;
            var boxes = new Dictionary<ZDOID, LineBox>();
            foreach (var plan in LineGraph.Plans)
            {
                boxes.Clear();
                foreach (var box in plan.Boxes)
                {
                    boxes[box.Id] = box;
                    if (!Defaults.TryGetValue(box.Id, out var rules)) Defaults.Add(box.Id, rules = new());
                    if (!plan.Paused) rules.Add(box);
                }
                foreach (var edge in plan.Links)
                {
                    if (!boxes.TryGetValue(edge.From, out var box) && !boxes.TryGetValue(edge.To, out box)) continue;
                    Senders.Add(edge.From);
                    Receivers.Add(edge.To);
                    if (plan.Paused) continue;
                    if (!Routes.TryGetValue(edge, out var rules)) Routes.Add(edge, rules = new());
                    rules.Add(box);
                }
            }
            indexed = true;
            return true;
        }
    }

    internal static bool Routed(ZDOID station) =>
        Active && (Senders.Contains(station) || Receivers.Contains(station));

    internal static bool Managed(ZDOID box) => LineGraph.IsBox(box) && LineSettings.Active;

    internal static bool Linked(ZDOID station, ZDOID box) =>
        Active && (Routes.ContainsKey(new(station, box)) || Routes.ContainsKey(new(box, station)));

    // Ownership requests carry no item. Check an allowed direction now,
    // then check the exact prefab and reserve when acquiring the inventory.
    internal static bool CanRequest(ZDOID station, ZDOID box, bool deposit, bool linked) =>
        Allows(station, box, deposit, null, !linked, linked, out _, anyItem: true);

    // Only an explicit link can extend the ordinary device radius. If several
    // active lines share an edge, any single valid permission suffices. The
    // normal inventory transaction still consumes each item just once.
    internal static bool Allows(ZDOID station, ZDOID box, bool deposit, string prefab,
        bool nearby, bool withinLine, out int reserve, bool anyItem = false)
    {
        reserve = 0;
        if (!Active) return nearby;
        var edge = deposit ? new LineLink(station, box) : new LineLink(box, station);
        List<LineBox> rules;
        if (Senders.Contains(edge.From) || Receivers.Contains(edge.To))
        {
            if (!withinLine || !Routes.TryGetValue(edge, out rules)) return false;
        }
        else
        {
            if (!nearby) return false;
            if (!Defaults.TryGetValue(box, out rules)) return true;
        }
        reserve = int.MaxValue;
        foreach (var rule in rules)
        {
            if (deposit)
            {
                if (rule.Input) return true;
            }
            else if (rule.Output && (anyItem || string.IsNullOrEmpty(rule.Item) || rule.Item == prefab))
                reserve = Math.Min(reserve, rule.Reserve);
        }
        return reserve != int.MaxValue;
    }
}
