using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class ModerIcyRetribution
{
	public const float DefaultRadius = 8f;

	public const float DefaultFrostPerTier = 8f;

	public const float DefaultBaseCooldown = 200f;

	public const float DefaultCooldownPerRarity = 20f;

	public const float DefaultMinCooldown = 30f;

	private const string RadiusKey = "Radius";

	private const string FrostPerTierKey = "FrostPerTier";

	private const string BaseCooldownKey = "BaseCooldown";

	private const string CooldownPerRarityKey = "CooldownPerRarity";

	private const string MinCooldownKey = "MinCooldown";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float>
	{
		{ "Radius", 8f },
		{ "FrostPerTier", 8f },
		{ "BaseCooldown", 200f },
		{ "CooldownPerRarity", 20f },
		{ "MinCooldown", 30f }
	};

	private const string NovaTemplateName = "EL_ModerIcyRetributionNova";

	private const string CooldownName = "EL_IcyRetributionCooldown";

	private static readonly int CooldownHash = "EL_IcyRetributionCooldown".GetStableHashCode();

	private static StatusEffect _cooldownIndicator;

	private static bool _cooldownMissingLogged;

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.IcyRetribution, (float value) => new object[1] { value * EffectConfig.Get(MagicEffectType.IcyRetribution, "FrostPerTier", 8f) });
	}

	public static void RegisterNovaPrefab()
	{
		FrostNovaFx.RegisterPrefab("EL_ModerIcyRetributionNova");
	}

	public static void OnDamageTaken(Character __instance, HitData hit)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(__instance != localPlayer) && hit != null && !localPlayer.GetSEMan().HaveStatusEffect(CooldownHash))
		{
			float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.IcyRetribution);
			if (!(totalActiveMagicEffectValue <= 0f))
			{
				Vector3 position = localPlayer.transform.position;
				position.y += 0.6f;
				FrostNovaFx.Spawn("EL_ModerIcyRetributionNova", position);
				DamageInRadius.DamageEnemiesInRadius(localPlayer, localPlayer.GetCenterPoint(), EffectConfig.Get(MagicEffectType.IcyRetribution, "Radius", 8f), new HitData.DamageTypes
				{
					m_frost = totalActiveMagicEffectValue * EffectConfig.Get(MagicEffectType.IcyRetribution, "FrostPerTier", 8f)
				});
				ShowCooldown(localPlayer, GetCooldown(localPlayer));
			}
		}
	}

	private static float GetCooldown(Player player)
	{
		int num = Mathf.Max(0, (int)(GetEffectRarity(player) - 2));
		float num2 = EffectConfig.Get(MagicEffectType.IcyRetribution, "BaseCooldown", 200f);
		float num3 = EffectConfig.Get(MagicEffectType.IcyRetribution, "CooldownPerRarity", 20f);
		float a = EffectConfig.Get(MagicEffectType.IcyRetribution, "MinCooldown", 30f);
		return Mathf.Max(0.1f, Mathf.Max(a, num2 - (float)num * num3));
	}

	private static ItemRarity GetEffectRarity(Player player)
	{
		ItemRarity itemRarity = ItemRarity.Epic;
		bool flag = false;
		foreach (ItemDrop.ItemData item in player.GetMagicEquipment())
		{
			if (!item.IsMagic(out var magicItem))
			{
				continue;
			}
			foreach (SocketedEffect socket in magicItem.Sockets)
			{
				if (socket != null && socket.IsActive() && !(socket.Effect.EffectType != MagicEffectType.IcyRetribution) && (!flag || socket.SourceRarity > itemRarity))
				{
					itemRarity = socket.SourceRarity;
					flag = true;
				}
			}
		}
		return itemRarity;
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
		Sprite sprite = ObjectDB.instance?.GetItemPrefab("TrophyDragonQueen")?.GetComponent<ItemDrop>()?.m_itemData.GetIcon();
		if (sprite == null)
		{
			if (!_cooldownMissingLogged)
			{
				EpicLoot.LogWarning("ModerIcyRetribution: could not find 'TrophyDragonQueen' icon; cooldown indicator will not display.");
				_cooldownMissingLogged = true;
			}
			return null;
		}
		StatusEffect statusEffect = ScriptableObject.CreateInstance<StatusEffect>();
		statusEffect.name = "EL_IcyRetributionCooldown";
		statusEffect.m_name = "$mod_epicloot_se_icyretribution";
		statusEffect.m_icon = sprite;
		statusEffect.m_ttl = 200f;
		statusEffect.m_cooldownIcon = true;
		_cooldownIndicator = statusEffect;
		return _cooldownIndicator;
	}
}
