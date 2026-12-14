using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace AllInOne.SkillFeatures;

internal class Crafting
{
	[HarmonyPatch(typeof(Humanoid))]
	public static class BlockDurabilityReduction
	{
		[HarmonyTranspiler]
		[HarmonyPatch("BlockAttack")]
		public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			CodeMatcher codeMatcher = new CodeMatcher(instructions);
			if (codeMatcher.TryMatchStartForward("Unable to patch Block Durability reduction.", new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(ItemDrop.ItemData.SharedData), "m_useDurabilityDrain"))))
			{
				codeMatcher.Advance(1).RemoveInstructions(4).InsertAndAdvance(Transpilers.EmitDelegate<Func<float, float>>(CheckAndReduceDurabilityCost));
			}
			return codeMatcher.Instructions();
		}
	}

	[HarmonyPatch(typeof(Attack))]
	public static class RangedAttackReduceDurabilityCost
	{
		[HarmonyTranspiler]
		[HarmonyPatch("ProjectileAttackTriggered")]
		public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			CodeMatcher codeMatcher = new CodeMatcher(instructions);
			if (codeMatcher.TryMatchStartForward("Unable to patch Ranged attack durability reduction.", new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(ItemDrop.ItemData.SharedData), "m_useDurabilityDrain"))))
			{
				codeMatcher.Advance(1).InsertAndAdvance(Transpilers.EmitDelegate<Func<float, float>>(CheckAndReduceDurabilityCost));
			}
			return codeMatcher.Instructions();
		}
	}

	[HarmonyPatch(typeof(Attack))]
	public static class MeleeAttackReduceDurabilityCost
	{
		[HarmonyTranspiler]
		[HarmonyPatch("DoMeleeAttack")]
		public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			CodeMatcher codeMatcher = new CodeMatcher(instructions);
			if (codeMatcher.TryMatchStartForward("Unable to patch Melee attack durability reduction.", new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(ItemDrop.ItemData.SharedData), "m_useDurabilityDrain"))))
			{
				codeMatcher.Advance(1).InsertAndAdvance(Transpilers.EmitDelegate<Func<float, float>>(CheckAndReduceDurabilityCost));
			}
			return codeMatcher.Instructions();
		}
	}

	[HarmonyPatch(typeof(Attack))]
	public static class DoNonAttackReduceDurabilityCost
	{
		[HarmonyTranspiler]
		[HarmonyPatch("DoNonAttack")]
		public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			CodeMatcher codeMatcher = new CodeMatcher(instructions);
			if (codeMatcher.TryMatchStartForward("Unable to patch DoNonAttack durability reduction.", new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(ItemDrop.ItemData.SharedData), "m_useDurabilityDrain"))))
			{
				codeMatcher.Advance(1).InsertAndAdvance(Transpilers.EmitDelegate<Func<float, float>>(CheckAndReduceDurabilityCost));
			}
			return codeMatcher.Instructions();
		}
	}

	[HarmonyPatch(typeof(InventoryGui))]
	public static class CraftingItemBonusDropsPatch
	{
		[HarmonyTranspiler]
		[HarmonyPatch("DoCrafting")]
		private static IEnumerable<CodeInstruction> ConstructorTranspiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
		{
			CodeMatcher codeMatcher = new CodeMatcher(instructions, generator);
			if (!codeMatcher.TryMatchStartForward("Unable to patch Crafting bonus.", new CodeMatch(OpCodes.Ldc_I4_0), new CodeMatch((CodeInstruction instr) => instr.IsStloc()), new CodeMatch((CodeInstruction instr) => instr.IsLdloc()), new CodeMatch(OpCodes.Ldnull), new CodeMatch(OpCodes.Call, AccessTools.Method(typeof(UnityEngine.Object), "op_Inequality")), new CodeMatch((CodeInstruction instr) => instr.opcode == OpCodes.Brfalse || instr.opcode == OpCodes.Brfalse_S)))
			{
				return codeMatcher.Instructions();
			}
			int pos = codeMatcher.Pos;
			if (!(codeMatcher.InstructionAt(5).operand is Label label))
			{
				Logger.LogWarning("Unable to patch Crafting bonus. Vanilla's bonus block no longer branches to a label. Skipping this patch.");
				return codeMatcher.Instructions();
			}
			if (!codeMatcher.TryMatchStartForward("Unable to patch Crafting bonus.", new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(InventoryGui), "m_craftBonusAmount")), new CodeMatch(OpCodes.Add), new CodeMatch((CodeInstruction instr) => instr.IsStloc()), new CodeMatch((CodeInstruction instr) => instr.IsLdloc()), new CodeMatch((CodeInstruction instr) => instr.IsLdloc()), new CodeMatch(OpCodes.Add), new CodeMatch((CodeInstruction instr) => instr.IsStloc())))
			{
				return codeMatcher.Instructions();
			}
			CodeInstruction codeInstruction = codeMatcher.InstructionAt(3).Clone();
			CodeInstruction codeInstruction2 = codeMatcher.InstructionAt(6).Clone();
			// Preserve the vanilla branch when that skill is disabled. Otherwise
			// the shared yield calculation replaces its rolls for this craft.
			var vanilla = generator.DefineLabel();
			codeMatcher.Start().Advance(pos + 2);
			codeMatcher.Instruction.labels.Add(vanilla);
			codeMatcher.Insert(new CodeInstruction(OpCodes.Ldarg_0),
				Transpilers.EmitDelegate<Func<InventoryGui, bool>>(CraftRewards.OwnsYield),
				new CodeInstruction(OpCodes.Brfalse, vanilla),
				new CodeInstruction(OpCodes.Ldarg_0), codeInstruction,
				Transpilers.EmitDelegate<Func<InventoryGui, int, int>>(CraftableBonus), codeInstruction2,
				new CodeInstruction(OpCodes.Br, label));
			return codeMatcher.Instructions();
		}
	}

	[HarmonyPatch(typeof(InventoryGui))]
	public static class CraftingItemRefundPatch
	{
		[HarmonyTranspiler]
		[HarmonyPatch("DoCrafting")]
		public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			return InsertCraftingRefund(instructions, "DoCrafting");
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "DoCrafting")]
	public static class CraftedItemQualityPatch
	{
		[HarmonyPrefix]
		private static void Prefix(InventoryGui __instance, bool __runOriginal)
		{
			PendingCraftQuality = 0;
			PendingCraftPrefab = null;
			AppliedCraftQuality = 0;
			if (__runOriginal && Settings.Ready && __instance.m_craftRecipe)
			{
				int multiplier = ((!__instance.m_multiCrafting) ? 1 : __instance.m_multiCraftAmount);
				int num = CraftedItemQuality(__instance.m_craftRecipe, __instance.m_craftUpgradeItem, multiplier);
				if (num > 0)
				{
					PendingCraftQuality = num;
					PendingCraftPrefab = __instance.m_craftRecipe.m_item.gameObject.name;
					Logger.LogDebug($"Ingredient quality earns {PendingCraftPrefab} a quality of {num}.");
				}
			}
		}

		[HarmonyPostfix]
		private static void Postfix(InventoryGui __instance)
		{
			if (AppliedCraftQuality > 0 && Player.m_localPlayer != null && DamageText.instance != null)
			{
				Vector3 vector = Player.m_localPlayer.transform.position + Vector3.up;
				string text = Loc.GameText("$craft_quality_bonus");
				DamageText.instance.ShowText(DamageText.TextType.Bonus, vector, text.Replace("{0}", AppliedCraftQuality.ToString()), player: true);
				__instance.m_craftBonusEffect.Create(vector, Quaternion.identity);
			}
			PendingCraftQuality = 0;
			PendingCraftPrefab = null;
			AppliedCraftQuality = 0;
		}
	}

	[HarmonyPatch(typeof(Inventory), "AddItem", new Type[]
	{
		typeof(string),
		typeof(int),
		typeof(int),
		typeof(int),
		typeof(long),
		typeof(string),
		typeof(Vector2i),
		typeof(bool),
		typeof(bool),
		typeof(bool)
	})]
	public static class CraftedItemQualityAddPatch
	{
		[HarmonyPrefix]
		private static void Prefix(string name, ref int quality)
		{
			if (PendingCraftQuality > 0 && !(name != PendingCraftPrefab))
			{
				if (quality < PendingCraftQuality)
				{
					AppliedCraftQuality = PendingCraftQuality;
					quality = PendingCraftQuality;
				}
				PendingCraftQuality = 0;
				PendingCraftPrefab = null;
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "UpdateRecipe")]
	public static class CraftedItemQualityPreviewPatch
	{
		[HarmonyPostfix]
		private static void Postfix(InventoryGui __instance)
		{
			if (!PerkConfig.ScaleCraftedEquipmentQuality.Value || Player.m_localPlayer == null)
			{
				return;
			}
			Recipe recipe = __instance.m_selectedRecipe.Recipe;
			if (!(recipe == null))
			{
				int num = CraftedItemQuality(recipe, __instance.m_selectedRecipe.ItemData, IngredientQuality.PanelCraftMultiplier());
				if (num > 0)
				{
					string text = Loc.GameText("$craft_quality_bonus");
					__instance.m_recipeName.text = __instance.m_recipeName.text + " <color=orange>" + text.Replace("{0}", num.ToString()) + "</color>";
				}
			}
		}
	}

	private static readonly MethodInfo ConsumeResourcesMethod = AccessTools.Method(typeof(Player), "ConsumeResources");

	private static int PendingCraftQuality = 0;

	private static string PendingCraftPrefab = null;

	private static int AppliedCraftQuality = 0;

	internal static void ResetSession()
	{
		PendingCraftQuality = AppliedCraftQuality = 0;
		PendingCraftPrefab = null;
	}

	public static float CheckAndReduceDurabilityCost(float item_durability_drain)
	{
		if (PerkConfig.EnableDurabilityLossPrevention.Value && Player.m_localPlayer != null)
		{
			float skillFactor = Player.m_localPlayer.GetSkillFactor(Skills.SkillType.Crafting);
			float value = UnityEngine.Random.value;
			float num = PerkConfig.ChanceForDurabilityLossPrevention.Value;
			if (PerkConfig.ScaleDurabilitySaveBySkillLevel.Value)
			{
				num *= SkillCaps.BonusFactor(skillFactor, PerkConfig.CraftingBonusesPastLevel100);
			}
			if ((float)PerkConfig.DurabilitySaveLevel.Value <= Mathf.Round(skillFactor * 100f) && value < num)
			{
				Logger.LogDebug($"Skipping durability usage {value} < {num}");
				return 0f;
			}
		}
		return item_durability_drain;
	}

	private static int CraftableBonus(InventoryGui instance, int base_amount_crafted)
	{
		if (!CraftRewards.OwnsYield(instance) || Player.m_localPlayer == null)
		{
			return base_amount_crafted;
		}
		int num = base_amount_crafted;
		CraftingStation currentCraftingStation = Player.m_localPlayer.GetCurrentCraftingStation();
		float bonusSkillFactor;
		float skillLevel;
		if (instance.m_craftRecipe.m_craftingStation != null && instance.m_craftRecipe.m_craftingStation.m_craftingSkill == Skills.SkillType.Cooking)
		{
			bonusSkillFactor = Player.m_localPlayer.GetBonusSkillFactor(Skills.SkillType.Cooking, PerkConfig.CookingBonusesPastLevel100);
			skillLevel = Player.m_localPlayer.GetSkillLevel(Skills.SkillType.Cooking);
		}
		else
		{
			bonusSkillFactor = Player.m_localPlayer.GetBonusSkillFactor(Skills.SkillType.Crafting, PerkConfig.CraftingBonusesPastLevel100);
			skillLevel = Player.m_localPlayer.GetSkillLevel(Skills.SkillType.Crafting);
		}
		if (currentCraftingStation != null && instance.m_craftRecipe.m_craftingStation != null && instance.m_craftUpgradeItem == null)
		{
			Logger.LogDebug($"Determining crafting recipe bonus amount with {instance.m_craftRecipe.m_craftingStation.m_craftingSkill} {skillLevel}");
			var recipe = instance.m_craftRecipe;
			bool safe = SkillServices.Settings?.CraftingExtraYieldEligibilityFix.Value == true;
			int stack = recipe.m_item.m_itemData.m_shared.m_maxStackSize;
			if (CraftRewardRules.Yield(recipe.m_amount, stack, 1, safe) == 0) return num;
			int runs = instance.m_multiCrafting ? instance.m_multiCraftAmount : 1;
			for (int run = 0; run < runs; ++run)
			{
				int requested = GetCraftingItemBonusAmount(instance, base_amount_crafted, bonusSkillFactor, skillLevel,
					recipe.m_craftingStation.m_craftingSkill);
				num += CraftRewardRules.Yield(recipe.m_amount, stack, requested, safe);
			}
		}
		if (num != base_amount_crafted)
		{
			Vector3 vector = Player.m_localPlayer.transform.position + Vector3.up;
			DamageText.instance.ShowText(DamageText.TextType.Bonus, vector, $"+{num - base_amount_crafted}", player: true);
			instance.m_craftBonusEffect.Create(vector, Quaternion.identity);
		}
		return num;
	}

	private static int RefundableAmount(Piece.Requirement resource, CraftingStation station, int quality, bool upgrading)
	{
		if (resource.m_resItem == null)
		{
			return 0;
		}
		bool flag = IngredientQuality.IsSpentAt(resource, station);
		if (resource.m_upgraderResource)
		{
			bool value;
			if (!flag)
			{
				if (upgrading)
				{
					goto IL_0041;
				}
				value = PerkConfig.RefundIdolsFromCrafting.Value;
			}
			else
			{
				value = PerkConfig.RefundForgeOfPotentialIdols.Value;
			}
			if (!value)
			{
				goto IL_0041;
			}
		}
		else if (!flag)
		{
			return 0;
		}
		return resource.GetAmount(quality);
		IL_0041:
		return 0;
	}

	private static void DetermineCraftingRefund(InventoryGui instance)
	{
		try
		{
			var player = Player.m_localPlayer;
			if (!Settings.Ready || !player || !instance || !instance.m_craftRecipe ||
				instance.m_craftRecipe.m_requireOnlyOneIngredient || player.NoCostCheat() ||
				ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoCraftCost)) return;
			bool upgrade = instance.m_craftUpgradeItem != null;
			int quality = upgrade ? instance.m_craftUpgradeItem.m_quality + 1 : 1;
			var station = player.GetCurrentCraftingStation();
			bool discounted = BlacksmithingCrafting.IsDiscountedCraft(instance, player);
			var mastery = CraftRewards.Mastery(instance.m_craftRecipe, station, quality, discounted);
			bool ordinary = PerkConfig.EnableCrafting.Value && PerkConfig.EnableMaterialReturns.Value &&
				player.GetSkillLevel(Skills.SkillType.Crafting) >= PerkConfig.CraftingMaterialReturnsLevel.Value;
			if (!ordinary && mastery == null) return;
			float factor = ordinary ? player.GetBonusSkillFactor(Skills.SkillType.Crafting, PerkConfig.CraftingBonusesPastLevel100) : 0f;
			float masteryFactor = mastery == null ? 0 : SkillRuntime.PositiveFactor(player, Skills.SkillType.Crafting);
			float chance = PerkConfig.ChanceForMaterialReturn.Value * factor;
			int runs = instance.m_multiCrafting ? instance.m_multiCraftAmount : 1;
			var dictionary = new Dictionary<ItemDrop, int>();
			foreach (var requirement in instance.m_craftRecipe.m_resources)
			{
				if (requirement == null || !requirement.m_resItem) continue;
				bool bulk = mastery == requirement;
				int eligible = ordinary ? RefundableAmount(requirement, station, quality, upgrade) : 0;
				int cost = bulk ? requirement.GetAmount(quality) : eligible;
				if (cost <= 0) continue;
				int total = 0;
				for (int run = 0; run < runs; ++run)
				{
					int ordinaryReturn = 0;
					if (eligible > 0 && chance > 0f)
					{
						float roll = UnityEngine.Random.value;
						if (roll < chance)
							ordinaryReturn = eligible > 1 ? Mathf.RoundToInt(eligible * PerkConfig.MaxCraftingMaterialReturnPercent.Value * factor)
								: roll < chance / 2f ? 1 : 0;
					}
					int masteryReturn = bulk ? CraftRewards.MasteryRoll(cost, masteryFactor) : 0;
					total += CraftRewardRules.Refund(cost, ordinaryReturn, masteryReturn, discounted);
				}
				if (total == 0) continue;
				dictionary.TryGetValue(requirement.m_resItem, out var previous);
				dictionary[requirement.m_resItem] = previous + total;
			}
			if (dictionary.Count == 0)
			{
				return;
			}
			Vector3 vector = Player.m_localPlayer.transform.position + Vector3.up;
			if (DamageText.instance) DamageText.instance.ShowText(DamageText.TextType.Bonus, vector, Loc.GameText("$craft_refund"), player: true);
			instance.m_craftBonusEffect.Create(vector, Quaternion.identity);
			foreach (KeyValuePair<ItemDrop, int> item in dictionary)
			{
				bool flag2 = Player.m_localPlayer.GetInventory().AddItem(item.Key.gameObject, item.Value);
				Logger.LogDebug($"Refund to add: {item.Key.name} {item.Value} | refunded? {flag2}");
			}
		}
		catch (Exception arg)
		{
			Logger.LogWarning($"Crafting refund failed: {arg}");
		}
	}

	internal static IEnumerable<CodeInstruction> InsertCraftingRefund(IEnumerable<CodeInstruction> instructions, string target)
	{
		CodeMatcher codeMatcher = new CodeMatcher(instructions);
		if (codeMatcher.TryMatchStartForward("Unable to patch Crafting Refunds in " + target + ".", new CodeMatch((CodeInstruction instr) => instr.Calls(ConsumeResourcesMethod))))
		{
			codeMatcher.Advance(1).InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_0), Transpilers.EmitDelegate<Action<InventoryGui>>(DetermineCraftingRefund));
		}
		return codeMatcher.Instructions();
	}

	internal static int AverageIngredientTier(Recipe recipe, Inventory inventory, CraftingStation station, int baseQuality, int multiplier)
	{
		Piece.Requirement[] resources = recipe.m_resources;
		if (resources == null || inventory == null)
		{
			return 0;
		}
		int num = 0;
		int num2 = 0;
		Piece.Requirement[] array = resources;
		foreach (Piece.Requirement requirement in array)
		{
			if (IngredientQuality.IsSpentAt(requirement, station) && IngredientQuality.HasQuality(requirement))
			{
				int num3 = requirement.GetAmount(baseQuality) * multiplier;
				if (num3 > 0)
				{
					int b = IngredientQuality.SelectTier(inventory, requirement.m_resItem.m_itemData, num3);
					num += Mathf.Max(1, b) * num3;
					num2 += num3;
				}
			}
		}
		if (num2 <= 0)
		{
			return 0;
		}
		return num / num2;
	}

	internal static int CraftedItemQuality(Recipe recipe, ItemDrop.ItemData upgradeItem, int multiplier)
	{
		if (!PerkConfig.ScaleCraftedEquipmentQuality.Value || Player.m_localPlayer == null)
		{
			return 0;
		}
		CraftingStation currentCraftingStation = Player.m_localPlayer.GetCurrentCraftingStation();
		if (IngredientQuality.Classify(recipe, currentCraftingStation, out var _) != IngredientQuality.CraftMode.ItemQuality)
		{
			return 0;
		}
		int num = ((upgradeItem == null) ? 1 : (upgradeItem.m_quality + 1));
		int num2 = AverageIngredientTier(recipe, Player.m_localPlayer.GetInventory(), currentCraftingStation, num, multiplier);
		if (num2 <= num)
		{
			return 0;
		}
		num2 = Mathf.Min(num2, recipe.m_item.m_itemData.m_shared.m_maxQuality);
		if (recipe.m_craftingStation != null || recipe.m_repairStation != null)
		{
			int b = ((currentCraftingStation != null) ? currentCraftingStation.GetLevel() : 0) - Mathf.Max(1, recipe.m_minStationLevel) + 1;
			num2 = Mathf.Min(num2, b);
		}
		if (num2 <= num)
		{
			return 0;
		}
		return num2;
	}

	private static int GetCraftingItemBonusAmount(InventoryGui instance, int base_amount_crafted, float skill_factor, float player_skill_level, Skills.SkillType craftingSkill)
	{
		int num = 0;
		if (craftingSkill == Skills.SkillType.Cooking && (!PerkConfig.EnableCookingBonusItems.Value || (float)PerkConfig.RequiredLevelForBonusCookingItems.Value > player_skill_level))
		{
			Logger.LogDebug($"Cooking bonus not enabled ({PerkConfig.EnableCookingBonusItems.Value}) or skill level too low ({player_skill_level} < {PerkConfig.RequiredLevelForBonusCookingItems.Value})");
			return num;
		}
		if (craftingSkill == Skills.SkillType.Crafting && (!PerkConfig.EnableBonusItemCrafting.Value || (float)PerkConfig.CraftingBonusCraftsLevel.Value > player_skill_level))
		{
			Logger.LogDebug($"Crafting bonus not enabled ({PerkConfig.EnableBonusItemCrafting.Value}) or skill level too low ({player_skill_level} < {PerkConfig.CraftingBonusCraftsLevel.Value})");
			return num;
		}
		float num2 = ((craftingSkill != Skills.SkillType.Cooking) ? (PerkConfig.CraftingBonusChance.Value * skill_factor) : (PerkConfig.ChanceForCookingBonusItems.Value * skill_factor));
		int num3 = 1;
		if (craftingSkill != Skills.SkillType.Cooking && instance.m_craftRecipe.m_amount > 1 && PerkConfig.EnableCraftBonusAsFraction.Value)
		{
			num3 = Mathf.RoundToInt((float)instance.m_craftRecipe.m_amount * PerkConfig.CraftBonusFractionOfCraftNumber.Value);
			Logger.LogDebug($"Bonus updated now {num3}, using fraction of result.");
		}
		int num4 = ((craftingSkill != Skills.SkillType.Cooking) ? PerkConfig.CraftingMaxBonus.Value : PerkConfig.CookingBonusItemMaxAmount.Value);
		for (int i = 1; i <= num4; i++)
		{
			float num5 = UnityEngine.Random.Range(0f, 1f);
			Logger.LogDebug($"Bonus crafting roll {i}: {num2} >= {num5}");
			if (!(num2 >= num5))
			{
				break;
			}
			num += num3;
		}
		Logger.LogDebug($"Crafting {instance.m_craftRecipe.m_item.m_itemData.m_shared.m_name} with new total {base_amount_crafted} + (bonus) {num}.");
		return num;
	}
}
