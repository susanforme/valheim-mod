using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using ImpactfulSkills.patches;
using UnityEngine;

namespace ImpactfulSkills.compatibility;

internal static class ReforgedPotential
{
	[HarmonyPatch]
	private static class BreakRefundCap
	{
		private static bool Prepare(MethodBase original)
		{
			if (!Modcheck.IsReforgedPotentialEnabled)
			{
				return false;
			}
			bool flag = RefinementRoll() != null;
			if (original == null && !flag)
			{
				Logger.LogWarning("Reforged Potential is installed but ReforgedPotential.ReforgedPotential+InventoryGuiPatch.DoCraftingPrefix was not found, so items it breaks above their max level may return more than they are worth. This mod may need an update to match the installed Reforged Potential version.");
			}
			return flag;
		}

		private static MethodBase TargetMethod()
		{
			return RefinementRoll();
		}

		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			return ForgingRefinement.CapBreakRefund(instructions, "Reforged Potential", ForgingRefinement.BreakRefundClampedAmountMethod, 2);
		}
	}

	[HarmonyPatch]
	private static class CraftingRefund
	{
		private static bool Prepare()
		{
			if (Modcheck.IsReforgedPotentialEnabled)
			{
				return RefinementRoll() != null;
			}
			return false;
		}

		private static MethodBase TargetMethod()
		{
			return RefinementRoll();
		}

		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			return Crafting.InsertCraftingRefund(instructions, "Reforged Potential");
		}
	}

	internal const string PluginGUID = "akuichi.ReforgedPotential";

	private const string PluginType = "ReforgedPotential.ReforgedPotential";

	private const string UpgradeChanceField = "UpgradeChance";

	private const string BreakChanceField = "BreakChance";

	private const string RollType = "ReforgedPotential.ReforgedPotential+InventoryGuiPatch";

	private const string RollMethod = "DoCraftingPrefix";

	private static FieldInfo upgrade_chance_field;

	private static FieldInfo break_chance_field;

	private static AccessTools.FieldRef<ConfigEntry<float>, float> config_value;

	private static bool? supported;

	private static ConfigEntry<float> overridden_upgrade;

	private static ConfigEntry<float> overridden_break;

	private static float saved_upgrade;

	private static float saved_break;

	internal static bool Supported
	{
		get
		{
			if (!supported.HasValue)
			{
				supported = Resolve();
			}
			return supported.Value;
		}
	}

	private static bool Resolve()
	{
		if (!Modcheck.IsReforgedPotentialEnabled)
		{
			return false;
		}
		try
		{
			Type type = AccessTools.TypeByName("ReforgedPotential.ReforgedPotential");
			if (type != null)
			{
				upgrade_chance_field = AccessTools.Field(type, "UpgradeChance");
				break_chance_field = AccessTools.Field(type, "BreakChance");
			}
			config_value = AccessTools.FieldRefAccess<ConfigEntry<float>, float>("_typedValue");
		}
		catch (Exception ex)
		{
			Logger.LogDebug("Reforged Potential lookup failed: " + ex.Message);
		}
		int num;
		if (IsFloatEntry(upgrade_chance_field) && IsFloatEntry(break_chance_field))
		{
			num = ((config_value != null) ? 1 : 0);
			if (num != 0)
			{
				Logger.LogInfo("Reforged Potential detected, forging odds replace its Upgrade Chance and Break Chance settings at the Forge of Potential while EnableRefinementBonus is on.");
				return (byte)num != 0;
			}
		}
		else
		{
			num = 0;
		}
		Logger.LogWarning("Reforged Potential is installed but ReforgedPotential.ReforgedPotential does not look the way this mod expects, so its own Upgrade Chance and Break Chance settings decide refinements and forging cannot improve them. This mod may need an update to match the installed Reforged Potential version.");
		return (byte)num != 0;
	}

	private static bool IsFloatEntry(FieldInfo field)
	{
		if (field != null && field.IsStatic)
		{
			return field.FieldType == typeof(ConfigEntry<float>);
		}
		return false;
	}

	private static ConfigEntry<float> Entry(FieldInfo field)
	{
		return field.GetValue(null) as ConfigEntry<float>;
	}

	internal static void OverrideChances(ForgingRefinement.RefineChances chances)
	{
		RestoreChances();
		if (Supported)
		{
			ConfigEntry<float> configEntry = Entry(upgrade_chance_field);
			ConfigEntry<float> configEntry2 = Entry(break_chance_field);
			if (configEntry != null && configEntry2 != null)
			{
				overridden_upgrade = configEntry;
				overridden_break = configEntry2;
				saved_upgrade = config_value(configEntry);
				saved_break = config_value(configEntry2);
				float num = 1f - chances.Success;
				config_value(configEntry) = chances.Success;
				config_value(configEntry2) = ((num > 0f) ? Mathf.Clamp01(chances.Break / num) : 0f);
				Logger.LogDebug($"Reforged Potential odds replaced with forging's: upgrade {config_value(configEntry)}, break on failure {config_value(configEntry2)}.");
			}
		}
	}

	internal static void RestoreChances()
	{
		if (overridden_upgrade != null)
		{
			config_value(overridden_upgrade) = saved_upgrade;
			config_value(overridden_break) = saved_break;
			overridden_upgrade = null;
			overridden_break = null;
		}
	}

	internal static bool TryGetConfiguredChances(ItemDrop.ItemData.SharedData idol, out ForgingRefinement.RefineChances chances)
	{
		chances = default(ForgingRefinement.RefineChances);
		if (!Supported)
		{
			return false;
		}
		ConfigEntry<float> configEntry = Entry(upgrade_chance_field);
		ConfigEntry<float> configEntry2 = Entry(break_chance_field);
		if (configEntry == null || configEntry2 == null)
		{
			return false;
		}
		chances.Success = Mathf.Clamp01(configEntry.Value);
		chances.Break = (1f - chances.Success) * Mathf.Clamp01(configEntry2.Value);
		chances.Refund = Mathf.Clamp01(idol.m_breakReturnIngreientsAmount);
		return true;
	}

	private static MethodBase RefinementRoll()
	{
		Type type = AccessTools.TypeByName("ReforgedPotential.ReforgedPotential+InventoryGuiPatch");
		if (!(type != null))
		{
			return null;
		}
		return AccessTools.Method(type, "DoCraftingPrefix");
	}
}
