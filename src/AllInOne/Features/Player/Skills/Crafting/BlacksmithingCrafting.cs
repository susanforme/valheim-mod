using System;
using HarmonyLib;

namespace AllInOne.SkillFeatures;

internal static class BlacksmithingCrafting
{
	internal enum GearCategory
	{
		Other,
		Ammunition,
		Cape,
		Armor,
		Shield,
		OneHanded,
		Ranged,
		TwoHanded
	}

	private struct Tier
	{
		internal readonly int Minimum;

		internal readonly int Materials;

		internal readonly int PerMaterial;

		internal readonly int Total;

		internal Tier(int min, int materials, int perMaterial, int total)
		{
			Minimum = min;
			Materials = materials;
			PerMaterial = perMaterial;
			Total = total;
		}
	}

	private sealed class Scope : IDisposable
	{
		internal Scope Previous;

		internal Piece.Requirement[] Requirements;

		internal int[] Savings;

		internal float ExperienceMultiplier = 1f;

		private bool _disposed;

		public void Dispose()
		{
			if (!_disposed)
			{
				_disposed = true;
				if (s_scope == this)
				{
					s_scope = Previous;
				}
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "UpdateRecipe")]
	private static class UpdateRecipeScope
	{
		[HarmonyPrefix]
		private static void Prefix(InventoryGui __instance, out Scope __state)
		{
			__state = Enter(__instance);
		}

		[HarmonyPostfix]
		private static void Postfix(Scope __state)
		{
			__state?.Dispose();
		}

