using System.Collections.Generic;
using EpicLoot.General;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class Mercenary
{
	public const float DefaultBaseDamage = 5f;

	public const float DefaultFlatCoinCost = 10f;

	public const float DefaultCoinPercent = 5f;

	public const float DefaultSoftCap = 30f;

	public const float DefaultSoftCapScale = 70f;

	private const string BaseDamageKey = "BaseDamage";

	private const string FlatCoinCostKey = "FlatCoinCost";

	private const string CoinPercentKey = "CoinPercent";

	private const string SoftCapKey = "SoftCap";

	private const string SoftCapScaleKey = "SoftCapScale";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float>
	{
		{ "BaseDamage", 5f },
		{ "FlatCoinCost", 10f },
		{ "CoinPercent", 5f },
		{ "SoftCap", 30f },
		{ "SoftCapScale", 70f }
	};

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.Mercenary, (float value) =>
		{
			Dictionary<string, float> effectConfig = MagicItemEffectDefinitions.GetEffectConfig(MagicEffectType.Mercenary);
			float configValue = GetConfigValue(effectConfig, "SoftCap", 30f);
			float configValue2 = GetConfigValue(effectConfig, "SoftCapScale", 70f);
			return new object[6]
			{
				value * 0.1f,
				GetConfigValue(effectConfig, "FlatCoinCost", 10f),
				GetConfigValue(effectConfig, "CoinPercent", 5f),
				GetConfigValue(effectConfig, "BaseDamage", 5f),
				configValue,
				configValue + configValue2
			};
		});
	}

	public static void ModifyOutgoingHit(HitData hit, Character attacker)
	{
		if (!(attacker is Player player) || player != Player.m_localPlayer)
		{
			return;
		}
		MagicItem magicItem = MagicEffectsHelper.GetActiveWeapon(player)?.GetMagicItem();
		if (magicItem == null || !magicItem.HasEffect(MagicEffectType.Mercenary, checkHealthCritical: false, includeSocketed: true))
		{
			return;
		}
		float totalEffectValue = magicItem.GetTotalEffectValue(MagicEffectType.Mercenary, 0.01f);
		if (totalEffectValue <= 0f)
		{
			return;
		}
		Dictionary<string, float> effectConfig = MagicItemEffectDefinitions.GetEffectConfig(MagicEffectType.Mercenary);
		float configValue = GetConfigValue(effectConfig, "FlatCoinCost", 10f);
		float configValue2 = GetConfigValue(effectConfig, "CoinPercent", 5f);
		List<ItemDrop.ItemData> coinStacks = CoinPurse.GetCoinStacks(player);
		int totalCoins = CoinPurse.GetTotalCoins(coinStacks);
		int num = Mathf.RoundToInt(configValue + (float)totalCoins * configValue2 * 0.01f);
		if (num > 0 && totalCoins >= num)
		{
			float num2 = ApplySoftCap(GetConfigValue(effectConfig, "BaseDamage", 5f) + (float)num * totalEffectValue * 0.01f, GetConfigValue(effectConfig, "SoftCap", 30f), GetConfigValue(effectConfig, "SoftCapScale", 70f));
			if (!(num2 <= 0f))
			{
				CoinPurse.Spend(player, coinStacks, num);
				hit.m_damage.Modify(1f + num2 * 0.01f);
			}
		}
	}

	private static float ApplySoftCap(float raw, float softCap, float scale)
	{
		if (scale <= 0f)
		{
			return Mathf.Min(raw, softCap);
		}
		if (raw <= softCap)
		{
			return raw;
		}
		return softCap + scale * (1f - Mathf.Exp((0f - (raw - softCap)) / scale));
	}

	private static float GetConfigValue(Dictionary<string, float> config, string key, float fallback)
	{
		if (config == null || !config.TryGetValue(key, out var value))
		{
			return fallback;
		}
		return value;
	}
}
