using System;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.ItIsle;

internal static class LevAshPatches
{
	[HarmonyPatch(typeof(StaticPhysics), "SUpdate")]
	internal static class Still
	{
		private static bool Prefix(StaticPhysics __instance)
		{
			ZNetView component = __instance.GetComponent<ZNetView>();
			if (!(component == null) && component.IsValid())
			{
				return !component.GetZDO().GetBool(LevCastle.K("still"));
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(WearNTear), "UpdateBiome")]
	internal static class NoAsh
	{
		private static void Postfix(WearNTear __instance, ref Heightmap.Biome ___m_biome)
		{
			if (___m_biome == Heightmap.Biome.AshLands && LevCastle.OnAshIsland(__instance.transform.position))
			{
				___m_biome = Heightmap.Biome.Ocean;
			}
		}
	}

	[HarmonyPatch(typeof(CinderSpawner), "CanSpawnCinder", new Type[]
	{
		typeof(Transform),
		typeof(Heightmap.Biome)
	}, new ArgumentType[]
	{
		ArgumentType.Normal,
		ArgumentType.Ref
	})]
	internal static class NoCinders
	{
		private static void Postfix(Transform transform, ref bool __result)
		{
			if (__result && LevCastle.OnAshIsland(transform.position))
			{
				__result = ZoneSystem.instance.GetGlobalKey(GlobalKeys.Fire);
			}
		}
	}
}
