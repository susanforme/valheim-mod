using HarmonyLib;

namespace EpicLoot.Adventure;

[HarmonyPatch(typeof(Container), "CheckAccess")]
public static class Container_CheckAccess_TreasureMapChest_Patch
{
	[HarmonyPriority(0)]
	public static void Postfix(Container __instance, long playerID, ref bool __result)
	{
		if (__result && TreasureMapChest.IsLockedFor(__instance, playerID))
		{
			__result = false;
		}
	}
}
