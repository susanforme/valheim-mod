// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[HarmonyPatch(typeof(Minimap), "Explore", new Type[]
{
	typeof(Vector3),
	typeof(float)
})]
internal static class Patch_Minimap_Explore_Radius
{
	private static void Prefix(ref float radius)
	{
		if (AllInOnePlugin.ExploreRadius != null)
		{
			float num = Mathf.Clamp(AllInOnePlugin.ExploreRadius.Value, 100f, 1000f);
			if (num > 100.01f)
			{
				radius *= num / 100f;
			}
		}
	}
}