		[HarmonyFinalizer]
		private static Exception Finalizer(Scope __state, Exception __exception)
		{
			__state?.Dispose();
			return __exception;
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnCraftPressed")]
	private static class OnCraftPressedScope
	{
		[HarmonyPrefix]
		private static void Prefix(InventoryGui __instance, out Scope __state)
		{
			__state = Enter(__instance);
		}

		[HarmonyPostfix]
		private static void Postfix(Scope __state)
		{
			__state?.Dispose();
		}

		[HarmonyFinalizer]
		private static Exception Finalizer(Scope __state, Exception __exception)
		{
			__state?.Dispose();
			return __exception;
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "DoCrafting")]
	private static class DoCraftingScope
	{
		[HarmonyPrefix, HarmonyPriority(Priority.First + 200)]
		private static void Prefix(InventoryGui __instance, out Scope __state)
		{
			__state = Enter(__instance, isCraftExecution: true);
		}

		[HarmonyPostfix]
		private static void Postfix(Scope __state)
		{
			__state?.Dispose();
		}

		[HarmonyFinalizer]
		private static Exception Finalizer(Scope __state, Exception __exception)
		{
			__state?.Dispose();
			return __exception;
		}
	}

	[HarmonyPatch(typeof(Piece.Requirement), "GetAmount")]
	private static class RequirementGetAmountPatch
	{
		[HarmonyPostfix]
		[HarmonyPriority(0)]
		private static void Postfix(Piece.Requirement __instance, int __0, ref int __result)
		{
			Scope s_scope = BlacksmithingCrafting.s_scope;
			if (s_scope == null || s_scope.Requirements == null || __instance == null || __0 != 1 || __result <= 1)
			{
				return;
			}
			for (int i = 0; i < s_scope.Requirements.Length; i++)
			{
				if (s_scope.Requirements[i] == __instance)
				{
					__result = Math.Max(1, __result - s_scope.Savings[i]);
					break;
				}
			}
		}
	}

	[HarmonyPatch(typeof(Skills), "RaiseSkill")]
	private static class GearCraftingXpPatch
	{
		[HarmonyPrefix]
		private static void Prefix(Skills.SkillType skillType, ref float factor)
		{
			Scope s_scope = BlacksmithingCrafting.s_scope;
			if (Settings.Ready && s_scope != null && skillType == Skills.SkillType.Crafting && !(factor <= 0f))
			{
				factor *= s_scope.ExperienceMultiplier;
			}
		}
	}

	[ThreadStatic]
	private static Scope s_scope;

	internal static void ResetSession() => s_scope = null;

	internal static GearCategory Classify(Recipe recipe)
	{
		if (recipe == null || recipe.m_item == null || recipe.m_item.m_itemData == null || recipe.m_item.m_itemData.m_shared == null)
		{
			return GearCategory.Other;
		}
		switch (recipe.m_item.m_itemData.m_shared.m_itemType.ToString())
		{
		case "Ammo":
		case "AmmoNonEquip":
			return GearCategory.Ammunition;
		case "Shoulder":
			return GearCategory.Cape;
		case "Helmet":
		case "Chest":
		case "Legs":
			return GearCategory.Armor;
		case "Shield":
			return GearCategory.Shield;
		case "OneHandedWeapon":
			return GearCategory.OneHanded;
		case "Bow":
			return GearCategory.Ranged;
		case "TwoHandedWeapon":
		case "TwoHandedWeaponLeft":
			return GearCategory.TwoHanded;
		default:
			return GearCategory.Other;
		}
	}

	private static Tier GetTier(float level)
	{
		if (level >= 100f)
		{
			return new Tier(8, 4, 2, 4);
		}
		if (level >= 85f)
		{
			return new Tier(8, 3, 2, 3);
		}
		if (level >= 75f)
		{
			return new Tier(10, 2, 2, 3);
		}
		if (level >= 65f)
		{
			return new Tier(12, 2, 1, 2);
		}
		if (level >= 55f)
		{
			return new Tier(14, 2, 1, 2);
		}
		if (level >= 45f)
		{
			return new Tier(16, 1, 1, 1);
		}
		if (level >= 35f)
		{
			return new Tier(18, 1, 1, 1);
		}
		if (level >= 25f)
		{
			return new Tier(20, 1, 1, 1);
		}
		return new Tier(int.MaxValue, 0, 0, 0);
	}

	internal static int[] CalculateSavings(int[] amounts, float level)
	{
		if (amounts == null)
		{
			return null;
		}
		int num = amounts.Length;
		int[] array = new int[num];
		Tier tier = GetTier(level);
		if (tier.Materials == 0 || num == 0)
		{
			return array;
		}
		int[] array2 = new int[num];
		for (int i = 0; i < num; i++)
		{
			int num2 = i;
			while (num2 > 0 && amounts[array2[num2 - 1]] < amounts[i])
			{
				array2[num2] = array2[num2 - 1];
				num2--;
			}
			array2[num2] = i;
		}
		int num3 = tier.Total;
		int num4 = 0;
		for (int j = 0; j < num; j++)
		{
			if (num4 >= tier.Materials)
			{
				break;
			}
			if (num3 <= 0)
			{
				break;
			}
			int num5 = array2[j];
			int num6 = amounts[num5];
			if (num6 >= tier.Minimum && num6 > 1)
			{
				int val = Math.Min(num6 / tier.Minimum, Math.Min(tier.PerMaterial, num3));
				val = Math.Min(val, num6 - 1);
				if (val > 0)
				{
					array[num5] = val;
					num3 -= val;
					num4++;
				}
			}
		}
		return array;
	}

	private static bool IsNormalGearCraft(Recipe craftRecipe, ItemDrop.ItemData upgrade, Player player, ExtraSkillsConfig cfg)
	{
		if (!Settings.Ready || !player || player != Player.m_localPlayer || cfg == null || !craftRecipe || upgrade != null)
			return false;
		if (craftRecipe.m_requireOnlyOneIngredient || craftRecipe.m_noCraftOnlyUpgrade)
		{
			return false;
		}
		return Classify(craftRecipe) != GearCategory.Other;
	}

	internal static bool IsDiscountedCraft(InventoryGui gui, Player player)
	{
		ExtraSkillsConfig settings = SkillServices.Settings;
		if (settings == null || !settings.BlacksmithingEnabled.Value || !IsNormalGearCraft(gui.m_craftRecipe, gui.m_craftUpgradeItem, player, settings))
		{
			return false;
		}
		float level = SkillRuntime.GetLevel(player, Skills.SkillType.Crafting);
		if (level < 25f)
		{
			return false;
		}
		int[] savings = GetSavings(gui.m_craftRecipe, level);
		if (savings == null)
		{
			return false;
		}
		int[] array = savings;
		foreach (int num in array)
		{
			if (num > 0)
			{
				return true;
			}
		}
		return false;
	}

	private static int[] GetSavings(Recipe recipe, float level)
	{
		if (recipe == null || recipe.m_resources == null)
		{
			return null;
		}
		Piece.Requirement[] resources = recipe.m_resources;
		int[] array = new int[resources.Length];
		for (int i = 0; i < resources.Length; i++)
		{
			Piece.Requirement requirement = resources[i];
			array[i] = ((requirement != null && requirement.m_resItem != null && !requirement.m_upgraderResource) ? Math.Max(0, requirement.m_amount) : 0);
		}
		return CalculateSavings(array, level);
	}

	private static float GetExperienceMultiplier(GearCategory category, ExtraSkillsConfig cfg)
	{
		if (cfg == null || !cfg.GearCraftingXpEnabled.Value)
		{
			return 1f;
		}
		return category switch
		{
			GearCategory.Ammunition => cfg.GearXpAmmunition.Value,
			GearCategory.Cape => cfg.GearXpCape.Value,
			GearCategory.Armor => cfg.GearXpArmor.Value,
			GearCategory.Shield => cfg.GearXpShield.Value,
			GearCategory.OneHanded => cfg.GearXpOneHanded.Value,
			GearCategory.Ranged => cfg.GearXpRanged.Value,
			GearCategory.TwoHanded => cfg.GearXpTwoHanded.Value,
			_ => 1f,
		};
	}

	private static Scope Enter(InventoryGui gui, bool isCraftExecution = false)
	{
		Scope scope = (s_scope = new Scope
		{
			Previous = s_scope
		});
		Player localPlayer = Player.m_localPlayer;
		ExtraSkillsConfig settings = SkillServices.Settings;
		var craftRecipe = isCraftExecution ? gui.m_craftRecipe : gui.m_selectedRecipe.Recipe;
		var upgrade = isCraftExecution ? gui.m_craftUpgradeItem : gui.m_selectedRecipe.ItemData;
		if (!IsNormalGearCraft(craftRecipe, upgrade, localPlayer, settings)) return scope;
		GearCategory category = Classify(craftRecipe);
		scope.ExperienceMultiplier = (isCraftExecution ? GetExperienceMultiplier(category, settings) : 1f);
		if (!settings.BlacksmithingEnabled.Value)
		{
			return scope;
		}
		float level = SkillRuntime.GetLevel(localPlayer, Skills.SkillType.Crafting);
		if (level < 25f)
		{
			return scope;
		}
		int[] savings = GetSavings(craftRecipe, level);
		if (savings == null)
		{
			return scope;
		}
		scope.Requirements = craftRecipe.m_resources;
		scope.Savings = savings;
		return scope;
	}
}
