using System;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

public static class PlantingStamina
{
	[HarmonyPatch(typeof(Player), "GetBuildStamina")]
	public static class FarmingReducesPlantingCost
	{
		private static void Postfix(Player __instance, ref float __result)
		{
			if (AllInOne.Settings.Ready && __result > 0f && PlacementIsFarming(__instance))
			{
				float num = Reduction();
				if (!(num <= 0.5f))
				{
					float skillFactor = __instance.GetSkillFactor(Skills.SkillType.Farming);
					float fullCost = __result / (1f - 0.5f * skillFactor);
					__result = WithFarmingReduction(fullCost, __result, skillFactor, num);
				}
			}
		}
	}

	private const float VanillaReduction = 0.5f;

	private static readonly Func<Player, float> BuildStaminaOf = BindBuildStamina();

	private static Func<Player, float> BindBuildStamina()
	{
		try
		{
			return AccessTools.MethodDelegate<Func<Player, float>>(AccessTools.Method(typeof(Player), "GetBuildStamina"));
		}
		catch (Exception ex)
		{
			Logger.LogWarning("Unable to bind Player.GetBuildStamina, planting stamina costs will be estimated instead: " + ex.Message);
			return null;
		}
	}

	internal static bool PlacementIsFarming(Player player)
	{
		if (player == null)
		{
			return false;
		}
		PieceTable buildTool = player.GetBuildTool();
		if (buildTool != null)
		{
			return buildTool.m_skill == Skills.SkillType.Farming;
		}
		return false;
	}

	private static float Reduction()
	{
		return Mathf.Clamp(PerkConfig.PlantingCostStaminaReduction.Value, 0.5f, 1f);
	}

	internal static float PerPlantCost(Player player)
	{
		if (player == null)
		{
			return 0f;
		}
		if (BuildStaminaOf != null)
		{
			return Mathf.Max(0f, BuildStaminaOf(player));
		}
		ItemDrop.ItemData rightItem = player.GetRightItem();
		if (rightItem == null)
		{
			return 0f;
		}
		float staminaUse = rightItem.m_shared.m_attack.m_attackStamina * (1f + player.GetEquipmentHomeItemModifier());
		player.GetSEMan().ModifyHomeItemStaminaUsage(staminaUse, ref staminaUse);
		float skillFactor = player.GetSkillFactor(Skills.SkillType.Farming);
		return WithFarmingReduction(staminaUse, staminaUse * (1f - 0.5f * skillFactor), skillFactor, Reduction());
	}

	private static float WithFarmingReduction(float fullCost, float vanillaCost, float skillFactor, float reduction)
	{
		return Mathf.Max(0f, Mathf.Min(vanillaCost, fullCost * (1f - reduction * SkillCaps.BonusFactor(skillFactor, PerkConfig.FarmingBonusesPastLevel100))));
	}
}
