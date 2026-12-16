using UnityEngine;

namespace HypnoCode.Sea;

internal static class IslandProtect
{
	internal static bool Editing;

	internal static bool Inside(Vector3 at)
	{
		if (Editing)
		{
			return false;
		}
		foreach (SeaIsland item in SeaIsland.All)
		{
			if (item == null)
			{
				continue;
			}
			IslandPlan plan = item.Plan;
			if (plan != null && !(plan.Protect <= 0f))
			{
				Vector3 vector = at - item.transform.position;
				vector.y = 0f;
				if (vector.sqrMagnitude < plan.Protect * plan.Protect)
				{
					return true;
				}
			}
		}
		return false;
	}
}
