using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(Container), "GetInventory")]
public static class Container_GetInventory_Patch
{
	public static void Prefix(Container __instance)
	{
		if (PendingChestLoot.AnyPending)
		{
			PendingChestLoot.RequestRoll(__instance);
		}
	}
}
