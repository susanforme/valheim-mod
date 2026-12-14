using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace AllInOne.CommunityPatch;

// Only zero-radius groups from added content overlap by construction. Never touch
// existing ZDOs or change the assets themselves across sessions.
[HarmonyPatch(typeof(ZoneSystem), "PlaceVegetation")]
internal static class Vegetation
{
	private sealed class Sources
	{
		internal readonly HashSet<ZoneSystem.ZoneVegetation> Vanilla = new();
		internal Sources()
		{
			foreach (var list in LocationList.GetAllLocationLists())
				if (list && list.m_vegetation != null) Vanilla.UnionWith(list.m_vegetation);
			foreach (var biome in AltBiomeList.m_altBiomes)
				if (biome != null && biome.m_addVegetation != null) Vanilla.UnionWith(biome.m_addVegetation);
		}
	}

	private static readonly ConditionalWeakTable<ZoneSystem, Sources> Worlds = new();
	private readonly struct Group(ZoneSystem.ZoneVegetation entry, int min, int max)
	{
		internal readonly ZoneSystem.ZoneVegetation Entry = entry;
		internal readonly int Min = min, Max = max;
	}

	private static void Prefix(ZoneSystem __instance, out List<Group> __state)
	{
		__state = null;
		if (!Performance.Vegetation.Active() || __instance.m_vegetation == null) return;
		var original = Worlds.GetValue(__instance, static _ => new Sources()).Vanilla;
		foreach (var row in __instance.m_vegetation)
		{
			if (row == null || row.m_groupRadius > 0 || row.m_groupSizeMax <= 1 || original.Contains(row)) continue;
			(__state ??= new()).Add(new Group(row, row.m_groupSizeMin, row.m_groupSizeMax));
			row.m_groupSizeMax = 1;
			if (row.m_groupSizeMin > 1) row.m_groupSizeMin = 1;
		}
	}

	private static void Finalizer(List<Group> __state)
	{
		if (__state == null) return;
		foreach (var item in __state)
		{
			item.Entry.m_groupSizeMin = item.Min;
			item.Entry.m_groupSizeMax = item.Max;
		}
	}
}
