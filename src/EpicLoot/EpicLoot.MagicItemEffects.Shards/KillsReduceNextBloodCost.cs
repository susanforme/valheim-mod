using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class KillsReduceNextBloodCost
{
	[HarmonyPatch(typeof(Character), "UseHealth")]
	private static class UseHealth_Patch
	{
		[UsedImplicitly]
		private static void Prefix(Character __instance, ref float hp)
		{
			if (!(__instance != Player.m_localPlayer) && !(hp <= 0f) && !(BankedReduction <= 0f))
			{
				hp *= GetNextCostShare(__instance);
				ClearBank();
			}
		}
	}

	public const float DefaultMaxReduction = 1f;

	public const float DefaultBuffDuration = 30f;

	private const string MaxReductionKey = "MaxReduction";

	private const string BuffDurationKey = "BuffDuration";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float>
	{
		{ "MaxReduction", 1f },
		{ "BuffDuration", 30f }
	};

	private const string BuffName = "EL_BloodRite";

	private static readonly int BuffHash = "EL_BloodRite".GetStableHashCode();

	private static SE_BloodRite _buffPrototype;

	private static bool _iconMissingLogged;

	private static readonly KillCredit _credit = new KillCredit();

	private static float _bankedReduction;

	private static Player _bankOwner;

	public static float BankedReduction
	{
		get
		{
			if (!(_bankOwner == Player.m_localPlayer))
			{
				return 0f;
			}
			return _bankedReduction;
		}
	}

	private static float GetMaxReduction()
	{
		return EffectConfig.GetClamped(MagicEffectType.KillsReduceNextBloodCost, "MaxReduction", 1f, 0f, 1f);
	}

	private static float GetBuffDuration()
	{
		return Mathf.Max(0.1f, EffectConfig.Get(MagicEffectType.KillsReduceNextBloodCost, "BuffDuration", 30f));
	}

	public static void ClearBank()
	{
		_bankedReduction = 0f;
	}

	public static void OnDamageDealt(Character victim, HitData hit, Character attacker)
	{
		Player localPlayer = Player.m_localPlayer;
		if (hit == null || localPlayer == null || attacker != localPlayer || victim == localPlayer || victim.IsPlayer() || victim.IsTamed())
		{
			return;
		}
		float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.KillsReduceNextBloodCost, 0.01f);
		if (!(totalActiveMagicEffectValue <= 0f) && _credit.TryClaim(victim, hit))
		{
			if (_bankOwner != localPlayer)
			{
				_bankOwner = localPlayer;
				_bankedReduction = 0f;
			}
			_bankedReduction = Mathf.Min(GetMaxReduction(), _bankedReduction + totalActiveMagicEffectValue);
			ApplyOrRefreshBuff(localPlayer);
		}
	}

	public static float GetNextCostShare(Character character)
	{
		if (!(character == Player.m_localPlayer))
		{
			return 1f;
		}
		return ModifyAttackCosts.GetEffectPercentage(BankedReduction);
	}

	private static void ApplyOrRefreshBuff(Player player)
	{
		float buffDuration = GetBuffDuration();
		SEMan sEMan = player.GetSEMan();
		if (sEMan.GetStatusEffect(BuffHash) is SE_BloodRite sE_BloodRite)
		{
			sE_BloodRite.m_ttl = buffDuration;
			sE_BloodRite.ResetTime();
			return;
		}
		SE_BloodRite orCreatePrototype = GetOrCreatePrototype();
		if (orCreatePrototype != null)
		{
			orCreatePrototype.m_ttl = buffDuration;
			sEMan.AddStatusEffect(orCreatePrototype, resetTime: false, 0, 0f, -1);
		}
	}

	private static SE_BloodRite GetOrCreatePrototype()
	{
		if (_buffPrototype != null)
		{
			return _buffPrototype;
		}
		Sprite sprite = EpicAssets.AssetBundle?.LoadAsset<Sprite>("Assets/EpicLoot/Sprites/Shardstones/DarkPurple.png");
		if (sprite == null)
		{
			if (!_iconMissingLogged)
			{
				EpicLoot.LogWarning("KillsReduceNextBloodCost: could not load the DarkPurple shardstone sprite; Blood Rite will not display.");
				_iconMissingLogged = true;
			}
			return null;
		}
		SE_BloodRite sE_BloodRite = ScriptableObject.CreateInstance<SE_BloodRite>();
		sE_BloodRite.name = "EL_BloodRite";
		sE_BloodRite.m_name = "$mod_epicloot_se_bloodrite";
		sE_BloodRite.m_icon = sprite;
		sE_BloodRite.m_ttl = GetBuffDuration();
		_buffPrototype = sE_BloodRite;
		return _buffPrototype;
	}
}
