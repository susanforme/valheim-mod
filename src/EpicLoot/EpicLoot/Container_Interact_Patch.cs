using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(Container), "Interact")]
public static class Container_Interact_Patch
{
	public static void Prefix(Container __instance, bool hold)
	{
		if (!hold && PendingChestLoot.AnyPending)
		{
			PendingChestLoot.TryRoll(__instance);
		}
	}
}
