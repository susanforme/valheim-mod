using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class RunningOnEmpty
{
	public const float DefaultCooldown = 30f;

	private const string CooldownKey = "Cooldown";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float> { { "Cooldown", 30f } };

	private const float Epsilon = 0.01f;

	private const string CooldownName = "EL_RunningOnEmptyCooldown";

	private static readonly int CooldownHash = "EL_RunningOnEmptyCooldown".GetStableHashCode();

	private static StatusEffect _cooldownIndicator;

	private static bool _cooldownMissingLogged;

	private static float GetCooldown()
	{
		return Mathf.Max(0.1f, EffectConfig.Get(MagicEffectType.RunningOnEmpty, "Cooldown", 30f));
	}

	public static float GetCoverable(Player player, float fraction)
	{
		if (fraction <= 0f)
		{
			return 0f;
		}
		if (player.GetSEMan().HaveStatusEffect(CooldownHash))
		{
			return 0f;
		}
		if (GetOrCreateCooldownIndicator() == null)
		{
			return 0f;
		}
		float num = Mathf.Min(player.GetMaxHealth() * fraction, player.GetHealth() - 1f);
		if (!(num > 0.01f))
		{
			return 0f;
		}
		return num;
	}

	public static void TryRefill(Player player, float fraction)
	{
		float coverable = GetCoverable(player, fraction);
		if (!(coverable <= 0f))
		{
			player.UseHealth(coverable);
			player.AddStamina(coverable);
			ShowCooldown(player);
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
		Sprite sprite = ObjectDB.instance?.GetItemPrefab("TrophyLeech")?.GetComponent<ItemDrop>()?.m_itemData.GetIcon();
		if (sprite == null)
		{
			if (!_cooldownMissingLogged)
			{
				EpicLoot.LogWarning("RunningOnEmpty: could not find 'TrophyLeech' icon; cooldown indicator will not display.");
				_cooldownMissingLogged = true;
			}
			return null;
		}
		StatusEffect statusEffect = ScriptableObject.CreateInstance<StatusEffect>();
		statusEffect.name = "EL_RunningOnEmptyCooldown";
		statusEffect.m_name = "$mod_epicloot_se_runningonempty";
		statusEffect.m_icon = sprite;
		statusEffect.m_ttl = GetCooldown();
		statusEffect.m_cooldownIcon = true;
		_cooldownIndicator = statusEffect;
		return _cooldownIndicator;
	}
}
