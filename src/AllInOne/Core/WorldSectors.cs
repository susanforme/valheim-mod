using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

// Sector queries include unloaded ZDOs and return candidates, not an exact radius check.
internal static class WorldSectors
{
	private static readonly Action<ZDOMan, Vector2s, List<ZDO>, HashSet<ZoneSystem.SectorIndex>> Find =
		AccessTools.MethodDelegate<Action<ZDOMan, Vector2s, List<ZDO>, HashSet<ZoneSystem.SectorIndex>>>(
			AccessTools.Method(typeof(ZDOMan), "FindObjects",
				new[] { typeof(Vector2s), typeof(List<ZDO>), typeof(HashSet<ZoneSystem.SectorIndex>) }));

	internal static int Extent(float radius) => Math.Max(1, Mathf.CeilToInt(radius / 64f));

	internal static List<ZDO> Nearby(Vector3 center, float radius)
	{
		var objects = new List<ZDO>();
		Fill(ZoneSystem.GetZone(center), Extent(radius), objects, new HashSet<ZoneSystem.SectorIndex>());
		return objects;
	}

	internal static void Fill(Vector2s sector, int extent, List<ZDO> objects, HashSet<ZoneSystem.SectorIndex> seen)
	{
		for (int x = -extent; x <= extent; ++x)
		for (int y = -extent; y <= extent; ++y)
			Find(ZDOMan.instance, new Vector2s(sector.x + x, sector.y + y), objects, seen);
	}
}
