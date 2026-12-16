using System;
using System.Reflection;
using HarmonyLib;

namespace ImmersiveTrader.Roots;

[HarmonyPatch]
internal static class TooltipPatch
{
	private static MethodBase TargetMethod()
	{
		return AccessTools.Method(typeof(ItemDrop.ItemData), "GetTooltip", new Type[6]
		{
			typeof(ItemDrop.ItemData),
			typeof(int),
			typeof(bool),
			typeof(float),
			typeof(int),
			typeof(bool)
		});
	}

	private static void Postfix(ItemDrop.ItemData __0, ref string __result)
	{
		if (RootsModule.Registered.TryGetValue(__0.m_shared.m_name, out var value))
		{
			string durationString = ItemDrop.ItemData.GetDurationString(value.BaseDuration);
			__result = FoodRules.Tooltip(__result, durationString, value.Attribute, value.Tier);
		}
	}
}
