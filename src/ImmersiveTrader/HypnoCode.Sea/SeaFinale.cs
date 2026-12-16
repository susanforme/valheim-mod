using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaFinale
{
	internal static SeaIsland IslandAt(Vector3 point)
	{
		SeaIsland result = null;
		float num = 25600f;
		foreach (SeaIsland item in SeaIsland.All)
		{
			if (!(item == null))
			{
				Vector3 vector = item.transform.position - point;
				vector.y = 0f;
				float sqrMagnitude = vector.sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					result = item;
				}
			}
		}
		return result;
	}

	internal static bool IsReward(Container box)
	{
		if (box != null)
		{
			return Utils.GetPrefabName(box.gameObject) == SeaNames.Reward;
		}
		return false;
	}

	internal static int Guards(Vector3 point)
	{
		SeaIsland seaIsland = IslandAt(point);
		if (!(seaIsland == null))
		{
			return seaIsland.Guards();
		}
		return 1;
	}
}
