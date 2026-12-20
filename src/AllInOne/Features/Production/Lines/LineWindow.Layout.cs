using System;
using System.Collections.Generic;
using UnityEngine;
using Entry = AllInOne.LineCatalog.Entry;

namespace AllInOne;

internal static partial class LineWindow
{
    private static string Heading(Group tab) => tab switch
    {
        Group.Chests => Loc.T("line.chests"),
        Group.Free => Loc.T("line.unassigned"),
        Group.Plan => Plan?.Name ?? "",
        _ => Loc.T("line.stations")
    };

    private static string Status(Entry node) => node.Paused ? Loc.T("line.paused") :
        !LineSettings.Active ? Loc.T("line.off") :
        !node.Box && LineDispatch.HasOutput(node.Record) ? Loc.T("line.pending") : Loc.T("line.on");

    private static void Layout()
    {
        used = 0;
        root.sizeDelta = size;
        float width = size.x, height = size.y;
        bool wide = width >= 1120, narrow = width < 810;
        float x = 24, top = 80, area = height - 150;
        bool sidebarOnly = narrow && showSidebar;
        bool detailOnly = !wide && showDetail && !sidebarOnly;
        if (narrow)
            CellAt(20, 20, 120, 43, showSidebar ? Loc.T("logistics.window.back") : Loc.T("line.lines"),
                () => { showSidebar = !showSidebar; dirty = true; });
        float inset = narrow ? 154 : 132;
        CellAt(inset, 16, width - inset * 2, 49, Loc.T("line.overview"), gold: true, size: 32);
        CellAt(width - 128, 20, 106, 43, Loc.T("line.close"), Close);

        if (!narrow || sidebarOnly)
        {
            float left = sidebarOnly ? width - 48 : 236;
            SideBar(x, top, left, area);
            x += left + 20;
        }
        var plan = Plan;
        float center = width - x - 24 - (wide ? 364 : 0);
        bool draw = !sidebarOnly && !detailOnly;
        viewport.gameObject.SetActive(draw && plan != null);
        if (draw)
        {
            if (plan == null)
                Directory(x, top, center, area);
            else
                Diagram(plan, x, top, center, area);
        }
        if (wide || detailOnly)
        {
            float right = wide ? width - 368 : x, w = wide ? 344 : center;
            if (detailOnly || page != Page.Details)
            {
                CellAt(right, top, w, 42, Loc.T("logistics.window.back"), () =>
                {
                    if (page == Page.Details || Selected == null) showDetail = false;
                    Back();
                });
                top += 50;
                area -= 50;
            }
            Detail(plan, right, top, w, area);
        }
        var hint = !inside ? Loc.T("line.outside") :
            !LineSettings.Active ? Loc.T("line.off") :
            !LineNetwork.Ready ? Loc.T("line.sync") :
            plan is { Empty: true } ? Loc.T("line.empty") :
            plan != null ? Loc.T("line.routeHint") : Loc.T("line.startHint");
        CellAt(22, height - 60, width - 44, 42, notice.Length > 0 ? notice : hint, gold: notice.Length > 0, size: 18);
        FinishCells();
    }

    private static int LinesPerPage(float height) => Mathf.Max(1, (int)((height - 298) / 50));

    private static void SideBar(float x, float y, float w, float h)
    {
        for (int i = 0; i < 3; i++)
        {
            var tab = (Group)i;
            CellAt(x, y + i * 50, w, 44, Heading(tab), () => Navigate(tab), gold: group == tab, recipe: true);
        }
        CellAt(x, y + 156, w, 36, Loc.T("line.lines"), gold: true, size: 23);
        int count = LinesPerPage(h);
        int start = Pager(x, y + h - 96, w, Plans.Count, count, ref listPage, i => listPage = i);
        for (int i = start; i < Math.Min(start + count, Plans.Count); i++)
        {
            var line = Plans[i];
            string name = line.Paused ? Loc.T("line.stopped", line.Name) : line.Name;
            CellAt(x, y + 198 + (i - start) * 50, w, 44, name, () => Navigate(Group.Plan, line.Id), gold: line.Id == planId, recipe: true);
        }
        if (CanEdit) CellAt(x, y + h - 45, w, 45, Loc.T("line.new"), NewLine);
    }

