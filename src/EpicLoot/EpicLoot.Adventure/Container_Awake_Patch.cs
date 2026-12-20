using EpicLoot.Biomes;
using HarmonyLib;

namespace EpicLoot.Adventure;

[HarmonyPatch(typeof(Container), "Awake")]
public static class Container_Awake_Patch
{
	public static void Postfix(Container __instance)
	{
		ZDO zDO = ((__instance.m_nview == null) ? null : __instance.m_nview.GetZDO());
		if (zDO == null)
		{
			return;
		}
		string text = zDO.GetString("TreasureMapChest.Biome");
		if (!string.IsNullOrEmpty(text))
		{
			if (BiomeDataManager.TryResolve(text, out var biome))
			{
				int treasureMapInterval = zDO.GetInt("TreasureMapChest.Interval");
				bool hasBeenFound = zDO.GetBool("TreasureMapChest.HasBeenFound");
				long ownerPlayerId = zDO.GetLong("creator", 0L);
				__instance.gameObject.AddComponent<TreasureMapChest>().Reinitialize(biome, treasureMapInterval, hasBeenFound, ownerPlayerId);
			}
			else
			{
				EpicLoot.LogError("[EpicLoot.Adventure.Container_Awake] Unknown biome: " + text);
			}
		}
	}
}
