using BepInEx.Configuration;
using HarmonyLib;

namespace ImmersiveTrader.Roots;

[HarmonyPatch(typeof(Smelter), "UpdateSmelter")]
internal static class OvenTierResetPatch
{
	private static void Prefix(Smelter __instance)
	{
		RnrFoodMachine rnrFoodMachine = OvenMachine.Of(__instance);
		if ((bool)rnrFoodMachine)
		{
			ConfigEntry<float> configEntry = (rnrFoodMachine.Smoke ? RootsModule.SmokehouseMinutes : RootsModule.DryingRackMinutes);
			if (configEntry != null)
			{
				__instance.m_secPerProduct = configEntry.Value * 60f;
			}
		}
	}

	private static void Postfix(Smelter __instance)
	{
		if (!OvenMachine.Of(__instance))
		{
			return;
		}
		ZNetView component = __instance.GetComponent<ZNetView>();
		if ((bool)component && component.IsValid() && component.IsOwner())
		{
			ZDO zDO = component.GetZDO();
			if (zDO.GetFloat(ZDOVars.s_fuel) <= 0f && zDO.GetInt("rnr_tier") != 0)
			{
				zDO.Set("rnr_tier", 0);
			}
		}
	}
}
