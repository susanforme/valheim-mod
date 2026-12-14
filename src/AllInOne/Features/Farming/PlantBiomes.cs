// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[HarmonyPatch(typeof(Plant), "UpdateHealth")]
internal static class Patch_Plant_UpdateHealth_AnyBiome
{
	private const Heightmap.Biome AllBiomes = Heightmap.Biome.All;

	private static void Prefix(Plant __instance, ref Heightmap.Biome __state)
	{
		__state = __instance.m_biome;
		if (Settings.Ready && AllInOnePlugin.CropsAnyBiome != null && AllInOnePlugin.CropsAnyBiome.Value)
		{
			__instance.m_biome = Heightmap.Biome.All;
		}
	}

	private static void Postfix(Plant __instance, Heightmap.Biome __state)
	{
		__instance.m_biome = __state;
	}
}

[HarmonyPatch(typeof(Player), "SetupPlacementGhost")]
internal static class Patch_Player_SetupPlacementGhost_AnyBiome
{
	private static readonly AccessTools.FieldRef<Player, GameObject> _ghost = AccessTools.FieldRefAccess<Player, GameObject>("m_placementGhost");

	[HarmonyPriority(800)]
	private static void Postfix(Player __instance)
	{
		if (!Settings.Ready || AllInOnePlugin.CropsAnyBiome == null || !AllInOnePlugin.CropsAnyBiome.Value)
		{
			return;
		}
		GameObject gameObject = _ghost(__instance);
		if (!(gameObject == null))
		{
			Plant component = gameObject.GetComponent<Plant>();
			if (component != null)
			{
				component.m_biome = Heightmap.Biome.All;
			}
		}
	}
}
