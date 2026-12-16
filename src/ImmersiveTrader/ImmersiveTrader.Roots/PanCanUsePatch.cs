using HarmonyLib;

namespace ImmersiveTrader.Roots;

[HarmonyPatch(typeof(Smelter), "CanUseItems")]
internal static class PanCanUsePatch
{
	private static bool Prefix(Smelter __instance, Player __0, Switch __1, ref bool __result)
	{
		if (!PanMachine.Is(__instance) || __1 != __instance.m_addWoodSwitch)
		{
			return true;
		}
		float num = __instance.GetComponent<ZNetView>().GetZDO().GetFloat(ZDOVars.s_fuel);
		bool flag = false;
		foreach (ItemDrop.ItemData allItem in __0.GetInventory().GetAllItems())
		{
			if (PanMachine.IsFuel(Processing.PrefabName(allItem)))
			{
				flag = true;
				break;
			}
		}
		__result = (num <= (float)(__instance.m_maxFuel - 1)) & flag;
		return false;
	}
}
