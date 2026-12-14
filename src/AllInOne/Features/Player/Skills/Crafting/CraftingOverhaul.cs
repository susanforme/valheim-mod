using UnityEngine;

namespace AllInOne.SkillFeatures;

// Both material perks settle at the game's actual resource debit. They use
// the same per-item budget for backpack, bag and authorized chest ingredients.
internal static class CraftRewards
{
	internal static bool OwnsYield(InventoryGui gui)
	{
		if (!Settings.Ready || !gui || !gui.m_craftRecipe || !gui.m_craftRecipe.m_craftingStation) return false;
		return gui.m_craftRecipe.m_craftingStation.m_craftingSkill switch
		{
			Skills.SkillType.Cooking => PerkConfig.EnableCooking.Value,
			Skills.SkillType.Crafting => PerkConfig.EnableCrafting.Value,
			_ => false
		};
	}

	internal static void ResetSession()
	{
		Cooking.ResetSession();
		KitchenMastery.ResetSession();
		BlacksmithingCrafting.ResetSession();
		Crafting.ResetSession();
	}

	internal static Piece.Requirement Mastery(Recipe recipe, CraftingStation station, int quality, bool discounted)
	{
		var settings = SkillServices.Settings;
		if (discounted || settings == null || !settings.MaterialMasteryEnabled.Value) return null;
		Piece.Requirement best = null;
		int highest = 0, largestStack = 0;
		bool tied = false;
		foreach (var req in recipe.m_resources)
		{
			if (!IngredientQuality.IsSpentAt(req, station)) continue;
			int count = req.GetAmount(quality);
			int stack = req.m_resItem.m_itemData.m_shared.m_maxStackSize;
			if (count < settings.MaterialMasteryMinimumRequirement.Value || stack < 2) continue;
			if (count > highest || count == highest && stack > largestStack)
			{
				best = req;
				highest = count;
				largestStack = stack;
				tied = false;
			}
			else if (count == highest && stack == largestStack) tied = true;
		}
		return tied ? null : best;
	}

	internal static int MasteryRoll(int count, float level)
	{
		var settings = SkillServices.Settings;
		float chance = settings.MaterialMasteryMaxChanceAt100.Value * level * Mathf.Clamp01(count / 100f);
		return Random.value < chance ? Mathf.Min(settings.MaterialMasteryMaxSaved.Value, count / 10) : 0;
	}
}
