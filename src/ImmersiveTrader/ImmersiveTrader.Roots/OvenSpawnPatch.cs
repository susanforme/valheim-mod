using HarmonyLib;

namespace ImmersiveTrader.Roots;

[HarmonyPatch(typeof(Smelter), "Spawn")]
internal static class OvenSpawnPatch
{
	private static bool Prefix(Smelter __instance, string __0, int __1)
	{
		RnrFoodMachine rnrFoodMachine = OvenMachine.Of(__instance);
		if (!rnrFoodMachine)
		{
			return true;
		}
		rnrFoodMachine.SpawnOutput(__0, __1);
		return false;
	}
}
