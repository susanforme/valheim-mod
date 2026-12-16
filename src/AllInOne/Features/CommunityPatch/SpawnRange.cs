using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

internal static partial class SpawnQueries
{
	private static readonly List<GameObject> Tagged = new();
	private static bool rangeCompatible, scanning;

	static partial void CheckRange()
	{
		var range = QueryHooks.Unique(typeof(SpawnSystem), "HaveInstanceInRange");
		// Reordering the two tests must not change calls to third-party hooks.
		rangeCompatible = range?.GetMethodBody()?.GetILAsByteArray().Length == 197 &&
			QueryHooks.Exclusive(range) && QueryHooks.Exclusive(QueryHooks.Unique(typeof(Utils), "DistanceXZ")) &&
			QueryHooks.Exclusive(QueryHooks.Unique(typeof(Utils), "CustomStartsWith"));
	}

	// Never carry candidates over to another range test. An earlier spawn or
	// CLLC's postfix can have moved, added or removed a creature synchronously.
	[HarmonyPrefix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(SpawnSystem), "HaveInstanceInRange")]
	private static bool FilterRange(GameObject __0, Vector3 __1, float __2, ref bool __result)
	{
		if (!rangeCompatible || scanning || !Active) return true;
		scanning = true;
		try
		{
			__result = InRange(__0, __1, __2);
			return false;
		}
		finally
		{
			Tagged.Clear();
			scanning = false;
		}
	}

	private static bool InRange(GameObject prefab, Vector3 center, float radius)
	{
		string name = prefab.name;
		// Reading Unity Object.name creates a managed string. Keep the original
		// strict XZ distance test and prefix match, only read names inside it.
		if (prefab.GetComponent<BaseAI>() != null)
		{
			foreach (var ai in BaseAI.BaseAIInstances)
				if (Utils.DistanceXZ(ai.transform.position, center) < radius &&
					ai.gameObject.name.CustomStartsWith(name)) return true;
			return false;
		}

		GameObject.FindGameObjectsWithTag("spawned", Tagged);
		foreach (var item in Tagged)
			if (Utils.DistanceXZ(item.transform.position, center) < radius &&
				item.name.CustomStartsWith(name)) return true;
		return false;
	}
}
