using System;
using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public class BurdenedBlock
{
	public const float DefaultWeightThreshold = 300f;

	public const float DefaultWeightPerBonus = 50f;

	private const string WeightThresholdKey = "WeightThreshold";

	private const string WeightPerBonusKey = "WeightPerBonus";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float>
	{
		{ "WeightThreshold", 300f },
		{ "WeightPerBonus", 50f }
	};

	private static float GetWeightThreshold()
	{
		return Mathf.Max(0f, EffectConfig.Get(MagicEffectType.BurdenedBlock, "WeightThreshold", 300f));
	}

	private static float GetWeightPerBonus()
	{
		return Mathf.Max(1f, EffectConfig.Get(MagicEffectType.BurdenedBlock, "WeightPerBonus", 50f));
	}

	public static void Apply(ItemDrop.ItemData __instance, ref float baseBlock)
	{
		Player playerWithEquippedItem = PlayerExtensions.GetPlayerWithEquippedItem(__instance);
		if (!(playerWithEquippedItem == null))
		{
			float totalActiveMagicEffectValue = playerWithEquippedItem.GetTotalActiveMagicEffectValue(MagicEffectType.BurdenedBlock);
			if (!(totalActiveMagicEffectValue <= 0f))
			{
				float totalWeight = playerWithEquippedItem.GetInventory().GetTotalWeight();
				float num = Math.Max(0, (int)((totalWeight - GetWeightThreshold()) / GetWeightPerBonus()));
				baseBlock += num * totalActiveMagicEffectValue;
			}
		}
	}
}
