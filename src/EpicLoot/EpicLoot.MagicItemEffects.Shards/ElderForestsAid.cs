using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class ElderForestsAid
{
	public const float DefaultCooldown = 60f;

	public const float DefaultCooldownPerValue = 1.5f;

	public const float DefaultMinCooldown = 10f;

	public const float DefaultBaseRadius = 6f;

	public const float DefaultRadiusPerTier = 0.15f;

	private const string CooldownKey = "Cooldown";

	private const string CooldownPerValueKey = "CooldownPerValue";

	private const string MinCooldownKey = "MinCooldown";

	private const string BaseRadiusKey = "BaseRadius";

	private const string RadiusPerTierKey = "RadiusPerTier";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float>
	{
		{ "Cooldown", 60f },
		{ "CooldownPerValue", 1.5f },
		{ "MinCooldown", 10f },
		{ "BaseRadius", 6f },
		{ "RadiusPerTier", 0.15f }
	};

	private const string ImmobilizeSE = "ImmobilizedAshlands";

	private const string HitFxPrefab = "fx_natureweapon_hit";

	private static readonly int ImmobilizeHash = "ImmobilizedAshlands".GetStableHashCode();

	private const string CooldownName = "EL_ForestsAidCooldown";

	private static readonly int CooldownHash = "EL_ForestsAidCooldown".GetStableHashCode();

	private static StatusEffect _cooldownIndicator;

	private static bool _cooldownMissingLogged;

	private static float GetRadius(float value)
	{
		return EffectConfig.Get(MagicEffectType.ForestsAid, "BaseRadius", 6f) + value * EffectConfig.Get(MagicEffectType.ForestsAid, "RadiusPerTier", 0.15f);
	}

	private static float GetCooldown(float value)
	{
		float b = EffectConfig.Get(MagicEffectType.ForestsAid, "Cooldown", 60f) - value * EffectConfig.Get(MagicEffectType.ForestsAid, "CooldownPerValue", 1.5f);
		float a = EffectConfig.Get(MagicEffectType.ForestsAid, "MinCooldown", 10f);
		return Mathf.Max(0.1f, Mathf.Max(a, b));
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.ForestsAid, (float value) => new object[2]
		{
			GetRadius(value),
			GetCooldown(value)
		});
	}

	public static void OnDamageTaken(Character __instance, HitData hit)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(__instance != localPlayer) && hit != null && !localPlayer.GetSEMan().HaveStatusEffect(CooldownHash) && localPlayer.HasActiveMagicEffect(MagicEffectType.ForestsAid, out var effectValue) && !(effectValue <= 0f))
		{
			Immobilize(localPlayer, GetRadius(effectValue));
			ShowCooldown(localPlayer, GetCooldown(effectValue));
		}
	}

	private static void Immobilize(Player player, float radius)
	{
		Vector3 position = player.transform.position;
		float num = radius * radius;
		GameObject gameObject = ZNetScene.instance?.GetPrefab("fx_natureweapon_hit");
		foreach (Character allCharacter in Character.GetAllCharacters())
		{
			if (!(allCharacter == null) && !allCharacter.IsPlayer() && !allCharacter.IsTamed() && !allCharacter.IsDead() && !allCharacter.IsBoss() && !((allCharacter.transform.position - position).sqrMagnitude > num) && !(allCharacter.m_nview == null) && allCharacter.m_nview.IsValid())
			{
				allCharacter.GetSEMan().AddStatusEffect(ImmobilizeHash, resetTime: true, 0, 0f, -1);
				if (gameObject != null)
				{
					Object.Instantiate(gameObject, allCharacter.GetCenterPoint(), Quaternion.identity);
				}
			}
		}
	}

	private static void ShowCooldown(Player player, float cooldown)
	{
		StatusEffect orCreateCooldownIndicator = GetOrCreateCooldownIndicator();
		if (orCreateCooldownIndicator != null)
		{
			orCreateCooldownIndicator.m_ttl = cooldown;
			player.GetSEMan().AddStatusEffect(orCreateCooldownIndicator, resetTime: true, 0, 0f, -1);
		}
	}

	private static StatusEffect GetOrCreateCooldownIndicator()
	{
		if (_cooldownIndicator != null)
		{
			return _cooldownIndicator;
		}
		Sprite sprite = ObjectDB.instance?.GetItemPrefab("TrophyTheElder")?.GetComponent<ItemDrop>()?.m_itemData.GetIcon();
		if (sprite == null)
		{
			if (!_cooldownMissingLogged)
			{
				EpicLoot.LogWarning("ForestsAid: could not find 'TrophyTheElder' icon; cooldown indicator will not display.");
				_cooldownMissingLogged = true;
			}
			return null;
		}
		StatusEffect statusEffect = ScriptableObject.CreateInstance<StatusEffect>();
		statusEffect.name = "EL_ForestsAidCooldown";
		statusEffect.m_name = "$mod_epicloot_se_forestsaid";
		statusEffect.m_icon = sprite;
		statusEffect.m_ttl = 60f;
		statusEffect.m_cooldownIcon = true;
		_cooldownIndicator = statusEffect;
		return _cooldownIndicator;
	}
}
