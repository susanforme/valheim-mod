using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class QueenEverflow
{
	public const int DefaultMaxStacks = 10;

	public const float DefaultBuffDuration = 10f;

	private const string MaxStacksKey = "MaxStacks";

	private const string BuffDurationKey = "BuffDuration";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float>
	{
		{ "MaxStacks", 10f },
		{ "BuffDuration", 10f }
	};

	private const string BuffName = "EL_QueenEverflow";

	private static readonly int BuffHash = "EL_QueenEverflow".GetStableHashCode();

	private static SE_QueenEverflow _buffPrototype;

	private static bool _iconMissingLogged;

	private static readonly KillCredit _credit = new KillCredit();

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.Everflow, (float value) => new object[2]
		{
			value,
			(float)GetMaxStacks()
		});
	}

	public static void OnDamageDealt(Character __instance, HitData hit, Character attacker)
	{
		Player localPlayer = Player.m_localPlayer;
		if (hit != null && !(localPlayer == null) && !(__instance == localPlayer) && !(attacker != localPlayer) && !__instance.IsPlayer() && !__instance.IsTamed() && _credit.TryClaim(__instance, hit))
		{
			float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.Everflow, 0.01f);
			if (!(totalActiveMagicEffectValue <= 0f))
			{
				ApplyOrStack(localPlayer, totalActiveMagicEffectValue);
			}
		}
	}

	private static void ApplyOrStack(Player player, float regenPerStack)
	{
		SE_QueenEverflow orCreatePrototype = GetOrCreatePrototype();
		if (!(orCreatePrototype == null))
		{
			int maxStacks = GetMaxStacks();
			float buffDuration = GetBuffDuration();
			SEMan sEMan = player.GetSEMan();
			if (sEMan.GetStatusEffect(BuffHash) is SE_QueenEverflow sE_QueenEverflow)
			{
				sE_QueenEverflow.Stacks = Mathf.Min(sE_QueenEverflow.Stacks + 1, maxStacks);
				sE_QueenEverflow.RegenPerStack = regenPerStack;
				sE_QueenEverflow.m_ttl = buffDuration;
				sE_QueenEverflow.ResetTime();
			}
			else if (sEMan.AddStatusEffect(orCreatePrototype, resetTime: false, 0, 0f, -1) is SE_QueenEverflow sE_QueenEverflow2)
			{
				sE_QueenEverflow2.Stacks = 1;
				sE_QueenEverflow2.RegenPerStack = regenPerStack;
				sE_QueenEverflow2.m_ttl = buffDuration;
				sE_QueenEverflow2.ResetTime();
			}
		}
	}

	private static int GetMaxStacks()
	{
		return EffectConfig.GetIntAtLeast(MagicEffectType.Everflow, "MaxStacks", 10, 1);
	}

	private static float GetBuffDuration()
	{
		return Mathf.Max(0.1f, EffectConfig.Get(MagicEffectType.Everflow, "BuffDuration", 10f));
	}

	private static SE_QueenEverflow GetOrCreatePrototype()
	{
		if (_buffPrototype != null)
		{
			return _buffPrototype;
		}
		Sprite sprite = ObjectDB.instance?.GetItemPrefab("TrophySeekerQueen")?.GetComponent<ItemDrop>()?.m_itemData.GetIcon();
		if (sprite == null)
		{
			if (!_iconMissingLogged)
			{
				EpicLoot.LogWarning("QueenEverflow: could not find 'TrophySeekerQueen' icon; regen buff will not display.");
				_iconMissingLogged = true;
			}
			return null;
		}
		SE_QueenEverflow sE_QueenEverflow = ScriptableObject.CreateInstance<SE_QueenEverflow>();
		sE_QueenEverflow.name = "EL_QueenEverflow";
		sE_QueenEverflow.m_name = "$mod_epicloot_se_queeneverflow";
		sE_QueenEverflow.m_icon = sprite;
		sE_QueenEverflow.m_ttl = GetBuffDuration();
		_buffPrototype = sE_QueenEverflow;
		return _buffPrototype;
	}
}
