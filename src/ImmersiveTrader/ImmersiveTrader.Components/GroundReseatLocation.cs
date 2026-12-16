using HarmonyLib;

namespace ImmersiveTrader.Components;

[HarmonyPatch(typeof(LocationProxy), "SpawnLocation")]
internal static class GroundReseatLocation
{
	private static void Postfix(LocationProxy __instance, bool __result)
	{
		if (__result)
		{
			GroundReseat.Appeared(__instance.transform.position);
		}
	}
}
