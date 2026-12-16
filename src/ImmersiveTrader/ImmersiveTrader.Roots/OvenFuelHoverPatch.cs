using HarmonyLib;

namespace ImmersiveTrader.Roots;

[HarmonyPatch(typeof(Smelter), "OnHoverAddFuel")]
internal static class OvenFuelHoverPatch
{
	private static bool Prefix(Smelter __instance, ref string __result)
	{
		RnrFoodMachine rnrFoodMachine = OvenMachine.Of(__instance);
		if (!rnrFoodMachine)
		{
			return true;
		}
		__result = rnrFoodMachine.FuelHover();
		return false;
	}
}
