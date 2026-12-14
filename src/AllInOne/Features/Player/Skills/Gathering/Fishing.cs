using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

public static class Fishing
{
	[HarmonyPatch(typeof(Recipe), "GetAmount")]
	internal static class RecipeQualityIngredientAmountPatch
	{
		[HarmonyPostfix]
		private static void Postfix(Recipe __instance, int quality, int craftMultiplier, ref int __result)
		{
			if (PerkConfig.EnableQualityIngredientScaling.Value && quality <= 1 && !(Player.m_localPlayer == null))
			{
				int num = QualityBonus(__instance, craftMultiplier, craftMultiplier);
				if (num > 0)
				{
					Logger.LogDebug($"Quality ingredient bonus for {__instance.name}: {__result} + {num}");
					__result += num;
				}
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui))]
	public static class CraftingPanelQualityAmountPatch
	{
		[HarmonyTranspiler]
		[HarmonyPatch("UpdateRecipe")]
		private static IEnumerable<CodeInstruction> UpdateRecipeTranspiler(IEnumerable<CodeInstruction> instructions)
		{
			return RedirectRecipeAmount(instructions, DisplayAmountMethod, "UpdateRecipe");
		}

		[HarmonyTranspiler]
		[HarmonyPatch("AddRecipeToList")]
		private static IEnumerable<CodeInstruction> AddRecipeToListTranspiler(IEnumerable<CodeInstruction> instructions)
		{
			return RedirectRecipeAmount(instructions, ListAmountMethod, "AddRecipeToList");
		}
	}

	private static readonly FieldInfo RecipeAmountField = AccessTools.Field(typeof(Recipe), "m_amount");

	private static readonly MethodInfo DisplayAmountMethod = AccessTools.Method(typeof(Fishing), "DisplayAmount");

	private static readonly MethodInfo ListAmountMethod = AccessTools.Method(typeof(Fishing), "ListAmount");

	internal static int QualityBonus(Recipe recipe, int craftMultiplier, int tierMultiplier)
	{
		if (!Settings.Ready || Player.m_localPlayer == null)
		{
			return 0;
		}
		if (IngredientQuality.Classify(recipe, Player.m_localPlayer.GetCurrentCraftingStation(), out var amountIndex) != IngredientQuality.CraftMode.Amount)
		{
			return 0;
		}
		Piece.Requirement requirement = recipe.m_resources[amountIndex];
		int num = requirement.GetAmount(1) * tierMultiplier;
		if (num <= 0)
		{
			return 0;
		}
		int num2 = IngredientQuality.SelectTier(Player.m_localPlayer.GetInventory(), requirement.m_resItem.m_itemData, num);
		if (num2 <= 1)
		{
			return 0;
		}
		return (int)Mathf.Ceil((float)((num2 - 1) * recipe.m_amount) * recipe.m_qualityResultAmountMultiplier * PerkConfig.QualityIngredientOutputMultiplier.Value) * craftMultiplier;
	}

	public static int DisplayAmount(Recipe recipe)
	{
		if (recipe == null)
		{
			return 0;
		}
		if (!PerkConfig.EnableQualityIngredientScaling.Value)
		{
			return recipe.m_amount;
		}
		return recipe.m_amount + QualityBonus(recipe, 1, IngredientQuality.PanelCraftMultiplier());
	}

	public static int ListAmount(Recipe recipe)
	{
		if (recipe == null)
		{
			return 0;
		}
		if (!PerkConfig.EnableQualityIngredientScaling.Value)
		{
			return recipe.m_amount;
		}
		return recipe.m_amount + QualityBonus(recipe, 1, 1);
	}

	private static IEnumerable<CodeInstruction> RedirectRecipeAmount(IEnumerable<CodeInstruction> instructions, MethodInfo replacement, string target)
	{
		List<CodeInstruction> list = new List<CodeInstruction>(instructions);
		int num = 0;
		foreach (CodeInstruction item in list)
		{
			if (item.LoadsField(RecipeAmountField))
			{
				num++;
			}
		}
		if (num != 2)
		{
			Logger.LogWarning($"Unable to patch the crafting panel amount for quality ingredients. Expected 2 loads of Recipe.m_amount in {target}, found {num}. Skipping this patch, crafted amounts will still scale but the panel will show the unscaled number.");
			return instructions;
		}
		foreach (CodeInstruction item2 in list)
		{
			if (item2.LoadsField(RecipeAmountField))
			{
				item2.opcode = OpCodes.Call;
				item2.operand = replacement;
			}
		}
		return list;
	}
}
