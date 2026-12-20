using System.Collections.Generic;
using Common;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class AdrenalineFrostWave
{
	[HarmonyPatch(typeof(Character), "Awake")]
	private static class AddRpc_Character_Awake_Patch
	{
		[UsedImplicitly]
		private static void Postfix(Character __instance)
		{
			__instance.m_nview?.Register("EL_FrostWave", (long sender, float duration) =>
			{
				RPC_FrostWave(__instance, duration);
			});
		}
	}

	public const float DefaultRadius = 10f;

	public const float DefaultSpeedFloor = 0.4f;

	private const string RadiusKey = "Radius";

	private const string SpeedFloorKey = "SpeedFloor";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float>
	{
		{ "Radius", 10f },
		{ "SpeedFloor", 0.4f }
	};

	private const string RpcKey = "EL_FrostWave";

	private const string SeName = "EL_FrostWave";

	private const float PrototypeSeedDuration = 2f;

	private const string NovaTemplateName = "EL_FrostWaveNova";

	private const float NovaSpeed = 1.5f;

	private static SE_Frost _prototype;

	private static bool _prototypeMissingLogged;

	private static float GetRadius()
	{
		return Mathf.Max(0f, EffectConfig.Get(MagicEffectType.AdrenalineFrostWave, "Radius", 10f));
	}

	private static float GetSpeedFloor()
	{
		return EffectConfig.GetClamped(MagicEffectType.AdrenalineFrostWave, "SpeedFloor", 0.4f, 0f, 1f);
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.AdrenalineFrostWave, (float value) => new object[2]
		{
			value,
			GetRadius()
		});
	}

	public static void RegisterNovaPrefab()
	{
		FrostNovaFx.RegisterPrefab("EL_FrostWaveNova", 1.5f);
	}

	public static void OnAdrenalineActivated(Player player)
	{
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.AdrenalineFrostWave);
		if (totalActiveMagicEffectValue <= 0f)
		{
			return;
		}
		Vector3 position = player.transform.position;
		position.y += 0.6f;
		FrostNovaFx.Spawn("EL_FrostWaveNova", position);
		Vector3 position2 = player.transform.position;
		float radius = GetRadius();
		float num = radius * radius;
		foreach (Character allCharacter in Character.GetAllCharacters())
		{
			if (!(allCharacter == null) && !allCharacter.IsPlayer() && !allCharacter.IsTamed() && !allCharacter.IsDead() && !((allCharacter.transform.position - position2).sqrMagnitude > num) && !(allCharacter.m_nview == null) && allCharacter.m_nview.IsValid())
			{
				allCharacter.m_nview.InvokeRPC("EL_FrostWave", totalActiveMagicEffectValue);
			}
		}
	}

	private static void RPC_FrostWave(Character character, float duration)
	{
		if (character == null || character.m_seman == null || duration <= 0f || character.m_nview == null || !character.m_nview.IsOwner())
		{
			return;
		}
		SE_Frost orCreatePrototype = GetOrCreatePrototype();
		if (!(orCreatePrototype == null))
		{
			float speedFloor = GetSpeedFloor();
			if (character.m_seman.GetStatusEffect(orCreatePrototype.NameHash()) is SE_Frost sE_Frost)
			{
				sE_Frost.m_ttl = Mathf.Max(duration, sE_Frost.GetRemaningTime());
				sE_Frost.m_minSpeedFactor = speedFloor;
				sE_Frost.ResetTime();
			}
			else if (character.m_seman.AddStatusEffect(orCreatePrototype, resetTime: false, 0, 0f, -1) is SE_Frost sE_Frost2)
			{
				sE_Frost2.m_ttl = duration;
				sE_Frost2.m_minSpeedFactor = speedFloor;
				sE_Frost2.ResetTime();
			}
		}
	}

	private static SE_Frost GetOrCreatePrototype()
	{
		if (_prototype != null)
		{
			return _prototype;
		}
		SE_Frost sE_Frost = ObjectDB.instance?.GetStatusEffect(SEMan.s_statusEffectFrost) as SE_Frost;
		if (sE_Frost == null)
		{
			if (!_prototypeMissingLogged)
			{
				EpicLoot.LogWarning("AdrenalineFrostWave: could not find the vanilla 'Frost' status effect; enemies will not be chilled.");
				_prototypeMissingLogged = true;
			}
			return null;
		}
		SE_Frost sE_Frost2 = ScriptableObject.CreateInstance<SE_Frost>();
		Common.Utils.CopyFields(sE_Frost, sE_Frost2, typeof(SE_Frost));
		sE_Frost2.name = "EL_FrostWave";
		sE_Frost2.m_ttl = 2f;
		sE_Frost2.m_minSpeedFactor = GetSpeedFloor();
		_prototype = sE_Frost2;
		return _prototype;
	}
}
