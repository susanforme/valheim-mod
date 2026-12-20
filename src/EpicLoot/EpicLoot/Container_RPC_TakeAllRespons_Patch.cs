using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(Container), "RPC_TakeAllResponse")]
public static class Container_RPC_TakeAllRespons_Patch
{
	public static void Prefix(Container __instance, bool granted)
	{
		if (granted && PendingChestLoot.AnyPending)
		{
			PendingChestLoot.TryRoll(__instance);
		}
	}
}
