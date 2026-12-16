using System;
using HarmonyLib;

namespace ImmersiveTrader.Patches;

[HarmonyPatch(typeof(ItemDrop.ItemData), "GetTooltip", new Type[]
{
	typeof(ItemDrop.ItemData),
	typeof(int),
	typeof(bool),
	typeof(float),
	typeof(int),
	typeof(bool)
})]
internal static class EnhancementScrollTooltipPatch
{
	private static void Postfix(ItemDrop.ItemData item, bool crafting, bool appending, ref string __result)
	{
		if ((item == null) | crafting | appending)
		{
			return;
		}
		try
		{
			string text = EnhancementScrollItems.IdFor(item);
			if (text != null)
			{
				__result = __result + "\n\n" + EnhancementScrollItems.TooltipLines(text);
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Enhancement scroll tooltip failed: " + ex.Message);
		}
	}
}
