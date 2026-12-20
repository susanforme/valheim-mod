using System;
using System.Collections.Generic;
using System.Linq;
using EpicLoot.MagicItemEffects;
using UnityEngine;

namespace EpicLoot.Compendium;

public static class VitalsTextSection
{
	private delegate void StatusRegen(StatusEffect effect, ref float multiplier);

	private delegate void ManagerRegen(SEMan manager, ref float multiplier);

	private static readonly string[] HealthPoolExtras = new string[4]
	{
		MagicEffectType.PercentHealth,
		MagicEffectType.BulkUp,
		MagicEffectType.BloodDrinker,
		MagicEffectType.ConvertHealthToEitr
	};

	private static readonly string[] StaminaPoolExtras = new string[4]
	{
		MagicEffectType.PercentStamina,
		MagicEffectType.GainMaxStaminaBasedOnPlayerMaxHealth,
		MagicEffectType.StaminaIncreaseForMovementPenalty,
		MagicEffectType.EveryXPointsOfEitrIncreasesStamina
	};

	private static readonly string[] EitrPoolExtras = new string[6]
	{
		MagicEffectType.PercentEitr,
		MagicEffectType.ConvertHealthToEitr,
		MagicEffectType.DeepWell,
		MagicEffectType.HeartyEitr,
		MagicEffectType.EnergeticEitr,
		MagicEffectType.DartingThoughts
	};

	private static readonly string[] HealthRegenExtras = new string[5]
	{
		MagicEffectType.ModifyHealthRegenLowHealth,
		MagicEffectType.DayHealthRegen,
		MagicEffectType.RestingHealthRegen,
		MagicEffectType.BloodMagicLevelIncreasesHealthRegen,
		MagicEffectType.BulkUp
	};

	private static readonly string[] StaminaRegenExtras = new string[4]
	{
		MagicEffectType.ModifyStaminaRegenLowHealth,
		MagicEffectType.DayStaminaRegen,
		MagicEffectType.NightStaminaRegenIncrease,
		MagicEffectType.StaminaRegenBonusFromPlayerWeight
	};

	private static readonly string[] EitrRegenExtras = new string[3]
	{
		MagicEffectType.ModifyEitrRegenLowHealth,
		MagicEffectType.DartingThoughts,
		MagicEffectType.DeepWell
	};

	private static readonly string[] CarryWeightExtras = new string[4]
	{
		MagicEffectType.NightCarryWeight,
		MagicEffectType.GainMaxCarryWeightFromRested,
		MagicEffectType.CarryWeightForMovementPenalty,
		MagicEffectType.TravelLight
	};

	private static readonly string[] MovementExtras = new string[2]
	{
		MagicEffectType.RemoveSpeedPenalty,
		MagicEffectType.ModifyMovementSpeedLowHealth
	};

	public static void Build(MagicPages instance)
	{
		Player localPlayer = Player.m_localPlayer;
		if ((bool)localPlayer)
		{
			instance.MagicPagesTextArea.Add($"<size={24}>$mod_epicloot_vitals</size>");
			MagicTextTable magicTextTable = CompendiumFormat.AddStatTable(instance);
			AddPools(localPlayer, magicTextTable);
			AddHealthRegen(localPlayer, magicTextTable);
			AddRegenMultiplier(localPlayer, magicTextTable, "$mod_epicloot_vitals_staminaregen", MagicEffectType.ModifyStaminaRegen, StaminaRegenExtras, delegate(StatusEffect effect, ref float m)
			{
				effect.ModifyStaminaRegen(ref m);
			}, delegate(SEMan manager, ref float m)
			{
				manager.ModifyStaminaRegen(ref m);
			});
			AddRegenMultiplier(localPlayer, magicTextTable, "$mod_epicloot_vitals_eitrregen", MagicEffectType.ModifyEitrRegen, EitrRegenExtras, delegate(StatusEffect effect, ref float m)
			{
				effect.ModifyEitrRegen(ref m);
			}, delegate(SEMan manager, ref float m)
			{
				manager.ModifyEitrRegen(ref m);
			}, (ItemDrop.ItemData item) => item.m_shared.m_eitrRegenModifier);
			AddCarryWeight(localPlayer, magicTextTable);
			AddMovement(localPlayer, magicTextTable);
			magicTextTable.Finish();
		}
	}

