using UnityEngine;

namespace AllInOne;

// Only manual device feeding uses the legacy distance setting.
internal enum MaterialUse { Craft, Build, Plant, Feed }

internal readonly struct MaterialSearch
{
    internal readonly BaseCoverage Area;
    private readonly Vector3 origin;
    internal readonly float Reach;

    internal MaterialSearch(Vector3 center, MaterialUse use)
    {
        origin = center;
        Area = use == MaterialUse.Feed ? null : BaseDetection.At(center);
        Reach = Area?.Reach ?? ResourceRules.CraftRange;
    }

    internal bool Contains(Vector3 point) => Area != null ? Area.Contains(point) :
        Reach > 0 && WorldAccess.Within(origin, point, Reach);
}
