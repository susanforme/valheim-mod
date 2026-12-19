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
        var empty = new LineCanvasLayout([], [], true);
        check(empty.Slots.Count == 0 && empty.Height == 0, "Empty line has content.");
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
