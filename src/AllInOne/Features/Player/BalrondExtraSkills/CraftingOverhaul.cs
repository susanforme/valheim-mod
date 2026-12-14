using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace BalrondExtraSkills;

internal static class CraftingOverhaul
{
	private struct RecipeBonusFields
	{
		internal FieldInfo Chance;

		internal FieldInfo Amount;
	}

	private struct CraftState
	{
		internal Recipe Recipe;

		internal FieldInfo BonusChanceField;

		internal FieldInfo BonusAmountField;

		internal object OldChance;

		internal object OldAmount;

		internal ItemDrop RefundItem;

		internal int RefundAmount;

		internal bool Refund;

		internal Player RefundPlayer;

		internal Inventory RefundInventory;

		internal int MaterialCountBefore;
	}

	[HarmonyPatch(typeof(InventoryGui), "DoCrafting")]
	private static class InventoryGui_DoCrafting_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(InventoryGui __instance, ref CraftState __state)
		{
			__state = default(CraftState);
			if (__instance == null)
			{
				return;
			}
			Recipe craftRecipe = __instance.m_craftRecipe;
			if (craftRecipe == null || craftRecipe.m_item == null || craftRecipe.m_item.m_itemData == null || craftRecipe.m_item.m_itemData.m_shared == null)
			{
				return;
			}
			__state.Recipe = craftRecipe;
			ExtraSkillsConfig settings = BesRuntime.Settings;
			if (settings == null)
			{
				return;
			}
			if (settings.CraftingExtraYieldEligibilityFix.Value)
			{
				ItemDrop.ItemData.SharedData shared = craftRecipe.m_item.m_itemData.m_shared;
				bool flag = craftRecipe.m_amount >= 2 && shared.m_maxStackSize > 1;
				RecipeBonusFields recipeBonusFields = GetRecipeBonusFields(craftRecipe.GetType());
				FieldInfo chance = recipeBonusFields.Chance;
				FieldInfo amount = recipeBonusFields.Amount;
				if (chance != null)
				{
					__state.BonusChanceField = chance;
					__state.OldChance = chance.GetValue(craftRecipe);
					if (!flag)
					{
						SetNumeric(chance, craftRecipe, 0f);
					}
				}
				if (amount != null)
				{
					__state.BonusAmountField = amount;
					__state.OldAmount = amount.GetValue(craftRecipe);
					if (flag)
					{
						SetNumeric(amount, craftRecipe, 1f);
					}
					else
					{
						SetNumeric(amount, craftRecipe, 0f);
					}
				}
			}
			if (!settings.MaterialMasteryEnabled.Value || !(Player.m_localPlayer != null) || craftRecipe.m_resources == null || BlacksmithingCrafting.IsDiscountedCraft(__instance, Player.m_localPlayer))
			{
				return;
			}
			Piece.Requirement requirement = null;
			int num = 0;
			int num2 = 0;
			bool flag2 = false;
			for (int i = 0; i < craftRecipe.m_resources.Length; i++)
			{
				Piece.Requirement requirement2 = craftRecipe.m_resources[i];
				if (requirement2 == null || requirement2.m_resItem == null)
				{
					continue;
				}
				int amount2 = requirement2.m_amount;
				ItemDrop component = requirement2.m_resItem.GetComponent<ItemDrop>();
				int num3 = ((!(component != null) || component.m_itemData == null || component.m_itemData.m_shared == null) ? 1 : component.m_itemData.m_shared.m_maxStackSize);
				if (amount2 >= settings.MaterialMasteryMinimumRequirement.Value && num3 > 1)
				{
					if (amount2 > num || (amount2 == num && num3 > num2))
					{
						requirement = requirement2;
						num = amount2;
						num2 = num3;
						flag2 = false;
					}
					else if (amount2 == num && num3 == num2)
					{
						flag2 = true;
					}
				}
			}
			if (requirement != null && !flag2)
			{
				float num4 = SkillRuntime.PositiveFactor(Player.m_localPlayer, Skills.SkillType.Crafting);
				float num5 = Mathf.Clamp01((float)num / 100f);
				float num6 = settings.MaterialMasteryMaxChanceAt100.Value * num4 * num5;
				if (UnityEngine.Random.value < num6)
				{
					__state.RefundItem = requirement.m_resItem;
					__state.RefundAmount = Mathf.Min(settings.MaterialMasteryMaxSaved.Value, num / 10);
					__state.RefundPlayer = Player.m_localPlayer;
					__state.RefundInventory = __state.RefundPlayer.GetInventory();
					__state.MaterialCountBefore = CountMaterial(__state.RefundInventory, requirement.m_resItem);
					__state.Refund = __state.RefundAmount > 0 && __state.MaterialCountBefore >= 0;
				}
			}
		}