	private static void AddPools(Player player, MagicTextTable table)
	{
		List<Player.Food> foods = player.GetFoods();
		float baseValue = player.m_baseHP + foods.Sum((Player.Food x) => x.m_health);
		float baseValue2 = player.m_baseStamina + foods.Sum((Player.Food x) => x.m_stamina);
		float baseValue3 = foods.Sum((Player.Food x) => x.m_eitr);
		player.GetTotalFoodValue(out float hp, out float stamina, out float eitr);
		AddPoolRow(player, table, "$mod_epicloot_vitals_health", player.m_baseHP, foods, (Player.Food x) => x.m_health, baseValue, hp, MagicEffectType.IncreaseHealth, HealthPoolExtras);
		AddPoolRow(player, table, "$mod_epicloot_vitals_stamina", player.m_baseStamina, foods, (Player.Food x) => x.m_stamina, baseValue2, stamina, MagicEffectType.IncreaseStamina, StaminaPoolExtras);
		AddPoolRow(player, table, "$mod_epicloot_vitals_eitr", 0f, foods, (Player.Food x) => x.m_eitr, baseValue3, eitr, MagicEffectType.IncreaseEitr, EitrPoolExtras);
	}

	private static void AddPoolRow(Player player, MagicTextTable table, string name, float characterBase, List<Player.Food> foods, Func<Player.Food, float> foodValue, float baseValue, float total, string flatEffect, string[] extras)
	{
		List<string> list = new List<string>();
		if (characterBase > 0f)
		{
			list.Add(CompendiumFormat.Grey("$mod_epicloot_vitals_basevalue " + CompendiumFormat.Signed(characterBase)));
		}
		foreach (Player.Food food in foods)
		{
			float num = foodValue(food);
			if (num >= 0.5f)
			{
				list.Add(CompendiumFormat.Grey(food.m_item.m_shared.m_name + " " + CompendiumFormat.Signed(num)));
			}
		}
		float remainder = total - baseValue - player.GetTotalActiveMagicEffectValue(flatEffect);
		AddMagicDetail(player, list, new string[1] { flatEffect }, extras, remainder, 0.5f, (float x) => CompendiumFormat.Signed(x));
		CompendiumFormat.AddRow(table, name, CompendiumFormat.Whole(baseValue), total - baseValue, CompendiumFormat.Whole(total), list, (float x) => CompendiumFormat.Signed(x));
	}

