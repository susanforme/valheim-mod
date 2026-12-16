// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;

namespace AllInOne;

[HarmonyPatch(typeof(Fireplace), "UpdateFireplace")]
internal static class Patch_Fireplace_UpdateFireplace_AutoFuel
{
	private static AccessTools.FieldRef<Fireplace, ZNetView> _nview;

	private static void Postfix(Fireplace __instance, bool __runOriginal)
	{
		if (!__runOriginal || __instance.m_infiniteFuel) return;
		Production.Schedule(__instance, Production.AutoFuel, Supply, Stations.FireplacePatch.Supply);
	}

	private static void Supply(Fireplace __instance)
	{
		if (!Production.AutoFuel || !AutomationRules.Allows(__instance, AutomationAction.Fuel) || __instance.m_infiniteFuel || !__instance.m_canRefill || __instance.m_fuelItem == null)
		{
			return;
		}
		if (_nview == null)
		{
			_nview = AccessTools.FieldRefAccess<Fireplace, ZNetView>("m_nview");
		}
		ZNetView zNetView = _nview(__instance);
		if (zNetView == null || !zNetView.IsValid() || !zNetView.IsOwner())
		{
			return;
		}
		ZDO zDO = zNetView.GetZDO();
		if (zDO.GetInt(ZDOVars.s_state, 1) == 1)
		{
			float num = zDO.GetFloat(ZDOVars.s_fuel);
			string name = __instance.m_fuelItem.m_itemData.m_shared.m_name;
			if (num + 1f > __instance.m_maxFuel) return;
			var sources = Production.Inputs(__instance);
			int num2 = 0;
			while (num + 1f <= __instance.m_maxFuel && num2 < 10 && sources.TryTake(name, Production.FuelReserve, out _))
			{
				num += 1f;
				num2++;
			}
			if (num2 > 0)
			{
				zDO.Set(ZDOVars.s_fuel, num);
			}
		}
	}
}
