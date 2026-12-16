// Device-specific processing adapted from LazyVikings. See Modules.md.
using System;
using UnityEngine;

namespace AllInOne.Stations;

internal static class FireplacePatch
{
	internal static void Supply(Fireplace __instance)
	{
		if (!__instance || !DeviceSupply.CanRun(__instance.m_nview) || DeviceRules._enableFireplace.Value == Toggle.Off) return;
		DeviceSupply.SupplyWhenDue(__instance, Scan);
	}

	private static void Scan(Fireplace __instance)
	{
		float value = DeviceRules._fireplaceRadius.Value;
		bool flag = DeviceRules._fireplaceIgnorePrivateCheck.Value == Toggle.On;
		float num = __instance.m_nview.GetZDO().GetFloat(ZDOVars.s_fuel);
		float num2 = __instance.m_maxFuel - (float)(int)Math.Ceiling(num);
		if ((bool)__instance.m_fuelItem && num2 > 0f && __instance.m_canRefill && !__instance.m_infiniteFuel)
		{
			var sources = DeviceSupply.GetNearbyContainers(__instance.gameObject, value, !flag);
			if (DeviceSupply.TakeFuel(sources, __instance.m_fuelItem)) __instance.m_nview.InvokeRPC("RPC_AddFuel");
		}
	}
}
