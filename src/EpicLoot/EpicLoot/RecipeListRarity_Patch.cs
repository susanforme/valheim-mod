using EpicLoot.Config;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot;

public static class RecipeListRarity_Patch
{
	[HarmonyPatch(typeof(InventoryGui), "AddRecipeToList")]
	public static class InventoryGui_AddRecipeToList_Patch
	{
		[UsedImplicitly]
		private static void Postfix(InventoryGui __instance, ItemDrop.ItemData item)
		{
			if (!Enabled || __instance.m_availableRecipes.Count == 0)
			{
				return;
			}
			GameObject interfaceElement = __instance.m_availableRecipes[__instance.m_availableRecipes.Count - 1].InterfaceElement;
			if (!(interfaceElement == null))
			{
				Transform transform = interfaceElement.transform.Find("icon");
				if (transform != null)
				{
					API.ApplyMagicItemBackgroundToIcon(transform.gameObject, item);
				}
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "UpdateRecipe")]
	public static class InventoryGui_UpdateRecipe_Patch
	{
		[UsedImplicitly]
		private static void Postfix(InventoryGui __instance)
		{
			if (Enabled && !(__instance.m_recipeIcon == null))
			{
				API.ApplyMagicItemBackgroundToIcon(__instance.m_recipeIcon.gameObject, __instance.m_selectedRecipe.ItemData);
			}
		}
	}

	private static bool Enabled => ELConfig.ShowRarityInRecipeList.Value;
}
