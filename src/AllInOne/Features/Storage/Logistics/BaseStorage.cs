using System.Collections.Generic;

namespace AllInOne.Logistics;

internal static partial class LogisticsModule
{
	// Read the same loaded inventories for the panel, shortcuts and recipes.
	// This never claims a chest. Each operation still checks its own rules.
	internal static IEnumerable<Container> BaseBoxes(BaseCoverage area, Player player)
	{
		if (!area.Inside) yield break;
		// The stationary bucket index can still hold a pre-sync pose. A base
		// query must use the live position even before that bucket is audited.
		foreach (var box in ContainerScanner.All)
		{
			if (!Access(box, player, area)) continue;
			if (!box.m_inUse && box.m_lastRevision != box.m_nview.GetZDO().DataRevision)
			{
				ContainerScanner.Refresh(box);
				if (!Access(box, player, area)) continue;
			}
			yield return box;
		}
	}

	internal static bool Access(Container box, Player player, BaseCoverage area) =>
		box && area.Contains(box.transform.position) && Accessible(box, player);
}
