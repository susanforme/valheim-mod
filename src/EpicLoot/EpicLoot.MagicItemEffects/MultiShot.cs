using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch]
public static class MultiShot
{
	private enum PendingShotType
	{
		None,
		TripleBow,
		DoubleMagic
	}

	public static bool IsTripleShotActive = false;

	public static int ShotProjectiles = 0;

	public const string CHANCE_KEY = "Chance";

	public const string DAMAGE_KEY = "Damage";

	public const string COSTSCALE_KEY = "CostScale";

	public const string ACCURACY_KEY = "Accuracy";

	public const string PROJECTILES_KEY = "Projectiles";

	private static PendingShotType _pendingShot = PendingShotType.None;

	private static Attack _scaledBurstAttack;

	private static float _scaledBurstDamage = 1f;

	private static float _tripleShotValue;

	private const float LegacyTripleShotDamage = 0.4f;

	internal static bool IsTripleShotFiring => _pendingShot == PendingShotType.TripleBow;

	private static Dictionary<string, float> GetEffectConfig(string effectType)
	{
		if (MagicItemEffectDefinitions.AllDefinitions != null && MagicItemEffectDefinitions.AllDefinitions.TryGetValue(effectType, out var value))
		{
			return value.Config;
		}
		return null;
	}

	private static bool RollChance(Dictionary<string, float> configuration)
	{
		if (configuration != null && configuration.ContainsKey("Chance") && configuration["Chance"] < 1f)
		{
			return Random.value <= configuration["Chance"];
		}
		return true;
	}

	private static float GetFloat(Dictionary<string, float> configuration, string key, float fallback)
	{
		if (configuration == null || !configuration.TryGetValue(key, out var value))
		{
			return fallback;
		}
		return value;
	}

	private static int GetProjectileCount(Dictionary<string, float> configuration, int fallback)
	{
		return Mathf.Max(1, Mathf.RoundToInt(GetFloat(configuration, "Projectiles", fallback)));
	}

	private static float TripleShotDamage(Dictionary<string, float> configuration, float value)
	{
		if (!(value > 1f))
		{
			return Mathf.Max(0f, GetFloat(configuration, "Damage", 0.4f));
		}
		return Mathf.Clamp01(value / 100f);
	}

	public static bool ConvertLegacyTripleShot(MagicItemEffect effect, ItemRarity rarity, int seed)
	{
		if (effect != null && !(effect.EffectType != MagicEffectType.TripleBowShot) && !(effect.EffectValue > 1f) && MagicItemEffectDefinitions.TryGet(effect.EffectType, out var effectDef))
		{
			MagicItemEffectDefinition.ValueDef valuesForRarity = effectDef.GetValuesForRarity(rarity);
			if (valuesForRarity != null && valuesForRarity.Increment > 0f)
			{
				effect.EffectValue = valuesForRarity.MinValue + (float)((seed & 0x7FFFFFFF) % (valuesForRarity.GetStepCount() + 1)) * valuesForRarity.Increment;
				return true;
			}
		}
		return false;
	}

	[HarmonyPatch(typeof(Attack), "OnAttackTrigger")]
	[HarmonyPrefix]
	public static void Attack_OnAttackTrigger_Prefix(Attack __instance)
	{
		if (!(__instance.m_character is Player player) || player != Player.m_localPlayer)
		{
			return;
		}
		_pendingShot = PendingShotType.None;
		IsTripleShotActive = false;
		ShotProjectiles = 0;
		if (__instance.GetWeapon() == null)
		{
			return;
		}
		Skills.SkillType skillType = __instance.GetWeapon().m_shared.m_skillType;
		float effectValue2;
		if ((skillType == Skills.SkillType.Bows || skillType == Skills.SkillType.Crossbows) && player.HasActiveMagicEffect(MagicEffectType.TripleBowShot, out var effectValue))
		{
			_tripleShotValue = effectValue;
			Dictionary<string, float> effectConfig = GetEffectConfig(MagicEffectType.TripleBowShot);
			if (RollChance(effectConfig) && CanPayExtraCost(player, __instance, GetCostScale(effectConfig, 2f)))
			{
				_pendingShot = PendingShotType.TripleBow;
				IsTripleShotActive = true;
				ShotProjectiles = GetProjectileCount(effectConfig, 3);
			}
		}
		else if (player.HasActiveMagicEffect(MagicEffectType.DoubleMagicShot, out effectValue2))
		{
			Dictionary<string, float> effectConfig2 = GetEffectConfig(MagicEffectType.DoubleMagicShot);
			if (RollChance(effectConfig2))
			{
				_pendingShot = PendingShotType.DoubleMagic;
				ShotProjectiles = GetProjectileCount(effectConfig2, 2);
			}
		}
	}

