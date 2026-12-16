using System;
using System.Reflection;
using HarmonyLib;

namespace ImmersiveTrader.Roots;

[HarmonyPatch]
internal static class EitrPatch
{
	private static MethodBase TargetMethod()
	{
		return AccessTools.Method(typeof(Attack), "GetAttackEitr", new Type[2]
		{
			typeof(Character),
			typeof(ItemDrop.ItemData)
		});
	}

	private static void Postfix(Character __0, ref float __result)
	{
		__result *= FoodRules.Multiplier(RootsModule.Percent(__0, "eitr cost"));
	}
}
