using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace AllInOne.SkillFeatures;

public static class Cooking
{
	[HarmonyPatch(typeof(Player))]
	public static class CookEnjoysFoodLongerPatch
	{
		[HarmonyTranspiler]
		[HarmonyPatch("UpdateFood")]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			CodeMatcher codeMatcher = new CodeMatcher(instructions);
			if (codeMatcher.TryMatchStartForward("Unable to patch Food degrading improvement.", new CodeMatch(OpCodes.Div), new CodeMatch(OpCodes.Call, AccessTools.Method(typeof(Mathf), "Clamp01"))))
			{
				codeMatcher.RemoveInstructions(2).InsertAndAdvance(Transpilers.EmitDelegate<Func<float, float, float>>(ClampFoodWithBonus));
			}
			return codeMatcher.Instructions();
		}

		public static float ClampFoodWithBonus(float food_time_remaining, float food_burn_time)
		{
			if (Settings.Ready && PerkConfig.EnableCooking.Value && PerkConfig.EnableCookingDegradeReduction.Value && Player.m_localPlayer != null)
			{
				float num = PerkConfig.CookingBurnReduction.Value * Player.m_localPlayer.GetBonusSkillFactor(Skills.SkillType.Cooking, PerkConfig.CookingBonusesPastLevel100);
				return Mathf.Clamp01(food_time_remaining / food_burn_time + num);
			}
			return Mathf.Clamp01(food_time_remaining / food_burn_time);
		}
	}

	[HarmonyPatch(typeof(Player), "UpdateStats", new Type[] { typeof(float) })]
	public static class CookingFoodStaminaRegenPatch
	{
		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			CodeMatcher codeMatcher = new CodeMatcher(instructions);
			if (codeMatcher.TryMatchEndForward("Unable to patch Cooking food stamina regen.", new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Player), "m_staminaRegenTimeMultiplier")), new CodeMatch(OpCodes.Mul), new CodeMatch(OpCodes.Add)))
			{
				codeMatcher.Advance(1).InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_0), Transpilers.EmitDelegate<Func<float, Player, float>>(AddFoodStaminaRegen));
			}
			return codeMatcher.Instructions();
		}

		public static float AddFoodStaminaRegen(float stamina_regen, Player player)
		{
			if (!Settings.Ready || !PerkConfig.EnableCooking.Value || !PerkConfig.EnableCookingStaminaRegen.Value || player == null)
			{
				return stamina_regen;
			}
			if (!PerkConfig.LinearRewards.Value && player.GetSkillLevel(Skills.SkillType.Cooking) < PerkConfig.CookingStaminaRegenRequiredLevel.Value)
			{
				return stamina_regen;
			}
			float factor = PerkConfig.CookingStaminaRegenFactor.Value * player.GetBonusSkillFactor(Skills.SkillType.Cooking, PerkConfig.CookingBonusesPastLevel100);
			if (factor == 0f) return stamina_regen;
			float num = 0f;
			foreach (Player.Food food in player.m_foods)
			{
				num += food.m_item.m_shared.m_foodRegen;
			}
			if (num <= 0f)
			{
				return stamina_regen;
			}
			return stamina_regen + num * factor;
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "DoCrafting")]
	public static class CookingStreakCraftPatch
	{
		[HarmonyPrefix]
		private static void Prefix(InventoryGui __instance, bool __runOriginal)
		{
			CraftInProgress = false;
			PendingCraftFoods = 0;
			if (__runOriginal && StreakEnabled())
			{
				Recipe craftRecipe = __instance.m_craftRecipe;
				if (!(craftRecipe == null) && !(craftRecipe.m_craftingStation == null) && craftRecipe.m_craftingStation.m_craftingSkill == Skills.SkillType.Cooking)
				{
					PendingCraftFoods = Mathf.Max(1, (!__instance.m_multiCrafting) ? 1 : __instance.m_multiCraftAmount);
					CraftInProgress = true;
				}
			}
		}

		[HarmonyFinalizer]
		private static void Finalizer()
		{
			CraftInProgress = false;
			PendingCraftFoods = 0;
		}
	}

	[HarmonyPatch(typeof(CookingStation), "OnInteract")]
	public static class CookingStreakStationPatch
	{
		[HarmonyPrefix]
		private static void Prefix(CookingStation __instance)
		{
			StationCollectInProgress = StreakEnabled() && CollectsCookedFood(__instance);
		}

		[HarmonyFinalizer]
		private static void Finalizer()
		{
			StationCollectInProgress = false;
		}
	}

	[HarmonyPatch(typeof(Player), "RaiseSkill")]
	public static class CookingStreakXPPatch
	{
		[HarmonyPrefix]
		private static void Prefix(Player __instance, Skills.SkillType skill, ref float value)
		{
			if (skill != Skills.SkillType.Cooking || !CraftInProgress && !StationCollectInProgress ||
				__instance != Player.m_localPlayer || !StreakEnabled()) return;
			int units = CraftInProgress ? PendingCraftFoods : 1;
			CraftInProgress = StationCollectInProgress = false;
			if (!(value > 0)) return;
			value = Streak.Earn(__instance.GetPlayerID(), Time.time, PerkConfig.CookingStreakTimeout.Value,
				value, units, PerkConfig.CookingStreakBonusPerFood.Value, PerkConfig.CookingStreakMaxBonus.Value);
			ShowStreakBonus(Streak.Bonus);
		}
	}

	[HarmonyPatch(typeof(Player), "EatFood")]
	public static class CookingEatXPPatch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance, ItemDrop.ItemData item, bool __result)
		{
			if (Settings.Ready && __result && PerkConfig.EnableCooking.Value && PerkConfig.EnableCookingEatXP.Value && !(__instance != Player.m_localPlayer) && item != null)
			{
				ItemDrop.ItemData.SharedData shared = item.m_shared;
				float num = (shared.m_food + shared.m_foodStamina + shared.m_foodEitr) * PerkConfig.CookingEatXPPerFoodStat.Value;
				if (!(num <= 0f))
				{
					Logger.LogDebug($"Eating {shared.m_name} grants {num} cooking xp.");
					__instance.RaiseSkill(Skills.SkillType.Cooking, num);
				}
			}
		}
	}

	private static readonly CookingStreak Streak = new();

	private static float LastShownBonus = -1f;

	private static bool CraftInProgress = false;

	private static int PendingCraftFoods = 0;

	private static bool StationCollectInProgress = false;

	private static bool StreakEnabled()
	{
		if (Settings.Ready && PerkConfig.EnableCooking.Value && PerkConfig.EnableCookingStreak.Value)
		{
			return Player.m_localPlayer != null;
		}
		return false;
	}

	private static bool CollectsCookedFood(CookingStation station)
	{
		if (station.m_slots == null)
		{
			return false;
		}
		for (int i = 0; i < station.m_slots.Length; i++)
		{
			station.GetSlot(i, out var itemName, out var _, out var _, out var _);
			if (!(itemName == "") && station.IsItemDone(itemName))
			{
				if (!(station.m_overCookedItem == null))
				{
					return itemName != station.m_overCookedItem.name;
				}
				return true;
			}
		}
		return false;
	}

	internal static void ResetSession()
	{
		Streak.Reset();
		CraftInProgress = StationCollectInProgress = false;
		PendingCraftFoods = 0;
		LastShownBonus = -1f;
	}

	private static void ShowStreakBonus(float streak_bonus)
	{
		if (PerkConfig.CookingStreakShowText.Value && !(streak_bonus <= 0f) && streak_bonus != LastShownBonus && !(Player.m_localPlayer == null) && !(DamageText.instance == null))
		{
			LastShownBonus = streak_bonus;
			string text = Loc.GameText("$cooking_streak");
			Vector3 pos = Player.m_localPlayer.transform.position + Vector3.up;
			DamageText.instance.ShowText(DamageText.TextType.Bonus, pos, text.Replace("{0}", Mathf.RoundToInt(streak_bonus * 100f).ToString()), player: true);
		}
	}
}
