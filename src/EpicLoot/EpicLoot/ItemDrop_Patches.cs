using System;
using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(ItemDrop))]
public static class ItemDrop_Patches
{
	[HarmonyPatch(typeof(ItemDrop), "GetHoverText")]
	[HarmonyPostfix]
	public static void GetHoverText_Postfix(ItemDrop __instance, ref string __result)
	{
		if (__result != null && __instance.m_itemData != null)
		{
			string text = Localization.instance.Localize(__instance.m_itemData.m_shared.m_name);
			string text2 = Localization.instance.Localize(__instance.m_itemData.GetDecoratedName());
			if (text2 != text && __result.StartsWith(text, StringComparison.Ordinal))
			{
				__result = text2 + __result.Substring(text.Length);
			}
		}
	}

	[HarmonyPatch(typeof(ItemDrop), "GetHoverName")]
	[HarmonyPostfix]
	public static void GetHoverName_Postfix(ItemDrop __instance, ref string __result)
	{
		if (__instance.m_itemData != null)
		{
			__result = __instance.m_itemData.GetDecoratedName();
		}
	}
}
