using HarmonyLib;

namespace ImmersiveTrader.Roots;

[HarmonyPatch(typeof(Smelter), "OnAddFuel")]
internal static class OvenAddFuelPatch
{
	private static bool Prefix(Smelter __instance, Humanoid __1, ItemDrop.ItemData __2, ref bool __result)
	{
		RnrFoodMachine rnrFoodMachine = OvenMachine.Of(__instance);
		if (!rnrFoodMachine)
		{
			return true;
		}
		__result = rnrFoodMachine.AddFuel(__1, __2);
		return false;
	}
}
