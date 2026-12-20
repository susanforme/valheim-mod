namespace AllInOne;

internal static class LineSettings { internal static bool Active = true; }
internal static class LineNetwork { internal static bool Ready = true; }
internal static class LineGraph { internal static bool Paused(ZDOID id) => false; }
internal static partial class LineDispatch
{
    internal static bool Reserved(ZDO record) => false;
    internal static IReadOnlyList<ZDOID> Lookup(BaseCoverage area, string name) => NamedTargets(area, name);
    internal static void ResetLookup() => ClearNames();
}