		[HarmonyPostfix]
		private static void Postfix(ref CraftState __state)
		{
			Restore(ref __state);
			if (!__state.Refund || __state.RefundPlayer == null || __state.RefundPlayer != Player.m_localPlayer)
			{
				return;
			}
			int num = CountMaterial(__state.RefundInventory, __state.RefundItem);
			if (num >= 0)
			{
				int num2 = __state.MaterialCountBefore - num;
				if (num2 > 0)
				{
					TryRefund(__state.RefundPlayer, __state.RefundItem, Mathf.Min(num2, __state.RefundAmount));
				}
			}
		}

		[HarmonyFinalizer]
		private static Exception Finalizer(ref CraftState __state, Exception __exception)
		{
			Restore(ref __state);
			return __exception;
		}
	}

	private static readonly Dictionary<Type, RecipeBonusFields> RecipeFieldCache = new Dictionary<Type, RecipeBonusFields>();

	private static MethodInfo s_inventoryAddItemData;

	private static bool s_inventoryAddItemResolved;

	private static RecipeBonusFields GetRecipeBonusFields(Type recipeType)
	{
		if (recipeType == null)
		{
			return default(RecipeBonusFields);
		}
		if (RecipeFieldCache.TryGetValue(recipeType, out var value))
		{
			return value;
		}
		value = new RecipeBonusFields
		{
			Chance = recipeType.GetField("m_craftBonusChance", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic),
			Amount = recipeType.GetField("m_craftBonusAmount", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
		};
		RecipeFieldCache[recipeType] = value;
		return value;
	}

	private static MethodInfo ResolveInventoryAddItemData()
	{
		if (s_inventoryAddItemResolved)
		{
			return s_inventoryAddItemData;
		}
		s_inventoryAddItemResolved = true;
		MethodInfo[] methods = typeof(Inventory).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (MethodInfo methodInfo in methods)
		{
			if (!(methodInfo == null) && !(methodInfo.Name != "AddItem"))
			{
				ParameterInfo[] parameters = methodInfo.GetParameters();
				if (parameters.Length == 1 && parameters[0].ParameterType == typeof(ItemDrop.ItemData))
				{
					s_inventoryAddItemData = methodInfo;
					break;
				}
			}
		}
		return s_inventoryAddItemData;
	}

	private static void Restore(ref CraftState s)
	{
		try
		{
			if (s.Recipe != null && s.BonusChanceField != null)
			{
				s.BonusChanceField.SetValue(s.Recipe, s.OldChance);
			}
			if (s.Recipe != null && s.BonusAmountField != null)
			{
				s.BonusAmountField.SetValue(s.Recipe, s.OldAmount);
			}
		}
		catch
		{
		}
		s.BonusChanceField = null;
		s.BonusAmountField = null;
	}

	private static void SetNumeric(FieldInfo f, object target, float v)
	{
		if (f.FieldType == typeof(float))
		{
			f.SetValue(target, v);
		}
		else if (f.FieldType == typeof(int))
		{
			f.SetValue(target, Mathf.RoundToInt(v));
		}
	}

	private static int CountMaterial(Inventory inventory, ItemDrop ingredient)
	{
		if (inventory == null || ingredient == null || ingredient.m_itemData == null || ingredient.m_itemData.m_shared == null || inventory.m_inventory == null)
		{
			return -1;
		}
		string name = ingredient.gameObject.name;
		string name2 = ingredient.m_itemData.m_shared.m_name;
		int num = 0;
		foreach (ItemDrop.ItemData item in inventory.m_inventory)
		{
			if (item == null || item.m_shared == null || item.m_stack <= 0)
			{
				continue;
			}
			if (item.m_dropPrefab != null)
			{
				if (item.m_dropPrefab.name != name)
				{
					continue;
				}
			}
			else if (item.m_shared.m_name != name2)
			{
				continue;
			}
			num += item.m_stack;
		}
		return num;
	}

	private static void TryRefund(Player p, ItemDrop drop, int amount)
	{
		if (p == null || drop == null || drop.m_itemData == null || amount <= 0)
		{
			return;
		}
		try
		{
			ItemDrop.ItemData itemData = drop.m_itemData.Clone();
			itemData.m_stack = amount;
			Inventory inventory = p.GetInventory();
			MethodInfo methodInfo = ResolveInventoryAddItemData();
			if (inventory != null && methodInfo != null)
			{
				methodInfo.Invoke(inventory, new object[1] { itemData });
			}
		}
		catch (Exception ex)
		{
			if (BesRuntime.Settings != null && BesRuntime.Settings.LogCompatibility.Value && BesRuntime.Log != null)
			{
				BesRuntime.Log.LogWarning("[BES MaterialMastery] Refund failed: " + ex.Message);
			}
		}
	}
}
