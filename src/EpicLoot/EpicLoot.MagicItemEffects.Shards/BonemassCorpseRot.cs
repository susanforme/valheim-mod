using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class BonemassCorpseRot
{
	[HarmonyPatch(typeof(Character), "OnDeath")]
	private static class OnDeath_Patch
	{
		[UsedImplicitly]
		private static void Prefix(Character __instance)
		{
			if (!(__instance.m_nview == null) && __instance.m_nview.IsValid() && __instance.m_nview.IsOwner() && __instance.m_lastHit?.GetAttacker() is Player player && !(player == __instance) && !(((Character)player).m_nview == null) && ((Character)player).m_nview.IsValid() && !(((Character)player).m_nview.GetZDO().GetFloat("el-crot") <= 0f))
			{
				((Character)player).m_nview.InvokeRPC("EL_CorpseRotBurst", __instance.GetCenterPoint(), __instance.transform.position);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "Awake")]
	private static class Player_Awake_Patch
	{
		[UsedImplicitly]
		private static void Postfix(Player __instance)
		{
			((Character)__instance).m_nview?.Register("EL_CorpseRotBurst", (long sender, Vector3 center, Vector3 position) =>
			{
				Burst(__instance, center, position);
			});
		}
	}

	public const float DefaultCooldown = 5f;

	public const float DefaultRadius = 2f;

	public const float DefaultPoisonPerTier = 20f;

	private const string CooldownKey = "Cooldown";

	private const string RadiusKey = "Radius";

	private const string PoisonPerTierKey = "PoisonPerTier";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float>
	{
		{ "Cooldown", 5f },
		{ "Radius", 2f },
		{ "PoisonPerTier", 20f }
	};

	private const string ExplosionFx = "vfx_BombBlob_explode_poison";

	private static bool _fxMissingLogged;

	private const string CooldownName = "EL_BonemassPoisonCooldown";

	private static readonly int CooldownHash = "EL_BonemassPoisonCooldown".GetStableHashCode();

	private static StatusEffect _cooldownIndicator;

	private static bool _cooldownMissingLogged;

	public const string ZdoValueKey = "el-crot";

	private const string BurstRpc = "EL_CorpseRotBurst";

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.CorpseRot, (float value) => new object[1] { value * EffectConfig.Get(MagicEffectType.CorpseRot, "PoisonPerTier", 20f) });
	}

	private static float GetCooldown()
	{
		return Mathf.Max(0.1f, EffectConfig.Get(MagicEffectType.CorpseRot, "Cooldown", 5f));
	}

	private static void Burst(Player player, Vector3 center, Vector3 position)
	{
		if (!(player == null) && !(player != Player.m_localPlayer) && player.HasActiveMagicEffect(MagicEffectType.CorpseRot, out var effectValue) && !(effectValue <= 0f) && !player.GetSEMan().HaveStatusEffect(CooldownHash))
		{
			SpawnExplosionFx(position);
			DamageInRadius.DamageEnemiesInRadius(player, center, EffectConfig.Get(MagicEffectType.CorpseRot, "Radius", 2f), new HitData.DamageTypes
			{
				m_poison = effectValue * EffectConfig.Get(MagicEffectType.CorpseRot, "PoisonPerTier", 20f)
			});
			ShowCooldown(player);
		}
	}

	private static void SpawnExplosionFx(Vector3 position)
	{
		GameObject gameObject = ZNetScene.instance?.GetPrefab("vfx_BombBlob_explode_poison");
		if (gameObject == null)
		{
			if (!_fxMissingLogged)
			{
				EpicLoot.LogWarning("BonemassPoison: could not find 'vfx_BombBlob_explode_poison' prefab; poison burst visual will not display.");
				_fxMissingLogged = true;
			}
		}
		else
		{
			Object.Instantiate(gameObject, position, Quaternion.identity);
		}
	}

	private static void ShowCooldown(Player player)
	{
		StatusEffect orCreateCooldownIndicator = GetOrCreateCooldownIndicator();
		if (orCreateCooldownIndicator != null)
		{
			orCreateCooldownIndicator.m_ttl = GetCooldown();
			player.GetSEMan().AddStatusEffect(orCreateCooldownIndicator, resetTime: true, 0, 0f, -1);
		}
	}

	private static StatusEffect GetOrCreateCooldownIndicator()
	{
		if (_cooldownIndicator != null)
		{
			return _cooldownIndicator;
		}
		Sprite sprite = ObjectDB.instance?.GetItemPrefab("TrophyBonemass")?.GetComponent<ItemDrop>()?.m_itemData.GetIcon();
		if (sprite == null)
		{
			if (!_cooldownMissingLogged)
			{
				EpicLoot.LogWarning("BonemassPoison: could not find 'TrophyBonemass' icon; cooldown indicator will not display.");
				_cooldownMissingLogged = true;
			}
			return null;
		}
		StatusEffect statusEffect = ScriptableObject.CreateInstance<StatusEffect>();
		statusEffect.name = "EL_BonemassPoisonCooldown";
		statusEffect.m_name = "$mod_epicloot_se_corpserot";
		statusEffect.m_icon = sprite;
		statusEffect.m_ttl = GetCooldown();
		statusEffect.m_cooldownIcon = true;
		_cooldownIndicator = statusEffect;
		return _cooldownIndicator;
	}
}
