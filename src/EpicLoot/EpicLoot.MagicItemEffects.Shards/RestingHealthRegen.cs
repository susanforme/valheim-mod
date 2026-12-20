using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;

namespace EpicLoot.MagicItemEffects.Shards;

public static class RestingHealthRegen
{
	public const float DefaultWhileResting = 1f;

	public const float DefaultWhileRested = 0f;

	private const string WhileRestingKey = "WhileResting";

	private const string WhileRestedKey = "WhileRested";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float>
	{
		{ "WhileResting", 1f },
		{ "WhileRested", 0f }
	};

	public static void Apply(SEMan seman, ref float regenMultiplier)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(seman.m_character != localPlayer))
		{
			float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.RestingHealthRegen, 0.01f);
			if (totalActiveMagicEffectValue != 0f && (IsActive(seman, "WhileResting", 1f, SEMan.s_statusEffectResting) || IsActive(seman, "WhileRested", 0f, SEMan.s_statusEffectRested)))
			{
				regenMultiplier += totalActiveMagicEffectValue;
			}
		}
	}

	private static bool IsActive(SEMan seman, string key, float fallback, int statusEffect)
	{
		if (EffectConfig.Get(MagicEffectType.RestingHealthRegen, key, fallback) > 0f)
		{
			return seman.HaveStatusEffect(statusEffect);
		}
		return false;
	}

	public static void RefreshDisplayText()
	{
		if (MagicItemEffectDefinitions.AllDefinitions.TryGetValue(MagicEffectType.RestingHealthRegen, out var value) && value?.Config != null)
		{
			Dictionary<string, float> config = value.Config;
			string text = MagicEffectType.RestingHealthRegen.ToLowerInvariant();
			if (config.TryGetValue("WhileRested", out var value2) && value2 > 0f)
			{
				text += ((config.TryGetValue("WhileResting", out var value3) && value3 > 0f) ? "_restingorrested" : "_rested");
			}
			value.DisplayText = "$mod_epicloot_me_" + text + "_display";
			value.Description = "$mod_epicloot_me_" + text + "_desc";
		}
	}
}