    private static int Pager(float x, float y, float w, int total, int count, ref int index, Action<int> set)
    {
        int pages = Math.Max(1, (total + count - 1) / count);
        int current = index = Mathf.Clamp(index, 0, pages - 1);
        if (pages > 1)
        {
            CellAt(x, y, 62, 40, Loc.T("line.prev"), () => { set((current + pages - 1) % pages); dirty = true; });
            CellAt(x + 63, y, w - 126, 40, Loc.T("line.page", current + 1, pages));
            CellAt(x + w - 62, y, 62, 40, Loc.T("line.next"), () => { set((current + 1) % pages); dirty = true; });
        }
        return current * count;
    }

    private static void Directory(float x, float y, float w, float h)
    {
        Results.Clear();
        foreach (var node in LineCatalog.Entries)
        {
            if (!node.Available || group == Group.Stations && node.Box || group == Group.Chests && !node.Box ||
                group == Group.Free && LineGraph.At(node.Id) is { Count: > 0 }) continue;
            Results.Add(node);
        }
        CellAt(x, y, w, 42, Heading(group), gold: true, size: 24);
        if (Results.Count == 0) CellAt(x, y + 65, w, 42, inside ? Loc.T("line.noMatch") : Loc.T("line.outside"));
        int columns = Math.Max(1, (int)(w / 325)), rows = Math.Max(1, (int)((h - 102) / 67));
        int count = rows * columns;
        int start = Pager(x, y + h - 42, w, Results.Count, count, ref mainPage, i => mainPage = i);
        float pitch = (w + 8) / columns;
        for (int i = start; i < Math.Min(start + count, Results.Count); i++)
        {
            var entry = Results[i];
            int slot = i - start;
            string label = Loc.T("line.distance", entry.Name, entry.Distance);
            CellAt(x + slot % columns * pitch, y + 52 + slot / columns * 67, pitch - 8, 60,
                label, () => Select(entry.Id), entry.Icon, entry.Id == selection, 21, label);
        }
    }

    private static void Diagram(LinePlan plan, float x, float y, float w, float h)
    {
        CellAt(x, y, w, 42, plan.Paused ? Loc.T("line.stopped", plan.Name) : plan.Name, gold: true, size: 24);
        float step = (w + 6) / 3;
        if (Partial.Contains(plan.Id)) CellAt(x, y + 46, step * 2 - 6, 44, Loc.T("line.unloaded"));
        else if (CanEdit)
        {
            CellAt(x, y + 46, step - 6, 44, Loc.T("line.settings"), () => Visit(Page.Settings));
            CellAt(x + step, y + 46, step - 6, 44, Loc.T("line.add"), () => Visit(Page.Members));
        }
        CellAt(x + step * 2, y + 46, step - 6, 44, Loc.T("line.fit"), graph.Fit);
        Place(viewport, x, y + 101, w, h - 101);
        Nodes.Clear();
        Edges.Clear();
        foreach (var id in plan.Nodes)
        {
            var entry = LineCatalog.Find(id);
            if (entry != null)
                Nodes.Add(new LineCanvas.Node(id, entry.Icon, entry.Name, entry.Paused || plan.Paused,
                    entry.Record.GetPrefab(), entry.Type, plan.Paused ? Loc.T("line.paused") : Status(entry)));
        }
        // Only share the read-only inventory view during this diagram layout.
        var inventory = new Dictionary<ZDOID, List<ItemDrop>>();
        foreach (var edge in plan.Links)
        {
            var from = LineCatalog.Find(edge.From);
            var to = LineCatalog.Find(edge.To);
            if (from != null && to != null)
                Edges.Add(new LineCanvas.Edge(edge.From, edge.To, LineCatalog.Products(from, to, from.Box ? plan.Box(edge.From) : null, inventory)));
        }
        graph.Render(Nodes, Edges, selection, resetView);
        if (plan.Empty && CanEdit)
            CellAt(x + w * .2f, y + (h + 101) / 2 - 24, w * .6f, 48, Loc.T("line.add"), () => Visit(Page.Members));
        resetView = false;
    }
}
