using System.Runtime.CompilerServices;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class Sniper
{
	private class Shot
	{
		public float Value;
	}

	[HarmonyPatch(typeof(Humanoid), "GetAttackDrawPercentage")]
	private static class Humanoid_GetAttackDrawPercentage_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(Humanoid __instance, ref float __state)
		{
			__state = -1f;
			if (__instance is Player player && !(player != Player.m_localPlayer))
			{
				ItemDrop.ItemData currentWeapon = player.GetCurrentWeapon();
				if (IsSniperBow(currentWeapon) && player.HasActiveMagicEffect(MagicEffectType.Sniper, out var effectValue))
				{
					__state = currentWeapon.m_shared.m_attack.m_drawDurationMin;
					currentWeapon.m_shared.m_attack.m_drawDurationMin *= GetDrawTimeMultiplier(effectValue);
				}
			}
		}

		[HarmonyFinalizer]
		private static void Finalizer(Humanoid __instance, float __state)
		{
			if (!(__state < 0f))
			{
				ItemDrop.ItemData currentWeapon = __instance.GetCurrentWeapon();
				if (currentWeapon != null)
				{
					currentWeapon.m_shared.m_attack.m_drawDurationMin = __state;
				}
			}
		}
	}

	[HarmonyPatch(typeof(Projectile), "Setup")]
	private static class Projectile_Setup_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(Character owner, ref Vector3 velocity, ItemDrop.ItemData item, out float __state)
		{
			__state = -1f;
			if (!(owner == null) && !(owner != Player.m_localPlayer) && IsSniperBow(item) && Player.m_localPlayer.HasActiveMagicEffect(MagicEffectType.Sniper, out var effectValue))
			{
				velocity *= GetSpeedMultiplier(effectValue);
				__state = effectValue;
			}
		}

		[HarmonyPostfix]
		private static void Postfix(Projectile __instance, float __state)
		{
			if (!(__state < 0f))
			{
				Shots.Remove(__instance);
				Shots.Add(__instance, new Shot
				{
					Value = __state
				});
				SniperVisuals.MarkArrow(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(Projectile), "OnHit")]
	private static class Projectile_OnHit_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(Projectile __instance, Vector3 hitPoint, out HitData.DamageTypes? __state)
		{
			__state = null;
			if (Shots.TryGetValue(__instance, out var value))
			{
				float num = Vector3.Distance(__instance.m_startPoint, hitPoint);
				float damageBonus = GetDamageBonus(value.Value, num);
				if (!(damageBonus <= 0f))
				{
					__state = __instance.m_damage;
					__instance.m_damage.Modify(1f + damageBonus / 100f);
					EpicLoot.Log($"[Sniper] Hit at {num:0.#} m: +{damageBonus:0.#}% damage.");
				}
			}
		}

		[HarmonyFinalizer]
		private static void Finalizer(Projectile __instance, HitData.DamageTypes? __state)
		{
			if (__state.HasValue)
			{
				__instance.m_damage = __state.Value;
			}
		}
	}

	public const float DefaultSpeedBonusPerValue = 1.25f;

	public const float DefaultDrawTimeBonusPerValue = 1.25f;

	public const float DefaultMinDistance = 15f;

	private const string SpeedBonusPerValueKey = "SpeedBonusPerValue";

	private const string DrawTimeBonusPerValueKey = "DrawTimeBonusPerValue";

	private const string MinDistanceKey = "MinDistance";

	private const string GrapplingHookName = "$item_graplinghook";

	private static readonly ConditionalWeakTable<Projectile, Shot> Shots = new ConditionalWeakTable<Projectile, Shot>();

	private static float SpeedBonusPerValue => EffectConfig.GetClamped(MagicEffectType.Sniper, "SpeedBonusPerValue", 1.25f, 0f, 10f);

	private static float DrawTimeBonusPerValue => EffectConfig.GetClamped(MagicEffectType.Sniper, "DrawTimeBonusPerValue", 1.25f, 0f, 10f);

	private static float MinDistance => EffectConfig.GetClamped(MagicEffectType.Sniper, "MinDistance", 15f, 0f, 1000f);

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.Sniper, (float value) => new object[4]
		{
			value,
			GetSpeedMultiplier(value),
			GetDrawTimeMultiplier(value),
			MinDistance
		});
	}

	private static float GetSpeedMultiplier(float value)
	{
		return 1f + Mathf.Max(0f, value) * SpeedBonusPerValue;
	}

	private static float GetDrawTimeMultiplier(float value)
	{
		return 1f + Mathf.Max(0f, value) * DrawTimeBonusPerValue;
	}

	private static float GetDamageBonus(float value, float distance)
	{
		if (!(distance > MinDistance))
		{
			return 0f;
		}
		return Mathf.Max(0f, value * distance);
	}

	internal static bool IsSniperBow(ItemDrop.ItemData item)
	{
		if (item != null && item.m_shared.m_skillType == Skills.SkillType.Bows && item.m_shared.m_attack.m_bowDraw)
		{
			return item.m_shared.m_name != "$item_graplinghook";
		}
		return false;
	}
}
