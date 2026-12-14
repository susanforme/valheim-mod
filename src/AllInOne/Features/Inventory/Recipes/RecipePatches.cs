using AdventureBackpacks.Extensions;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.InventoryFeatures.Recipes;

public static class RecipePatches
{
	[HarmonyPatch(typeof(Recipe), "GetAmount")]
	private static class RecipeGetAmountPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		[HarmonyPrefix]
		private static bool Prefix(Recipe __instance, int quality, out int need, out ItemDrop.ItemData singleReqItem, int craftMultiplier, ref int __result)
		{
			need = 0;
			singleReqItem = null;
			if (__instance == null)
			{
				__result = 0;
				return false;
			}
			int num = __instance.m_amount;
			if (__instance.m_requireOnlyOneIngredient)
			{
				Player localPlayer = Player.m_localPlayer;
				if (localPlayer != null)
				{
					singleReqItem = localPlayer.GetFirstRequiredItem(localPlayer.GetInventory(), __instance, quality, out need, out var extraAmount, craftMultiplier);
					if (singleReqItem != null)
					{
						num += (int)Mathf.Ceil((float)((singleReqItem.m_quality - 1) * __instance.m_amount) * __instance.m_qualityResultAmountMultiplier) + extraAmount;
					}
				}
			}
			__result = num * craftMultiplier;
			return false;
		}
	}
}
