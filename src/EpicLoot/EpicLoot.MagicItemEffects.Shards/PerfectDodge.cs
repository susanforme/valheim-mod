using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class PerfectDodge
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

	private const string BuffName = "EL_DodgeMomentum";

	private static readonly int BuffHash = "EL_DodgeMomentum".GetStableHashCode();

	private static SE_DodgeMomentum _buffPrototype;

	private static bool _iconMissingLogged;

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.PerfectDodge, (float value) => new object[2]
		{
			value,
			(float)GetMaxStacks()
		});
	}

	public static void OnPerfectDodge(Player player)
	{
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.PerfectDodge, 0.01f);
		if (totalActiveMagicEffectValue <= 0f)
		{
			return;
		}
		SE_DodgeMomentum orCreatePrototype = GetOrCreatePrototype();
		if (!(orCreatePrototype == null))
		{
			int maxStacks = GetMaxStacks();
			float buffDuration = GetBuffDuration();
			SEMan sEMan = player.GetSEMan();
			if (sEMan.GetStatusEffect(BuffHash) is SE_DodgeMomentum sE_DodgeMomentum)
			{
				sE_DodgeMomentum.Stacks = Mathf.Min(sE_DodgeMomentum.Stacks + 1, maxStacks);
				sE_DodgeMomentum.RegenPerStack = totalActiveMagicEffectValue;
				sE_DodgeMomentum.m_ttl = buffDuration;
				sE_DodgeMomentum.ResetTime();
			}
			else if (sEMan.AddStatusEffect(orCreatePrototype, resetTime: false, 0, 0f, -1) is SE_DodgeMomentum sE_DodgeMomentum2)
			{
				sE_DodgeMomentum2.Stacks = 1;
				sE_DodgeMomentum2.RegenPerStack = totalActiveMagicEffectValue;
				sE_DodgeMomentum2.m_ttl = buffDuration;
				sE_DodgeMomentum2.ResetTime();
			}
		}
	}

	private static int GetMaxStacks()
	{
		return EffectConfig.GetIntAtLeast(MagicEffectType.PerfectDodge, "MaxStacks", 5, 1);
	}

	private static float GetBuffDuration()
	{
		return Mathf.Max(0.1f, EffectConfig.Get(MagicEffectType.PerfectDodge, "BuffDuration", 10f));
	}

	private static SE_DodgeMomentum GetOrCreatePrototype()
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
				EpicLoot.LogWarning("PerfectDodge: could not load the Pink shardstone sprite; Dodge Momentum will not display.");
				_iconMissingLogged = true;
			}
			return null;
		}
		SE_DodgeMomentum sE_DodgeMomentum = ScriptableObject.CreateInstance<SE_DodgeMomentum>();
		sE_DodgeMomentum.name = "EL_DodgeMomentum";
		sE_DodgeMomentum.m_name = "$mod_epicloot_se_dodgemomentum";
		sE_DodgeMomentum.m_icon = sprite;
		sE_DodgeMomentum.m_ttl = GetBuffDuration();
		_buffPrototype = sE_DodgeMomentum;
		return _buffPrototype;
	}
}
