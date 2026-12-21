using System;
using System.Collections.Generic;

namespace AllInOne;

// Grid coordinates are independent of the UI scale. Rebuild only on topology changes.
internal sealed class LineCanvasLayout
{
    internal sealed class Slot(int index)
    {
        internal readonly List<int> Members = new() { index };
        internal readonly List<int> Outputs = new();
        private Slot parent;
        internal Slot Component => parent == null ? this : parent = parent.Component;
        internal void Join(Slot other)
        {
            var a = Component;
            var b = other.Component;
            if (a != b) b.parent = a;
        }

        internal int Column, Pending;
        internal float Top, Row;
    }

    internal readonly List<Slot> Slots = new();
    internal readonly List<(int From, int To, int Edge)> Links = new();
    internal readonly int[] Index;
    internal int Width;
    internal float Height;
    internal readonly Dictionary<int, float> ReturnRows = new();

    internal LineCanvasLayout(int[] prefabs, List<(int From, int To)> edges, bool fold)
    {
        Index = new int[prefabs.Length];
        var ports = new List<int>[prefabs.Length];
        foreach (var (from, to) in edges)
        {
            if (from == to) continue;
            (ports[from] ??= new()).Add(to + 1);
            (ports[to] ??= new()).Add(-from - 1);
        }
        // Fold only true parallel branches. Two furnaces with different sources
        // or destinations must never appear to share a connection.
        var parallel = new Dictionary<(int, string), int>();
        for (int i = 0; i < prefabs.Length; ++i)
        {
            if (fold && ports[i] != null && prefabs[i] != 0)
            {
                ports[i].Sort();
                var key = (prefabs[i], string.Join(",", ports[i]));
                if (parallel.TryGetValue(key, out var slot))
                {
                    Slots[slot].Members.Add(i);
                    Index[i] = slot;
                    continue;
                }
                parallel.Add(key, Slots.Count);
            }
            Index[i] = Slots.Count;
            Slots.Add(new Slot(i));
        }
        var seen = new HashSet<(int, int)>();
        for (int i = 0; i < edges.Count; ++i)
        {
            int a = Index[edges[i].From], b = Index[edges[i].To];
            if (a == b || !seen.Add((a, b))) continue;
            Slots[a].Join(Slots[b]);
            Slots[a].Outputs.Add(b);
            ++Slots[b].Pending;
            Links.Add((a, b, i));
        }
        Position();
    }

    private void Position()
    {
        var ready = new Queue<Slot>();
        int loose = 0;
        foreach (var slot in Slots)
        {
            if (slot.Pending > 0) continue;
            if (slot.Outputs.Count > 0) ready.Enqueue(slot);
            else
            {
                slot.Column = -1;
                ++loose;
            }
        }

        var branches = new Dictionary<Slot, List<Slot>>();
        int next = 0;
        while (true)
        {
            if (ready.Count == 0)
            {
                // A loop can occur with shared chests. Break it for display only.
                while (next < Slots.Count && Slots[next].Pending <= 0) ++next;
                if (next == Slots.Count) break;
                ready.Enqueue(Slots[next]);
            }
            var slot = ready.Dequeue();
            slot.Pending = -1;
            Width = Math.Max(Width, slot.Column + 1);
            var component = slot.Component;
            if (!branches.TryGetValue(component, out var branch)) branches.Add(component, branch = new());
            branch.Add(slot);
            foreach (int child in slot.Outputs)
            {
                var target = Slots[child];
                if (target.Pending <= 0) continue;
                target.Column = Math.Max(target.Column, slot.Column + 1);
                if (--target.Pending == 0) ready.Enqueue(target);
            }
        }
        // Center fan-outs within their own connected branch. A short, unrelated
        // line must not pass between a long line's sources and destinations.
        // Reserve space above the nodes for return arrows and their product
        // icons. Keep the original edge index even when parallel nodes fold.
        var returns = new Dictionary<Slot, List<int>>();
        foreach (var link in Links)
        {
            var source = Slots[link.From];
            if (Slots[link.To].Column > source.Column) continue;
            if (!returns.TryGetValue(source.Component, out var list)) returns[source.Component] = list = new();
            list.Add(link.Edge);
        }
        var counts = new int[Width];
        foreach (var branch in branches.Values)
        {
            if (returns.TryGetValue(branch[0].Component, out var edges))
                foreach (int edge in edges)
                {
                    ReturnRows[edge] = Height + .16f;
                    Height += .32f;
                }
            int rows = 0;
            foreach (var slot in branch)
            {
                slot.Row = counts[slot.Column]++;
                rows = Math.Max(rows, counts[slot.Column]);
            }
            foreach (var slot in branch)
            {
                slot.Top = Height;
                slot.Row += Height + (rows - counts[slot.Column]) * .5f;
            }
            Height += rows;
            foreach (var slot in branch) counts[slot.Column] = 0;
        }

        int columns = (int)Math.Ceiling(Math.Sqrt(loose)), n = 0;
        foreach (var slot in Slots)
        {
            if (slot.Column < 0)
            {
                slot.Column = n % columns;
                slot.Row = Height + n / columns;
                ++n;
            }
        }
        Width = Math.Max(Width, columns);
        if (columns > 0) Height += (loose + columns - 1) / columns;
    }
}
