using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class PerfectDodgeGivesSpeed
{
	public const float DefaultBuffDuration = 1f;

	private const string BuffDurationKey = "BuffDuration";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float> { { "BuffDuration", 1f } };

	private const string BuffName = "EL_DodgeAgility";

	private static readonly int BuffHash = "EL_DodgeAgility".GetStableHashCode();

	private static SE_DodgeAgility _buffPrototype;

	private static bool _iconMissingLogged;

	private static float GetBuffDuration()
	{
		return Mathf.Max(0.1f, EffectConfig.Get(MagicEffectType.PerfectDodgeGivesSpeed, "BuffDuration", 1f));
	}

	public static void OnPerfectDodge(Player player)
	{
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.PerfectDodgeGivesSpeed, 0.01f);
		if (totalActiveMagicEffectValue <= 0f)
		{
			return;
		}
		SE_DodgeAgility orCreatePrototype = GetOrCreatePrototype();
		if (!(orCreatePrototype == null))
		{
			SEMan sEMan = player.GetSEMan();
			float buffDuration = GetBuffDuration();
			if (sEMan.GetStatusEffect(BuffHash) is SE_DodgeAgility sE_DodgeAgility)
			{
				sE_DodgeAgility.SpeedBonus = totalActiveMagicEffectValue;
				sE_DodgeAgility.m_ttl = buffDuration;
				sE_DodgeAgility.ResetTime();
			}
			else if (sEMan.AddStatusEffect(orCreatePrototype, resetTime: false, 0, 0f, -1) is SE_DodgeAgility sE_DodgeAgility2)
			{
				sE_DodgeAgility2.SpeedBonus = totalActiveMagicEffectValue;
				sE_DodgeAgility2.m_ttl = buffDuration;
				sE_DodgeAgility2.ResetTime();
			}
		}
	}

	private static SE_DodgeAgility GetOrCreatePrototype()
	{
		if (_buffPrototype != null)
		{
			return _buffPrototype;
		}
		Sprite sprite = EpicAssets.AssetBundle?.LoadAsset<Sprite>("Assets/EpicLoot/Sprites/Shardstones/Pink.png");
		if (sprite == null)
		{
			if (!_iconMissingLogged)
			{
				EpicLoot.LogWarning("PerfectDodgeGivesSpeed: could not load the Pink shardstone sprite; Dodge Agility will not display.");
				_iconMissingLogged = true;
			}
			return null;
		}
		SE_DodgeAgility sE_DodgeAgility = ScriptableObject.CreateInstance<SE_DodgeAgility>();
		sE_DodgeAgility.name = "EL_DodgeAgility";
		sE_DodgeAgility.m_name = "$mod_epicloot_se_dodgeagility";
		sE_DodgeAgility.m_icon = sprite;
		sE_DodgeAgility.m_ttl = GetBuffDuration();
		_buffPrototype = sE_DodgeAgility;
		return _buffPrototype;
	}
}
