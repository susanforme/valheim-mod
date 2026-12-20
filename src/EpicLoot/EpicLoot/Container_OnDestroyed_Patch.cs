using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(Container), "OnDestroyed")]
public static class Container_OnDestroyed_Patch
{
	public static void Prefix(Container __instance)
	{
		if (PendingChestLoot.AnyPending)
		{
			PendingChestLoot.TryRoll(__instance);
		}
	}
}