	[HarmonyPatch(typeof(Attack), "FireProjectileBurst")]
	[HarmonyPrefix]
	public static void Attack_FireProjectileBurst_Prefix(Attack __instance)
	{
		_scaledBurstAttack = null;
		if (_pendingShot != PendingShotType.None && __instance.GetWeapon() != null && __instance.m_character is Player player && !(player != Player.m_localPlayer))
		{
			if (_pendingShot == PendingShotType.TripleBow)
			{
				Dictionary<string, float> effectConfig = GetEffectConfig(MagicEffectType.TripleBowShot);
				float num = TripleShotDamage(effectConfig, _tripleShotValue);
				float accuracy = 1f + (Mathf.Max(1f, GetFloat(effectConfig, "Accuracy", 1.5f)) - 1f) * (1f - num);
				ModifyShot(player, __instance, effectConfig, num, 2f, accuracy, 3);
			}
			else
			{
				Dictionary<string, float> effectConfig2 = GetEffectConfig(MagicEffectType.DoubleMagicShot);
				ModifyShot(player, __instance, effectConfig2, Mathf.Max(0f, GetFloat(effectConfig2, "Damage", 0.66f)), 2f, Mathf.Max(0f, GetFloat(effectConfig2, "Accuracy", 1.2f)), 2);
			}
		}
	}

	private static float GetCostScale(Dictionary<string, float> configuration, float fallback)
	{
		return Mathf.Max(0f, GetFloat(configuration, "CostScale", fallback));
	}

	private static void ModifyShot(Player player, Attack attack, Dictionary<string, float> configuration, float damage, float costScale, float accuracy, int projectiles)
	{
		costScale = GetCostScale(configuration, costScale);
		if (!TryPayExtraCost(player, attack, costScale))
		{
			if (!attack.m_perBurstResourceUsage)
			{
				_pendingShot = PendingShotType.None;
			}
			attack.m_projectileAccuracy = attack.m_weapon.m_shared.m_attack.m_projectileAccuracy;
			attack.m_projectiles = attack.m_weapon.m_shared.m_attack.m_projectiles;
		}
		else
		{
			projectiles = GetProjectileCount(configuration, projectiles);
			_scaledBurstAttack = attack;
			_scaledBurstDamage = damage;
			attack.m_projectileAccuracy = attack.m_weapon.m_shared.m_attack.m_projectileAccuracy * accuracy;
			attack.m_projectiles = attack.m_weapon.m_shared.m_attack.m_projectiles * projectiles;
			ShotProjectiles = projectiles;
		}
	}

	[HarmonyPatch(typeof(Attack), "ModifyDamage")]
	[HarmonyPostfix]
	public static void Attack_ModifyDamage_Postfix(Attack __instance, HitData hitData)
	{
		if (_scaledBurstAttack != null && __instance == _scaledBurstAttack)
		{
			hitData?.m_damage.Modify(_scaledBurstDamage);
		}
	}

	[HarmonyPatch(typeof(Attack), "FireProjectileBurst")]
	[HarmonyFinalizer]
	public static void Attack_FireProjectileBurst_Finalizer()
	{
		_scaledBurstAttack = null;
	}

	private static bool TryPayExtraCost(Player player, Attack attack, float costScale)
	{
		if (!attack.m_perBurstResourceUsage && attack.m_projectileBurstsFired > 0)
		{
			return true;
		}
		if (!CanPayExtraCost(player, attack, costScale))
		{
			return false;
		}
		float num = Mathf.Max(0f, costScale - 1f);
		float num2 = attack.GetAttackStamina() * num;
		float num3 = attack.GetAttackEitr() * num;
		if (num2 > 0f)
		{
			player.UseStamina(num2);
		}
		if (num3 > 0f)
		{
			player.UseEitr(num3);
		}
		float num4 = attack.GetAttackHealth() * num;
		if (num4 > 0f)
		{
			player.UseHealth(Mathf.Min(player.GetHealth() - 1f, num4));
		}
		return true;
	}

	private static bool CanPayExtraCost(Player player, Attack attack, float costScale)
	{
		bool perBurstResourceUsage = attack.m_perBurstResourceUsage;
		float num = Mathf.Max(0f, costScale - 1f);
		float attackStamina = attack.GetAttackStamina();
		float attackEitr = attack.GetAttackEitr();
		float num2 = attackStamina * num;
		float num3 = attackEitr * num;
		if (num2 > 0f && !player.HaveStamina((perBurstResourceUsage ? attackStamina : 0f) + num2 * Game.m_staminaRate))
		{
			return false;
		}
		if (num3 > 0f)
		{
			return player.HaveEitr((perBurstResourceUsage ? attackEitr : 0f) + num3 * Game.m_eitrRate);
		}
		return true;
	}
}
