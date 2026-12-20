using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class TravelLight
{
	[HarmonyPatch(typeof(SEMan), "ApplyStatusEffectSpeedMods")]
	private static class ApplyStatusEffectSpeedMods_Patch
	{
		[UsedImplicitly]
		private static void Postfix(SEMan __instance, ref float speed)
		{
			Player localPlayer = Player.m_localPlayer;
			if (!(__instance.m_character != localPlayer))
			{
				float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.TravelLight, 0.01f);
				if (totalActiveMagicEffectValue > 0f)
				{
					speed *= 1f + totalActiveMagicEffectValue;
				}
			}
		}
	}

	public const float DefaultCarryWeightPerValue = 10f;

	public const float DefaultMinResultingCarryWeight = 50f;

	private const string CarryWeightPerValueKey = "CarryWeightPerValue";

	private const string MinResultingCarryWeightKey = "MinResultingCarryWeight";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float>
	{
		{ "CarryWeightPerValue", 10f },
		{ "MinResultingCarryWeight", 50f }
	};

	private static float GetCarryWeightPerValue()
	{
		return Mathf.Max(0f, EffectConfig.Get(MagicEffectType.TravelLight, "CarryWeightPerValue", 10f));
	}

	private static float GetMinResultingCarryWeight()
	{
		return Mathf.Max(1f, EffectConfig.Get(MagicEffectType.TravelLight, "MinResultingCarryWeight", 50f));
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.TravelLight, (float value) => new object[2]
		{
			value,
			value * GetCarryWeightPerValue()
		});
	}

	public static void ModifyMaxCarryWeight(Player player, ref float limit)
	{
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.TravelLight);
		if (!(totalActiveMagicEffectValue <= 0f))
		{
			limit = Mathf.Max(limit - totalActiveMagicEffectValue * GetCarryWeightPerValue(), GetMinResultingCarryWeight());
		}
	}
}
