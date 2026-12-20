using System.Collections.Generic;
using EpicLoot.General;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class Wager
{
	public const float DefaultDamagePerCoin = 0.5f;

	private const string DamagePerCoinKey = "DamagePerCoin";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float> { { "DamagePerCoin", 0.5f } };

	private static HitData stakedHit;

	private static int stakedCoins;

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.Wager, (float value) => new object[2]
		{
			value,
			value * GetDamagePerCoin()
		});
	}

	public static void ModifyOutgoingHit(Character __instance, HitData hit, Character attacker)
	{
		stakedHit = null;
		stakedCoins = 0;
		if (hit == null || !(attacker is Player player) || player != Player.m_localPlayer || __instance == null || __instance == player || __instance.IsTamed())
		{
			return;
		}
		int num = Mathf.RoundToInt(player.GetTotalActiveMagicEffectValue(MagicEffectType.Wager));
		if (num <= 0)
		{
			return;
		}
		float num2 = hit.m_damage.EpicLootGetTotalDamage();
		if (num2 <= 0f)
		{
			return;
		}
		List<ItemDrop.ItemData> coinStacks = CoinPurse.GetCoinStacks(player);
		if (CoinPurse.GetTotalCoins(coinStacks) >= num)
		{
			float num3 = (float)num * GetDamagePerCoin();
			if (!(num3 <= 0f))
			{
				CoinPurse.Spend(player, coinStacks, num);
				hit.m_damage.Modify((num2 + num3) / num2);
				stakedHit = hit;
				stakedCoins = num;
			}
		}
	}

	public static void OnDamageDealt(Character __instance, HitData hit)
	{
		HitData hitData = stakedHit;
		int num = stakedCoins;
		stakedHit = null;
		stakedCoins = 0;
		if (num > 0 && hitData != null && hitData == hit && !(__instance == null) && MagicEffectsHelper.IsLethalHit(__instance, hit))
		{
			CoinPurse.Refund(Player.m_localPlayer, num);
		}
	}

	private static float GetDamagePerCoin()
	{
		Dictionary<string, float> effectConfig = MagicItemEffectDefinitions.GetEffectConfig(MagicEffectType.Wager);
		if (effectConfig != null && effectConfig.TryGetValue("DamagePerCoin", out var value))
		{
			return Mathf.Max(0f, value);
		}
		return 0.5f;
	}
}
