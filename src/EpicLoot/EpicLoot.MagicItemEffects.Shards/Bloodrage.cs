using System.Collections.Generic;
using EpicLoot.General;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class Bloodrage
{
	public const int DefaultMaxStacks = 5;

	public const float DefaultBuffDuration = 10f;

	private const string MaxStacksKey = "MaxStacks";

	private const string BuffDurationKey = "BuffDuration";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float>
	{
		{ "MaxStacks", 5f },
		{ "BuffDuration", 10f }
	};

	private const string BuffName = "EL_Bloodrage";

	private static readonly int BuffHash = "EL_Bloodrage".GetStableHashCode();

	private static SE_Bloodrage _buffPrototype;

	private static bool _iconMissingLogged;

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.Bloodrage, (float value) => new object[2]
		{
			value,
			(float)GetMaxStacks()
		});
	}

	public static void OnDamageTaken(Character __instance, HitData hit)
	{
		if (hit == null || __instance != Player.m_localPlayer || hit.m_damage.EpicLootGetTotalDamageAgainstPlayer() <= 0f)
		{
			return;
		}
		float totalActiveMagicEffectValue = Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.Bloodrage, 0.01f);
		if (totalActiveMagicEffectValue <= 0f)
		{
			return;
		}
		SE_Bloodrage orCreatePrototype = GetOrCreatePrototype();
		if (!(orCreatePrototype == null))
		{
			int maxStacks = GetMaxStacks();
			float buffDuration = GetBuffDuration();
			SEMan sEMan = Player.m_localPlayer.GetSEMan();
			if (sEMan.GetStatusEffect(BuffHash) is SE_Bloodrage sE_Bloodrage)
			{
				sE_Bloodrage.Stacks = Mathf.Min(sE_Bloodrage.Stacks + 1, maxStacks);
				sE_Bloodrage.DamagePerStack = totalActiveMagicEffectValue;
				sE_Bloodrage.m_ttl = buffDuration;
				sE_Bloodrage.ResetTime();
			}
			else if (sEMan.AddStatusEffect(orCreatePrototype, resetTime: false, 0, 0f, -1) is SE_Bloodrage sE_Bloodrage2)
			{
				sE_Bloodrage2.Stacks = 1;
				sE_Bloodrage2.DamagePerStack = totalActiveMagicEffectValue;
				sE_Bloodrage2.m_ttl = buffDuration;
				sE_Bloodrage2.ResetTime();
			}
		}
	}

	private static int GetMaxStacks()
	{
		return EffectConfig.GetIntAtLeast(MagicEffectType.Bloodrage, "MaxStacks", 5, 1);
	}

	private static float GetBuffDuration()
	{
		return Mathf.Max(0.1f, EffectConfig.Get(MagicEffectType.Bloodrage, "BuffDuration", 10f));
	}

	private static SE_Bloodrage GetOrCreatePrototype()
	{
		if (_buffPrototype != null)
		{
			return _buffPrototype;
		}
		Sprite sprite = EpicAssets.AssetBundle?.LoadAsset<Sprite>("Assets/EpicLoot/Sprites/Shardstones/DarkRed.png");
		if (sprite == null)
		{
			if (!_iconMissingLogged)
			{
				EpicLoot.LogWarning("Bloodrage: could not load the DarkRed shardstone sprite; Bloodrage will not display.");
				_iconMissingLogged = true;
			}
			return null;
		}
		SE_Bloodrage sE_Bloodrage = ScriptableObject.CreateInstance<SE_Bloodrage>();
		sE_Bloodrage.name = "EL_Bloodrage";
		sE_Bloodrage.m_name = "$mod_epicloot_se_bloodrage";
		sE_Bloodrage.m_icon = sprite;
		sE_Bloodrage.m_ttl = GetBuffDuration();
		_buffPrototype = sE_Bloodrage;
		return _buffPrototype;
	}
}
