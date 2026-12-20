using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class AdrenalineIncreasesHealthRegen
{
	public const float DefaultSecondsPerPercent = 0.5f;

	private const string SecondsPerPercentKey = "SecondsPerPercent";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float> { { "SecondsPerPercent", 0.5f } };

	private const string BuffName = "EL_AdrenalineSurge";

	private static readonly int BuffHash = "EL_AdrenalineSurge".GetStableHashCode();

	private static SE_AdrenalineSurge _buffPrototype;

	private static bool _iconMissingLogged;

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.AdrenalineIncreasesHealthRegen, (float value) => new object[2]
		{
			value,
			value * GetSecondsPerPercent()
		});
	}

	public static void OnAdrenalineActivated(Player player)
	{
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.AdrenalineIncreasesHealthRegen);
		if (totalActiveMagicEffectValue <= 0f)
		{
			return;
		}
		float regenBonus = totalActiveMagicEffectValue * 0.01f;
		float ttl = totalActiveMagicEffectValue * GetSecondsPerPercent();
		SEMan sEMan = player.GetSEMan();
		if (sEMan.GetStatusEffect(BuffHash) is SE_AdrenalineSurge sE_AdrenalineSurge)
		{
			sE_AdrenalineSurge.RegenBonus = regenBonus;
			sE_AdrenalineSurge.m_ttl = ttl;
			sE_AdrenalineSurge.ResetTime();
			return;
		}
		SE_AdrenalineSurge orCreatePrototype = GetOrCreatePrototype();
		if (!(orCreatePrototype == null) && sEMan.AddStatusEffect(orCreatePrototype, resetTime: false, 0, 0f, -1) is SE_AdrenalineSurge sE_AdrenalineSurge2)
		{
			sE_AdrenalineSurge2.RegenBonus = regenBonus;
			sE_AdrenalineSurge2.m_ttl = ttl;
			sE_AdrenalineSurge2.ResetTime();
		}
	}

	private static float GetSecondsPerPercent()
	{
		return Mathf.Max(0.001f, EffectConfig.Get(MagicEffectType.AdrenalineIncreasesHealthRegen, "SecondsPerPercent", 0.5f));
	}

	private static SE_AdrenalineSurge GetOrCreatePrototype()
	{
		if (_buffPrototype != null)
		{
			return _buffPrototype;
		}
		Sprite sprite = EpicAssets.AssetBundle?.LoadAsset<Sprite>("Assets/EpicLoot/Sprites/Shardstones/LightGreen.png");
		if (sprite == null)
		{
			if (!_iconMissingLogged)
			{
				EpicLoot.LogWarning("AdrenalineIncreasesHealthRegen: could not load the LightGreen shardstone sprite; Adrenaline Surge will not display.");
				_iconMissingLogged = true;
			}
			return null;
		}
		SE_AdrenalineSurge sE_AdrenalineSurge = ScriptableObject.CreateInstance<SE_AdrenalineSurge>();
		sE_AdrenalineSurge.name = "EL_AdrenalineSurge";
		sE_AdrenalineSurge.m_name = "$mod_epicloot_se_adrenalinesurge";
		sE_AdrenalineSurge.m_icon = sprite;
		_buffPrototype = sE_AdrenalineSurge;
		return _buffPrototype;
	}
}
