using System;
using UnityEngine;

namespace AllInOne;

internal static partial class LineWindow
{
    private static float rowX, rowY, rowWidth;
    private static int rowCount, perPage;

    private static void Detail(LinePlan plan, float x, float y, float w, float h)
    {
        var node = Selected;
        string title = page switch
        {
            Page.Sources => Loc.T("line.sources"),
            Page.Destinations => Loc.T("line.destinations"),
            Page.Members => Loc.T("line.add"),
            Page.Settings => Loc.T("line.settings"),
            Page.Items => Loc.T("line.pick"),
            Page.Membership => Loc.T("line.membership"),
            _ => node?.Name ?? plan?.Name ?? Loc.T("line.edit")
        };
        CellAt(x, y, w, 50, title, icon: page == Page.Details ? node?.Icon : null, gold: true, size: 23);
        rowX = x;
        rowY = y + 56;
        rowWidth = w;
        perPage = Math.Max(1, (int)((h - 105) / 49));
        rowCount = 0;
        if (plan != null && Partial.Contains(plan.Id))
        {
            if (node != null) NodeSettings(plan, node);
            else Row(Loc.T("line.select"), null);
        }
        else if (plan != null && CanEdit && page == Page.Members) Choices(plan, null);
        else if (plan != null && CanEdit && (page == Page.Settings || node == null)) PlanSettings(plan);
        else if (node == null)
        {
            Row(Loc.T("line.select"), null);
            Row(Loc.T("line.priority"), null);
        }
        else if (page == Page.Membership && CanEdit) Membership(node);
        else if (page == Page.Items && plan?.Box(node.Id) != null && CanEdit) Items(plan, node);
        else if (page is Page.Sources or Page.Destinations && plan != null && CanEdit) Choices(plan, node);
        else NodeSettings(plan, node);
        var before = sidePage;
        Pager(x, y + h - 42, w, rowCount, perPage, ref sidePage, value => sidePage = value);
        if (before != sidePage) dirty = true;
    }

    private static void Row(string title, Action action, Sprite icon = null, bool gold = false, Action promote = null)
    {
        int i = rowCount++ - sidePage * perPage;
        if (i < 0 || i >= perPage) return;
        float y = rowY + i * 49;
        CellAt(rowX, y, promote == null ? rowWidth : rowWidth - 78, 43, title, action, icon, gold);
        if (promote != null) CellAt(rowX + rowWidth - 74, y, 74, 43, Loc.T("line.first"), promote);
    }
}
