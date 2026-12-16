using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(ZNetScene), "Awake")]
internal static class WaterSpotsStart
{
	private static void Postfix(ZNetScene __instance)
	{
		__instance.gameObject.AddComponent<WaterSpots>();
	}
}
