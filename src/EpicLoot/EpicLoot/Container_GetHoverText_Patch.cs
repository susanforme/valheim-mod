using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(Container), "GetHoverText")]
public static class Container_GetHoverText_Patch
{
	public static void Prefix(Container __instance)
	{
		if (PendingChestLoot.AnyPending)
		{
			PendingChestLoot.RequestRoll(__instance);
		}
	}
}
