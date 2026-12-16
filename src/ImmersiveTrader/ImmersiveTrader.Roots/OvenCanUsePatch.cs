using HarmonyLib;

namespace ImmersiveTrader.Roots;

[HarmonyPatch(typeof(Smelter), "CanUseItems")]
internal static class OvenCanUsePatch
{
	private static bool Prefix(Smelter __instance, Player __0, Switch __1, ref bool __result)
	{
		RnrFoodMachine rnrFoodMachine = OvenMachine.Of(__instance);
		if (!rnrFoodMachine || __1 != __instance.m_addWoodSwitch)
		{
			return true;
		}
		Inventory inventory = __0.GetInventory();
		__result = rnrFoodMachine.Fuel <= (float)(__instance.m_maxFuel - 1) && Processing.CountFuel(inventory, 1) + Processing.CountFuel(inventory, 2) + Processing.CountFuel(inventory, 3) > 0;
		return false;
	}
}
