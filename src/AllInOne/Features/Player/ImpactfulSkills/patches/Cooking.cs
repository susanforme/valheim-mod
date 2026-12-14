using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using ImpactfulSkills.common;
using Jotunn.Managers;
using UnityEngine;

namespace ImpactfulSkills.patches;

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
			if (ValConfig.EnableCooking.Value && ValConfig.EnableCookingDegradeReduction.Value && Player.m_localPlayer != null)
			{
				float num = ValConfig.CookingBurnReduction.Value * Player.m_localPlayer.GetBonusSkillFactor(Skills.SkillType.Cooking, ValConfig.CookingBonusesPastLevel100);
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
			if (!ValConfig.EnableCooking.Value || !ValConfig.EnableCookingStaminaRegen.Value || player == null)
			{
				return stamina_regen;
			}
			if ((float)ValConfig.CookingStaminaRegenRequiredLevel.Value > player.GetSkillLevel(Skills.SkillType.Cooking))
			{
				return stamina_regen;
			}
			float num = 0f;
			foreach (Player.Food food in player.m_foods)
			{
				num += food.m_item.m_shared.m_foodRegen;
			}
			if (num <= 0f)
			{
				return stamina_regen;
			}
			float num2 = ValConfig.CookingStaminaRegenFactor.Value * player.GetBonusSkillFactor(Skills.SkillType.Cooking, ValConfig.CookingBonusesPastLevel100);
			return stamina_regen + num * num2;
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "DoCrafting")]
	public static class CookingStreakCraftPatch
	{
		[HarmonyPrefix]
		private static void Prefix(InventoryGui __instance)
		{
			CraftInProgress = false;
			PendingCraftFoods = 0;
			if (StreakEnabled())
			{
				Recipe craftRecipe = __instance.m_craftRecipe;
				if (!(craftRecipe == null) && !(craftRecipe.m_craftingStation == null) && craftRecipe.m_craftingStation.m_craftingSkill == Skills.SkillType.Cooking)
				{
					PendingCraftFoods = Mathf.Max(1, (!__instance.m_multiCrafting) ? 1 : __instance.m_multiCraftAmount);
					CraftInProgress = true;
				}
			}
		}

		[HarmonyPostfix]
		private static void Postfix()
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

		[HarmonyPostfix]
		private static void Postfix()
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
			if (skill != Skills.SkillType.Cooking || (!CraftInProgress && !StationCollectInProgress))
			{
				return;
			}
			int num = ((!CraftInProgress) ? 1 : PendingCraftFoods);
			CraftInProgress = false;
			StationCollectInProgress = false;
			if (StreakEnabled() && !(__instance != Player.m_localPlayer))
			{
				float value2 = ValConfig.CookingStreakTimeout.Value;
				if (value2 > 0f && Time.time - LastCookTime > value2)
				{
					ResetStreak();
				}
				long playerID = __instance.GetPlayerID();
				if (playerID != StreakOwner)
				{
					ResetStreak();
					StreakOwner = playerID;
				}
				float value3 = ValConfig.CookingStreakBonusPerFood.Value;
				float value4 = ValConfig.CookingStreakMaxBonus.Value;
				float num2 = value / (float)num;
				float num3 = 0f;
				float num4 = 0f;
				for (int i = 0; i < num; i++)
				{
					CookingStreak++;
					num4 = Mathf.Min((float)(CookingStreak - 1) * value3, value4);
					num3 += num2 * num4;
				}
				LastCookTime = Time.time;
				Logger.LogDebug(string.Format("Cooking streak {0} ({1} food) adds {2} xp to {3}.", new object[4] { CookingStreak, num, num3, value }));
				value += num3;
				ShowStreakBonus(num4);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "EatFood")]
	public static class CookingEatXPPatch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance, ItemDrop.ItemData item, bool __result)
		{
			if (__result && ValConfig.EnableCooking.Value && ValConfig.EnableCookingEatXP.Value && !(__instance != Player.m_localPlayer) && item != null)
			{
				ItemDrop.ItemData.SharedData shared = item.m_shared;
				float num = (shared.m_food + shared.m_foodStamina + shared.m_foodEitr) * ValConfig.CookingEatXPPerFoodStat.Value;
				if (!(num <= 0f))
				{
					Logger.LogDebug($"Eating {shared.m_name} grants {num} cooking xp.");
					__instance.RaiseSkill(Skills.SkillType.Cooking, num);
				}
			}
		}
	}

	private static int CookingStreak = 0;

	private static float LastCookTime = 0f;

	private static long StreakOwner = 0L;

	private static float LastShownBonus = -1f;

	private static bool CraftInProgress = false;

	private static int PendingCraftFoods = 0;

	private static bool StationCollectInProgress = false;

	private static bool StreakEnabled()
	{
		if (ValConfig.EnableCooking.Value && ValConfig.EnableCookingStreak.Value)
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

	private static void ResetStreak()
	{
		CookingStreak = 0;
		LastShownBonus = -1f;
	}

	private static void ShowStreakBonus(float streak_bonus)
	{
		if (ValConfig.CookingStreakShowText.Value && !(streak_bonus <= 0f) && streak_bonus != LastShownBonus && !(Player.m_localPlayer == null) && !(DamageText.instance == null))
		{
			LastShownBonus = streak_bonus;
			string text = Loc.GameText("$cooking_streak");
			Vector3 pos = Player.m_localPlayer.transform.position + Vector3.up;
			DamageText.instance.ShowText(DamageText.TextType.Bonus, pos, text.Replace("{0}", Mathf.RoundToInt(streak_bonus * 100f).ToString()), player: true);
		}
	}
}
