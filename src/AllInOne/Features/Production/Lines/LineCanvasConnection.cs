namespace AllInOne;

internal static partial class LineWindow
{
    internal static bool CanWire => Active && CanEdit && Plan != null && !Partial.Contains(planId);

    // Preview only. Recheck both ends against the live plan on release, then
    // use the same revisioned server edit as the upstream/downstream lists.
    internal static bool CanConnect(ZDOID from, ZDOID to) =>
        CanWire && Plan is { } plan && plan.Nodes.Contains(from) && plan.Nodes.Contains(to) &&
        !plan.Links.Contains(new LineLink(from, to)) &&
        LineCatalog.Compatible(LineCatalog.Find(from), LineCatalog.Find(to));

    internal static void Connect(ZDOID from, ZDOID to)
    {
        if (!CanConnect(from, to))
        {
            Notify(Loc.T("line.cannotConnect"));
            return;
        }
        var draft = Plan.Copy();
        draft.Links.Add(new LineLink(from, to));
        Save(draft);
    }
}
