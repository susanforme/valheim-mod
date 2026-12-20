using EpicLoot.General;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class CoinHoarder
{
	public const float DefaultLinearGrowth = 1f;

	public const float DefaultLinearCutoff = 1000f;

	public const float DefaultScalar = 6.258f;

	private const string LinearGrowthKey = "LinearGrowth";

	private const string LinearCutoffKey = "LinearCutoff";

	private const string ScalarKey = "Scalar";

	private const float ScalarDivisor = 150f;

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterLiveReadout(MagicEffectType.CoinHoarder, "$mod_epicloot_me_modifydamage_display", (float value) => (!(Player.m_localPlayer == null)) ? new object[1] { GetDamageBonus(value, CoinPurse.GetTotalCoins(Player.m_localPlayer)) * 100f } : null);
	}

	public static float GetDamageBonus(Player player)
	{
		if (player == null || !player.HasActiveMagicEffect(MagicEffectType.CoinHoarder, out var effectValue))
		{
			return 0f;
		}
		return GetDamageBonus(effectValue, CoinPurse.GetTotalCoins(player));
	}

	public static float GetDamageBonus(float effectValue, int coins)
	{
		if (effectValue <= 0f || coins <= 0)
		{
			return 0f;
		}
		bool flag = EffectConfig.Get(MagicEffectType.CoinHoarder, "LinearGrowth", 1f) != 0f;
		float num = Mathf.Max(1f, EffectConfig.Get(MagicEffectType.CoinHoarder, "LinearCutoff", 1000f));
		float scalar = Mathf.Max(0f, EffectConfig.Get(MagicEffectType.CoinHoarder, "Scalar", 6.258f));
		if (flag && (float)coins < num)
		{
			return Curve(effectValue, num, scalar) * (float)coins / num;
		}
		return Curve(effectValue, coins, scalar);
	}

	private static float Curve(float effectValue, float coins, float scalar)
	{
		return Mathf.Max(0f, Mathf.Log10(effectValue * coins) * scalar / 150f);
	}
}
