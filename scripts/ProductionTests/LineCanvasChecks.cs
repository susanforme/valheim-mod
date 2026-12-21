using AllInOne;

internal static class LineCanvasChecks
{
    internal static void Run(Action<bool, string> check)
    {
        List<(int, int)> edges = [(0, 1), (0, 2), (2, 3), (1, 3), (3, 4)];
        var layout = new LineCanvasLayout([1, 2, 2, 3, 2], edges, true);
        check(layout.Slots.Count == 4 && layout.Links.Count == 3 && layout.Width == 4 &&
            layout.Index[1] == layout.Index[2] && layout.Index[4] != layout.Index[1], "Only parallel stations may fold.");
        layout = new LineCanvasLayout([1, 2, 2, 3, 2], edges, false);
        check(layout.Slots.Count == 5 && layout.Links.Count == 5 && layout.Height == 2 &&
            layout.Slots[3].Row == .5f, "Parallel branches were lost on expand.");
        layout = new LineCanvasLayout([1, 0, 2, 3, 2], edges, true);
        check(layout.Slots.Count == 5 && layout.Index[1] != layout.Index[2],
            "A renamed station cannot be folded into an anonymous branch.");
        layout = new LineCanvasLayout(new int[7], [(0, 1), (2, 3), (2, 4), (3, 5), (4, 5)], false);
        check(layout.Links.All(link => layout.Slots[link.From].Column < layout.Slots[link.To].Column),
            "Upstream stations must precede downstream stations regardless of insertion order.");
        check(layout.Slots[0].Row == layout.Slots[1].Row && layout.Slots[2].Row == layout.Slots[5].Row &&
            layout.Slots[2].Top > layout.Slots[0].Row && layout.Slots[6].Row > layout.Slots[4].Row,
            "Separate lines and unconnected stations must occupy distinct rows.");
        var empty = new LineCanvasLayout([], [], true);
        check(empty.Slots.Count == 0 && empty.Height == 0, "Empty line has content.");
        layout = new LineCanvasLayout([1, 2, 3], [(0, 1), (1, 2), (2, 0)], true);
        check(layout.Links.Count == 3 && layout.Width == 3 && layout.ReturnRows.Count == 1 &&
            layout.ReturnRows.TryGetValue(2, out var wood) && wood > 0 && wood < layout.Slots[0].Row,
            "The chest-to-kiln return must have space for the wood icon above the smelter.");
        layout = new LineCanvasLayout([1, 2, 3], [(0, 1), (1, 2), (2, 0), (2, 1)], true);
        check(layout.ReturnRows.Count == 2 && layout.ReturnRows[2] != layout.ReturnRows[3],
            "Wood and ore return arrows overlap when one chest supplies both stations.");
        foreach (int n in new[] { 100, 500, 1000 })
        {
            var parallel = new List<(int, int)>();
            for (int i = 1; i < n - 1; i++)
            {
                parallel.Add((0, i));
                parallel.Add((i, n - 1));
            }
            layout = new LineCanvasLayout(Enumerable.Repeat(1, n).ToArray(), parallel, true);
            check(layout.Slots.Count == 3 && layout.Slots[1].Members.Count == n - 2 &&
                layout.Links.Count == 2 && layout.Width == 3, "A large fan-out must collapse into three visible nodes.");
            var cycle = Enumerable.Range(0, n).Select(i => (i, (i + 1) % n)).ToList();
            foreach (var data in new[] { new List<(int, int)>(), cycle, parallel })
            {
                layout = new LineCanvasLayout(new int[n], data, true);
                check(layout.Slots.Select(s => (s.Column, s.Row)).Distinct().Count() == n &&
                    layout.Slots.All(s => s.Column >= 0 && s.Column < layout.Width && s.Row >= 0 && s.Row < layout.Height)
                    && layout.Links.Count == data.Count, "Isolated or cyclic stations overlap or disappear.");
            }
        }
    }
}
