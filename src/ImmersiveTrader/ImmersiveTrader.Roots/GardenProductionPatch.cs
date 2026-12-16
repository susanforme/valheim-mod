using System;
using HarmonyLib;

namespace ImmersiveTrader.Roots;

[HarmonyPatch(typeof(Beehive), "UpdateBees")]
internal static class GardenProductionPatch
{
	private static bool Prefix(Beehive __instance)
	{
		RnrInsectProducer component = __instance.GetComponent<RnrInsectProducer>();
		if (!component)
		{
			return true;
		}
		ZNetView component2 = __instance.GetComponent<ZNetView>();
		if (!component2 || !component2.IsValid())
		{
			return false;
		}
		if ((bool)__instance.m_beeEffect)
		{
			__instance.m_beeEffect.SetActive(value: false);
		}
		if (!component2.IsOwner())
		{
			component.ClockReady = false;
			return false;
		}
		ZDO zDO = component2.GetZDO();
		long ticks = ZNet.instance.GetTime().Ticks;
		long num = zDO.GetLong(ZDOVars.s_lastTime, ticks);
		zDO.Set(ZDOVars.s_lastTime, ticks);
		int num2 = zDO.GetInt(ZDOVars.s_level);
		bool flag = component.Blocked() == null;
		double totalSeconds = TimeSpan.FromTicks(ticks - num).TotalSeconds;
		float value = GardenRules.Tick(zDO.GetFloat(ZDOVars.s_product), totalSeconds, component.ClockReady, component.WasAllowed, flag, num2, __instance.m_maxHoney, out var result);
		component.ClockReady = true;
		component.WasAllowed = flag;
		if (result != num2)
		{
			zDO.Set(ZDOVars.s_level, result);
		}
		zDO.Set(ZDOVars.s_product, value);
		return false;
	}
}
