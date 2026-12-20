using System.Collections.Generic;
using EpicLoot.General;
using Jotunn.Managers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class Coinplated
{
	public const float DefaultPoolPercent = 10f;

	private const string PoolPercentKey = "PoolPercent";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float> { { "PoolPercent", 10f } };

	private static GameObject effect = null;

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.Coinplated, (float value) => new object[2]
		{
			value * 0.01f,
			GetPoolPercent()
		});
	}

	public static void ModifyIncoming(Character __instance, HitData hit)
	{
		if (hit == null || __instance != Player.m_localPlayer)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.Coinplated, 0.01f);
		if (totalActiveMagicEffectValue <= 0f)
		{
			return;
		}
		float num = hit.m_damage.EpicLootGetTotalDamageAgainstPlayer();
		if (num <= 0f)
		{
			return;
		}
		List<ItemDrop.ItemData> coinStacks = CoinPurse.GetCoinStacks(localPlayer);
		int totalCoins = CoinPurse.GetTotalCoins(coinStacks);
		if (totalCoins <= 0)
		{
			return;
		}
		float num2 = (float)totalCoins * GetPoolPercent() * 0.01f;
		float num3 = Mathf.Min(num, num2 * totalActiveMagicEffectValue);
		if (num3 <= 0f)
		{
			return;
		}
		int num4 = Mathf.Min(totalCoins, Mathf.CeilToInt(num3 / totalActiveMagicEffectValue));
		if (num4 > 0)
		{
			CoinPurse.Spend(localPlayer, coinStacks, num4);
			hit.m_damage.Modify(1f - num3 / num);
			if (DamageText.instance != null)
			{
				DamageText.instance.ShowText(DamageText.TextType.Blocked, __instance.transform.position, Mathf.RoundToInt(num3), player: true);
			}
			if (effect == null)
			{
				effect = PrefabManager.Instance.GetPrefab("fx_GoblinShieldHit");
			}
			if (effect != null)
			{
				Object.Instantiate(effect, __instance.transform.position, Quaternion.identity);
			}
		}
	}

	private static float GetPoolPercent()
	{
		Dictionary<string, float> effectConfig = MagicItemEffectDefinitions.GetEffectConfig(MagicEffectType.Coinplated);
		if (effectConfig != null && effectConfig.TryGetValue("PoolPercent", out var value))
		{
			return Mathf.Max(0f, value);
		}
		return 10f;
	}
}