	private static void AddHealthRegen(Player player, MagicTextTable table)
	{
		List<Player.Food> foods = player.GetFoods();
		float num = foods.Sum((Player.Food x) => x.m_item.m_shared.m_foodRegen);
		List<string> list = new List<string>();
		foreach (Player.Food item in foods)
		{
			if (item.m_item.m_shared.m_foodRegen > 0f)
			{
				list.Add(CompendiumFormat.Grey(item.m_item.m_shared.m_name + " " + PerTick(item.m_item.m_shared.m_foodRegen)));
			}
		}
		float num2 = AddStatusLines(player, list, delegate(StatusEffect effect, ref float m)
		{
			effect.ModifyHealthRegen(ref m);
		});
		float regenMultiplier = 1f;
		player.GetSEMan().ModifyHealthRegen(ref regenMultiplier);
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.AddHealthRegen);
		float num3 = num * num2;
		float num4 = ((num > 0f) ? ((num + totalActiveMagicEffectValue) * regenMultiplier) : 0f);
		float remainder = regenMultiplier - num2 - ModifyPlayerRegen.GetModifyRegenValue(player, MagicEffectType.ModifyHealthRegen);
		AddMagicDetail(player, list, new string[2]
		{
			MagicEffectType.AddHealthRegen,
			MagicEffectType.ModifyHealthRegen
		}, HealthRegenExtras, remainder, 0.005f, CompendiumFormat.SignedPercent);
		CompendiumFormat.AddRow(table, "$mod_epicloot_vitals_healthregen", PerTick(num3), num4 - num3, PerTick(num4), list, (float x) => CompendiumFormat.Signed(x, "0.#"));
	}

	private static void AddRegenMultiplier(Player player, MagicTextTable table, string name, string effectType, string[] extras, StatusRegen statusRegen, ManagerRegen managerRegen, Func<ItemDrop.ItemData, float> gearRegen = null)
	{
		List<string> detail = new List<string>();
		float num = AddStatusLines(player, detail, statusRegen);
		float multiplier = 1f;
		managerRegen(player.GetSEMan(), ref multiplier);
		float remainder = multiplier - num - ModifyPlayerRegen.GetModifyRegenValue(player, effectType);
		if (gearRegen != null)
		{
			float num2 = AddGearLines(player, detail, gearRegen);
			num += num2;
			multiplier += num2;
		}
		AddMagicDetail(player, detail, new string[1] { effectType }, extras, remainder, 0.005f, CompendiumFormat.SignedPercent);
		CompendiumFormat.AddRow(table, name, CompendiumFormat.Percent(num), multiplier - num, CompendiumFormat.Percent(multiplier), detail, CompendiumFormat.SignedPercent);
	}

	private static float AddStatusLines(Player player, List<string> detail, StatusRegen statusRegen)
	{
		float num = 1f;
		foreach (StatusEffect statusEffect in player.GetSEMan().GetStatusEffects())
		{
			float multiplier = 1f;
			statusRegen(statusEffect, ref multiplier);
			num += multiplier - 1f;
			if (!Mathf.Approximately(multiplier, 1f))
			{
				detail.Add(CompendiumFormat.Grey(statusEffect.m_name + " " + CompendiumFormat.SignedPercent(multiplier - 1f)));
			}
		}
		return num;
	}

	private static float AddGearLines(Player player, List<string> detail, Func<ItemDrop.ItemData, float> gearRegen)
	{
		float num = 0f;
		ItemDrop.ItemData[] array = new ItemDrop.ItemData[7]
		{
			((Humanoid)player).m_chestItem,
			((Humanoid)player).m_legItem,
			((Humanoid)player).m_helmetItem,
			((Humanoid)player).m_shoulderItem,
			((Humanoid)player).m_leftItem,
			((Humanoid)player).m_rightItem,
			((Humanoid)player).m_utilityItem
		};
		foreach (ItemDrop.ItemData itemData in array)
		{
			float num2 = ((itemData != null) ? gearRegen(itemData) : 0f);
			if (!Mathf.Approximately(num2, 0f))
			{
				num += num2;
				detail.Add(CompendiumFormat.Grey(itemData.m_shared.m_name + " " + CompendiumFormat.SignedPercent(num2)));
			}
		}
		return num;
	}

	private static void AddCarryWeight(Player player, MagicTextTable table)
	{
		float maxCarryWeight = player.m_maxCarryWeight;
		float limit = maxCarryWeight;
		List<string> list = new List<string> { CompendiumFormat.Grey("$mod_epicloot_vitals_basevalue " + CompendiumFormat.Whole(maxCarryWeight)) };
		foreach (StatusEffect statusEffect in player.GetSEMan().GetStatusEffects())
		{
			float num = limit;
			statusEffect.ModifyMaxCarryWeight(maxCarryWeight, ref limit);
			if (!Mathf.Approximately(num, limit))
			{
				list.Add(CompendiumFormat.Grey(statusEffect.m_name + " " + CompendiumFormat.Signed(limit - num)));
			}
		}
		float maxCarryWeight2 = player.GetMaxCarryWeight();
		float remainder = maxCarryWeight2 - limit - player.GetTotalActiveMagicEffectValue(MagicEffectType.AddCarryWeight);
		AddMagicDetail(player, list, new string[1] { MagicEffectType.AddCarryWeight }, CarryWeightExtras, remainder, 0.5f, (float x) => CompendiumFormat.Signed(x));
		CompendiumFormat.AddRow(table, "$mod_epicloot_vitals_carryweight", CompendiumFormat.Whole(limit), maxCarryWeight2 - limit, CompendiumFormat.Whole(maxCarryWeight2), list, (float x) => CompendiumFormat.Signed(x));
	}

	private static void AddMovement(Player player, MagicTextTable table)
	{
		float num = 0f;
		List<string> list = new List<string>();
		foreach (ItemDrop.ItemData equippedItem in player.GetInventory().GetEquippedItems())
		{
			float movementModifier = equippedItem.m_shared.m_movementModifier;
			if (!Mathf.Approximately(movementModifier, 0f))
			{
				num += movementModifier;
				list.Add(CompendiumFormat.Grey(equippedItem.m_shared.m_name + " " + CompendiumFormat.SignedPercent(movementModifier)));
			}
		}
		float equipmentMovementModifier = player.GetEquipmentMovementModifier();
		float remainder = equipmentMovementModifier - num - player.GetTotalActiveMagicEffectValue(MagicEffectType.ModifyMovementSpeed, 0.01f);
		AddMagicDetail(player, list, new string[1] { MagicEffectType.ModifyMovementSpeed }, MovementExtras, remainder, 0.005f, CompendiumFormat.SignedPercent);
		CompendiumFormat.AddRow(table, "$mod_epicloot_vitals_movement", CompendiumFormat.SignedPercent(num), equipmentMovementModifier - num, CompendiumFormat.SignedPercent(equipmentMovementModifier), list, CompendiumFormat.SignedPercent);
	}

	private static void AddMagicDetail(Player player, List<string> detail, string[] primaryEffects, string[] extras, float remainder, float threshold, Func<float, string> formatOther)
	{
		string[] array = primaryEffects;
		foreach (string effectType in array)
		{
			detail.AddRange(StatSourceLines.GetMagicSources(player, effectType));
		}
		int count = detail.Count;
		array = extras;
		foreach (string effectType2 in array)
		{
			detail.AddRange(StatSourceLines.GetMagicSources(player, effectType2));
		}
		if (detail.Count == count && Mathf.Abs(remainder) >= threshold)
		{
			detail.Add(CompendiumFormat.Grey("$mod_epicloot_vitals_other " + formatOther(remainder)));
		}
	}

	private static string PerTick(float value)
	{
		return string.Format(Localization.instance.Localize("$mod_epicloot_vitals_pertick"), value.ToString("0.#"));
	}
}
