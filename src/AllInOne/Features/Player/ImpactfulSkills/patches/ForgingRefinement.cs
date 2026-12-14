using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using ImpactfulSkills.common;
using ImpactfulSkills.compatibility;
using Jotunn.Managers;
using UnityEngine;

namespace ImpactfulSkills.patches;

internal static class ForgingRefinement
{
	internal struct RefineChances
	{
		public float Success;

		public float Break;

		public float Refund;

		public float Downgrade => Mathf.Max(0f, 1f - Success - Break);
	}

	[HarmonyPatch(typeof(InventoryGui), "DoCrafting")]
	private static class BreakRefundCapPatch
	{
		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			return CapBreakRefund(instructions, "DoCrafting", BreakRefundLevelAmountMethod, 1);
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "DoCrafting")]
	private static class RefinementChancePatch
	{
		private static ItemDrop.ItemData.SharedData OverriddenIdol;

		private static float SavedUpgradeChance;

		private static float SavedBreakChance;

		private static float SavedRefund;

		[HarmonyPrefix]
		[HarmonyBefore(new string[] { "akuichi.ReforgedPotential" })]
		private static void Prefix(InventoryGui __instance)
		{
			Restore();
			if (!ValConfig.EnableForging.Value || __instance.m_craftRecipe == null || __instance.m_craftUpgradeItem == null || Player.m_localPlayer == null)
			{
				return;
			}
			CraftingStation currentCraftingStation = Player.m_localPlayer.GetCurrentCraftingStation();
			if (currentCraftingStation == null || !currentCraftingStation.m_upgrader)
			{
				return;
			}
			ItemDrop.ItemData.SharedData sharedData = FindUpgraderResource(__instance.m_craftRecipe);
			if (sharedData == null)
			{
				return;
			}
			float num = RefineSkillFactor(Player.m_localPlayer);
			float num2 = DecayFactor(__instance.m_craftUpgradeItem.m_quality + 1);
			if (RefinementEnabled || (!(num2 >= 1f) && !Modcheck.IsReforgedPotentialEnabled))
			{
				RefineChances chances = EffectiveChances(sharedData, num, num2);
				if (Modcheck.IsReforgedPotentialEnabled)
				{
					ReforgedPotential.OverrideChances(chances);
				}
				if (!(num <= 0f) || !(num2 >= 1f))
				{
					OverriddenIdol = sharedData;
					SavedUpgradeChance = sharedData.m_upgradeChance;
					SavedBreakChance = sharedData.m_breakChance;
					SavedRefund = sharedData.m_breakReturnIngreientsAmount;
					sharedData.m_upgradeChance = chances.Success;
					sharedData.m_breakChance = chances.Break;
					sharedData.m_breakReturnIngreientsAmount = chances.Refund;
					Logger.LogDebug(string.Format("Refinement odds with forging: success {0}, break {1}, refund {2} (decay {3}).", new object[4] { chances.Success, chances.Break, chances.Refund, num2 }));
				}
			}
		}

		[HarmonyFinalizer]
		private static void Finalizer()
		{
			Restore();
		}

		private static void Restore()
		{
			if (Modcheck.IsReforgedPotentialEnabled)
			{
				ReforgedPotential.RestoreChances();
			}
			if (OverriddenIdol != null)
			{
				OverriddenIdol.m_upgradeChance = SavedUpgradeChance;
				OverriddenIdol.m_breakChance = SavedBreakChance;
				OverriddenIdol.m_breakReturnIngreientsAmount = SavedRefund;
				OverriddenIdol = null;
			}
		}
	}

	[HarmonyPatch(typeof(Player), "GetItemUpgradeChance")]
	private static class UnseededRollPatch
	{
		private static bool Prefix(ref float __result)
		{
			if (!ValConfig.RollRefinementsWhenAttempted.Value)
			{
				return true;
			}
			__result = UnityEngine.Random.value;
			return false;
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "UpdateRecipe")]
	private static class RefinementChanceDisplayPatch
	{
		private static void Postfix(InventoryGui __instance, Player player)
		{
			if (!ValConfig.EnableForging.Value || player == null)
			{
				return;
			}
			CraftingStation currentCraftingStation = player.GetCurrentCraftingStation();
			if (!(currentCraftingStation == null) && currentCraftingStation.m_upgrader && !(__instance.m_selectedRecipe.Recipe == null) && __instance.m_selectedRecipe.ItemData != null)
			{
				ItemDrop.ItemData.SharedData sharedData = FindUpgraderResource(__instance.m_selectedRecipe.Recipe);
				if (sharedData != null && TryGetChances(player, sharedData, __instance.m_selectedRecipe.ItemData.m_quality + 1, out var chances))
				{
					string text = Loc.GameText("$forging_refine_chances").Replace("{0}", Percent(chances.Success)).Replace("{1}", Percent(chances.Downgrade))
						.Replace("{2}", Percent(chances.Break));
					string text2 = Loc.GameText("$forging_refine_refund").Replace("{0}", Percent(chances.Refund));
					__instance.m_recipeDecription.text = "<color=orange>" + text + "</color>\n" + text2 + "\n\n" + __instance.m_recipeDecription.text;
				}
			}
		}

		private static string Percent(float value)
		{
			return (value * 100f).ToString("0.#");
		}
	}

	private static readonly FieldInfo BreakRefundField = AccessTools.Field(typeof(ItemDrop.ItemData.SharedData), "m_breakReturnIngreientsAmount");

	private static readonly MethodInfo RequirementGetAmount = AccessTools.Method(typeof(Piece.Requirement), "GetAmount", new Type[1] { typeof(int) });

	private static readonly MethodInfo BreakRefundLevelAmountMethod = AccessTools.Method(typeof(ForgingRefinement), "BreakRefundLevelAmount");

	internal static readonly MethodInfo BreakRefundClampedAmountMethod = AccessTools.Method(typeof(ForgingRefinement), "BreakRefundClampedAmount");

	internal static bool RefinementEnabled
	{
		get
		{
			if (ValConfig.EnableForging.Value)
			{
				return ValConfig.EnableRefinementBonus.Value;
			}
			return false;
		}
	}

	internal static float RefineSkillFactor(Player player)
	{
		if (!RefinementEnabled || player == null)
		{
			return 0f;
		}
		if (Forging.ForgingLevel(player) < (float)ValConfig.RefinementBonusLevel.Value)
		{
			return 0f;
		}
		return player.GetBonusSkillFactor(Forging.ForgingSkill, ValConfig.ForgingBonusesPastLevel100);
	}

	internal static ItemDrop.ItemData.SharedData FindUpgraderResource(Recipe recipe)
	{
		if (recipe == null || recipe.m_resources == null)
		{
			return null;
		}
		Piece.Requirement[] resources = recipe.m_resources;
		foreach (Piece.Requirement requirement in resources)
		{
			if (requirement.m_upgraderResource && requirement.m_resItem != null)
			{
				return requirement.m_resItem.m_itemData.m_shared;
			}
		}
		return null;
	}

	internal static float DecayFactor(int targetLevel)
	{
		if (!ValConfig.EnableForging.Value || !ValConfig.EnableRefinementDecay.Value)
		{
			return 1f;
		}
		int num = targetLevel - ValConfig.RefineDecayStartLevel.Value;
		if (num <= 0)
		{
			return 1f;
		}
		return Mathf.Pow(1f - Mathf.Clamp01(ValConfig.RefineDecayRate.Value), num);
	}

	internal static RefineChances EffectiveChances(ItemDrop.ItemData.SharedData idol, float skillFactor, float decay)
	{
		RefineChances result = new RefineChances
		{
			Success = Mathf.Clamp01(idol.m_upgradeChance + skillFactor * ValConfig.RefineSuccessChanceBonus.Value) * decay,
			Refund = Mathf.Clamp01(idol.m_breakReturnIngreientsAmount + skillFactor * ValConfig.RefineBreakRefundBonus.Value) * decay
		};
		float num = Mathf.Clamp01(Mathf.Min(1f - result.Success, idol.m_breakChance));
		result.Break = num * Mathf.Clamp01(1f - skillFactor * ValConfig.RefineBreakChanceReduction.Value * decay);
		return result;
	}

	internal static bool TryGetChances(Player player, ItemDrop.ItemData.SharedData idol, int targetLevel, out RefineChances chances)
	{
		if (Modcheck.IsReforgedPotentialEnabled && (!RefinementEnabled || !ReforgedPotential.Supported))
		{
			return ReforgedPotential.TryGetConfiguredChances(idol, out chances);
		}
		chances = EffectiveChances(idol, RefineSkillFactor(player), DecayFactor(targetLevel));
		return true;
	}

	private static int RefinedMaxQuality(int fallback)
	{
		if (!ValConfig.EnableForging.Value || !ValConfig.CapRefinedBreakRefund.Value)
		{
			return fallback;
		}
		Recipe recipe = ((InventoryGui.instance != null) ? InventoryGui.instance.m_craftRecipe : null);
		if (recipe == null || recipe.m_item == null)
		{
			return fallback;
		}
		return Mathf.Max(1, recipe.m_item.m_itemData.m_shared.m_maxQuality);
	}

	internal static int BreakRefundLevelAmount(Piece.Requirement requirement, int level)
	{
		if (level <= RefinedMaxQuality(int.MaxValue))
		{
			return requirement.GetAmount(level);
		}
		return 0;
	}

	internal static int BreakRefundClampedAmount(Piece.Requirement requirement, int level)
	{
		return requirement.GetAmount(Mathf.Min(level, RefinedMaxQuality(level)));
	}

	internal static IEnumerable<CodeInstruction> CapBreakRefund(IEnumerable<CodeInstruction> instructions, string target, MethodInfo replacement, int expectedCalls)
	{
		CodeMatcher codeMatcher = new CodeMatcher(instructions);
		if (!codeMatcher.TryMatchEndForward("Unable to cap the break refund in " + target + ".", new CodeMatch(OpCodes.Ldfld, BreakRefundField)))
		{
			return codeMatcher.Instructions();
		}
		List<int> list = new List<int>();
		codeMatcher.Advance(1);
		while (codeMatcher.IsValid && !codeMatcher.Instruction.LoadsField(BreakRefundField))
		{
			if (codeMatcher.Instruction.Calls(RequirementGetAmount))
			{
				list.Add(codeMatcher.Pos);
			}
			codeMatcher.Advance(1);
		}
		if (list.Count != expectedCalls)
		{
			Logger.LogWarning($"Unable to cap the break refund in {target}: found {list.Count} GetAmount calls where {expectedCalls} were expected. It no longer prices the refund the way this mod expects, so items above their max level may return more than they are worth when they break.");
			return codeMatcher.Instructions();
		}
		foreach (int item in list)
		{
			codeMatcher.Start().Advance(item).Set(OpCodes.Call, replacement);
		}
		return codeMatcher.Instructions();
	}
}
