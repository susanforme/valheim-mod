using AllInOne;

internal static class LineChecks
{
    internal static void Run(Action<bool, string> check)
    {
        check(LineCargo.Valid("烤炉 1", 4) && !LineCargo.Valid("炉\n1", 4) && !LineCargo.Valid("<i>", 4)
            && !LineCargo.Valid("炉", 0) && !LineCargo.Valid("$key", 8), "Invalid station label");
        check(LineCargo.Prefer(1, 10, 8, 2, 10, 2) && LineCargo.Prefer(1, 5, 1, 2, 10, 2)
            && !LineCargo.Prefer(5, 5, 0, 0, 0, 0), "Station choice must rank fill before distance");
        Graph(check);
        var queue = new LineCargo();
        check(queue.Add("Coal", 30, true, "炉") && queue.Add("Coal", 7, true, "炉") &&
            queue.Add("Coal", 1, false, "炉") && queue.Lots.Count == 2, "Coalesced different marks");
        var snapshot = queue.Pack();
        for (int i = 1; i < snapshot.Length; i++)
            check(LineCargo.Read(snapshot[..i]) == null, "Truncated outbox accepted");
        queue = LineCargo.Read(snapshot);
        queue.Debit(10);
        queue.Head.Target = "";
        queue = LineCargo.Read(queue.Pack());
        check(queue.Head.Amount == 27 && queue.Head.Target == "" && queue.Head.Marked, "Partial fallback replayed");
        queue.Debit(27);
        check(queue.Head.Amount == 1 && !queue.Head.Marked && queue.Head.Target == "炉", "Second lot lost");
        queue.Debit(1);
        check(LineCargo.Read(queue.Pack()).Head == null, "Spent lot replayed");
        check(!LineCargo.Valid(LineCargo.Graph, 64) &&
            queue.Add("Coal", 7, false, LineCargo.Graph) && queue.Add("Coal", 1, false, "炉") &&
            queue.Add("Coal", 1, false, "") && queue.Lots.Count == 3, "Route types collided");
        queue = LineCargo.Read(queue.Pack());
        int share = LineCargo.Share(queue.Head.Amount, 0, 10, 0, 20);
        check(share == 4 && LineCargo.Share(100, 9, 10, 9, 10) == 1 &&
            LineCargo.Share(12, 10, 10, 10, 10) == 0, "Graph delivery exceeded balanced share or capacity");
        queue.Debit(share);
        queue = LineCargo.Read(queue.Pack());
        check(queue.Head.Amount == 3 && queue.Head.Target == LineCargo.Graph &&
            queue.Lots.Count == 3, "Partial graph delivery lost its route or amount");
        queue.Debit(3);
        check(queue.Head.Target == "炉" && queue.Head.Amount == 1, "Graph dispatch consumed a legacy lot");
    }

    private static void Graph(Action<bool, string> check)
    {
        ZDOID a = new(1), b = new(2), c = new(3);
        var empty = new LinePlan { Id = 3, Anchor = a, Name = "Empty", Paused = true };
        var bytes = new ZPackage();
        empty.Write(bytes);
        var decoded = LinePlan.Read(bytes);
        check(decoded is { Empty: true } && decoded.Anchor == a && decoded.Valid(), "Empty plan rejected on the wire");
        LineGraph.Replace([decoded]);
        check(LineGraph.EmptyPlans.Count == 1 && LineGraph.References(a) && LineGraph.At(a).Count == 0 && !LineGraph.Paused(a),
            "An empty line made its workbench an automation member");
        empty.Anchor = default;
        check(!empty.Valid(), "A line without an anchor cannot be permission checked");
        empty.Anchor = a;
        empty.Links.Add(new(a,b));
        check(!empty.Valid(), "An empty line cannot have links");
        var first = new LinePlan
        {
            Id = 1, Anchor = a, Name = "窑炉", Mode = LineMode.Priority, Revision = 5,
            Nodes = [a, b, c], Links = [new(a, b), new(a, c)], Boxes = [new() { Id = c, Reserve = 10, Item = "Coal" }]
        };
        var packet = new ZPackage();
        var multi = first.Copy();
        multi.Box(c).Item = "Coal\nCopperOre";
        multi.Write(packet);
        var restored = LinePlan.Read(packet)?.Box(c);
        check(restored != null && restored.Accepts("Coal") && restored.Accepts("CopperOre") && !restored.Accepts("Copper") &&
            !first.Box(c).Accepts("CopperOre"), "Multi-filter changed a draft or did not survive replication.");
        foreach (var invalid in new[] { "Coal\n", "Coal\nCoal", "Coal\n$invalid", new string('X', 129) })
        {
            multi.Box(c).Item = invalid;
            check(!multi.Valid(), "Invalid supply list accepted.");
        }
        first.Write(packet);
        var read = LinePlan.Read(packet);
        check(read.Valid() && read.Mode == LineMode.Priority && read.Revision == first.Revision &&
            read.Nodes.SequenceEqual(first.Nodes) && read.Links.SequenceEqual(first.Links) &&
            read.Box(c).Reserve == 10 && read.Box(c).Item == "Coal" && packet.Data.Count == 0, "Line wire fields changed");
        var draft = first.Copy();
        draft.Box(c).Reserve = -1;
        check(!draft.Valid() && first.Box(c).Reserve == 10, "Draft changed shared inventory policy");
        draft = first.Copy();
        draft.Links.Add(new(a, b));
        check(!draft.Valid() && first.Valid(), "Duplicate link or shared draft");
        draft.Links[2] = new(b, new(7));
        check(!draft.Valid(), "Missing endpoint");
        draft.Links[2] = new(b, b);
        check(!draft.Valid(), "Self connection");
        draft = first.Copy();
        draft.Nodes.Add(a);
        check(!draft.Valid(), "Duplicate membership");
        draft = first.Copy();
        draft.Name = "<b>";
        check(!draft.Valid(), "Invalid name");
        var second = new LinePlan { Id = 2, Anchor = a, Name = "高炉", Nodes = [a,b], Links = [new(a,b)] };
        first.Paused = true;
        LineGraph.Replace([first, second]);
        check(!LineGraph.Paused(a) && LineGraph.Paused(c) && !LineGraph.Connected(a,c) &&
            LineGraph.Connected(a,b) && LineGraph.IsBox(c) && LineGraph.At(a).Count == 2, "Paused shared member");
        second.Paused = true;
        LineGraph.Replace([first, second]);
        check(LineGraph.Paused(a) && !LineGraph.Connected(a,b) && LineGraph.HasOutputs(a), "All paused");
        LineGraph.Replace([]);
        check(!LineGraph.Paused(a) && !LineGraph.HasOutputs(a) && !LineGraph.IsBox(c) &&
            LineGraph.EmptyPlans.Count == 0 && !LineGraph.References(a) && LineGraph.At(a).Count == 0 && !LineGraph.Connected(a,b), "World switch retained graph");
        LineNetwork.Ready = false;
        check(StationState.Paused(new()), "Automatic station ran before authoritative graph");
        LineNetwork.Ready = true;
    }
}
