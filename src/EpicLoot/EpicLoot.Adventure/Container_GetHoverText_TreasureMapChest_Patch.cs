using System;
using HarmonyLib;

namespace EpicLoot.Adventure;

[HarmonyPatch(typeof(Container), "GetHoverText")]
public static class Container_GetHoverText_TreasureMapChest_Patch
{
	[HarmonyPriority(0)]
	public static void Postfix(Container __instance, ref string __result)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null && TreasureMapChest.IsBuyer(__instance, localPlayer.GetPlayerID()))
		{
			__result = VanillaGetHoverText(__instance);
		}
	}

	[HarmonyReversePatch(HarmonyReversePatchType.Original)]
	[HarmonyPatch(typeof(Container), "GetHoverText")]
	public static string VanillaGetHoverText(Container instance)
	{
		throw new NotImplementedException("Harmony reverse patch stub");
	}
}
