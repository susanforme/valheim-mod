using System;
using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(StoreGui), "SelectItem")]
public static class StoreGui_SelectItem_ClampIndex
{
	public static bool Prepare()
	{
		return AccessTools.Method(typeof(StoreGui), "SelectItem") != null;
	}

	[HarmonyPrefix]
	[HarmonyPriority(800)]
	public static void Prefix(StoreGui __instance, ref int __0)
	{
		if (!(__instance == null) && !(__instance.m_trader == null) && __0 >= 0)
		{
			int num = Math.Min((__instance.m_itemList != null) ? __instance.m_itemList.Count : 0, __instance.m_trader.GetAvailableItems()?.Count ?? 0);
			if (__0 >= num)
			{
				__0 = num - 1;
			}
		}
	}
}
