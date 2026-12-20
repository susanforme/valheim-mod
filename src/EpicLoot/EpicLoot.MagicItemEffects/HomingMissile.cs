using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class HomingMissile
{
	[HarmonyPatch(typeof(Projectile), "Setup")]
	private static class Projectile_Setup_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Projectile __instance, Character owner, ItemDrop.ItemData item)
		{
			if (owner is Player player && !(player != Player.m_localPlayer) && IsHomingWeapon(item) && !(__instance.m_nview == null) && __instance.m_nview.IsValid())
			{
				__instance.gameObject.AddComponent<HomingProjectile>().Begin(__instance, player);
			}
		}
	}

	[HarmonyPatch(typeof(Projectile), "FixedUpdate")]
	private static class Projectile_FixedUpdate_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(Projectile __instance)
		{
			if (Flights.TryGetValue(__instance, out var value) && __instance.m_nview != null && __instance.m_nview.IsValid() && __instance.m_nview.IsOwner())
			{
				value.Steer(Time.fixedDeltaTime);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "Update")]
	private static class Player_Update_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance)
		{
			if (__instance == Player.m_localPlayer)
			{
				HomingWisp.Update(__instance);
			}
		}
	}

	public const float DefaultAcquireAngle = 25f;

	public const float DefaultAcquireRange = 20f;

	public const float DefaultLoseRangeMultiplier = 1.6f;

	public const float DefaultStartTurnRate = 45f;

	public const float DefaultFullTurnRate = 1440f;

	public const float DefaultRampSeconds = 3f;

	private const string AcquireAngleKey = "AcquireAngle";

	private const string LoseRangeMultiplierKey = "LoseRangeMultiplier";

	private const string StartTurnRateKey = "StartTurnRate";

	private const string FullTurnRateKey = "FullTurnRate";

	private const string RampSecondsKey = "RampSeconds";

	private static int _losMask;

	internal static readonly Dictionary<Projectile, HomingProjectile> Flights = new Dictionary<Projectile, HomingProjectile>();

	internal static float AcquireAngle => EffectConfig.GetClamped(MagicEffectType.HomingMissile, "AcquireAngle", 25f, 1f, 180f);

	internal static float LoseRangeMultiplier => EffectConfig.GetClamped(MagicEffectType.HomingMissile, "LoseRangeMultiplier", 1.6f, 1f, 10f);

	internal static float StartTurnRate => EffectConfig.GetClamped(MagicEffectType.HomingMissile, "StartTurnRate", 45f, 0f, 3600f);

	internal static float FullTurnRate => EffectConfig.GetClamped(MagicEffectType.HomingMissile, "FullTurnRate", 1440f, 0f, 36000f);

	internal static float RampSeconds => EffectConfig.GetClamped(MagicEffectType.HomingMissile, "RampSeconds", 3f, 0.01f, 60f);

	internal static float RangeOf(ItemDrop.ItemData item)
	{
		float num = ((item != null && item.IsMagic()) ? item.GetMagicItem().GetTotalEffectValue(MagicEffectType.HomingMissile) : 0f);
		if (!(num > 0f))
		{
			return 20f;
		}
		return num;
	}

	internal static float TurnRateAt(float flightTime)
	{
		float num = Mathf.Clamp01(flightTime / RampSeconds);
		return Mathf.Lerp(StartTurnRate, FullTurnRate, num * num);
	}

	internal static bool IsHomingWeapon(ItemDrop.ItemData item)
	{
		if (item != null && item.IsMagic() && item.HasMagicEffect(MagicEffectType.HomingMissile))
		{
			if (item.m_shared.m_skillType != Skills.SkillType.Spears)
			{
				return item.HasMagicEffect(MagicEffectType.Throwable);
			}
			return true;
		}
		return false;
	}

	internal static bool IsValidTarget(Player owner, Character character)
	{
		if (owner == null || character == null || character == owner || character.IsDead())
		{
			return false;
		}
		if (!BaseAI.IsEnemy(owner, character))
		{
			if (character.GetBaseAI() != null)
			{
				return character.GetBaseAI().IsAggravatable();
			}
			return false;
		}
		return true;
	}

	internal static Character FindTarget(Player owner, Vector3 origin, Vector3 dir, float maxAngle, float range)
	{
		Character result = null;
		float num = float.MaxValue;
		foreach (Character allCharacter in Character.GetAllCharacters())
		{
			if (!IsValidTarget(owner, allCharacter))
			{
				continue;
			}
			Vector3 to = allCharacter.GetCenterPoint() - origin;
			float magnitude = to.magnitude;
			if (magnitude > range || magnitude < 0.5f)
			{
				continue;
			}
			float num2 = Vector3.Angle(dir, to);
			if (!(num2 > maxAngle))
			{
				float num3 = num2 / maxAngle + 0.25f * magnitude / range;
				if (num3 < num && HasLineOfSight(origin, allCharacter))
				{
					result = allCharacter;
					num = num3;
				}
			}
		}
		return result;
	}

	internal static Vector3 TopPoint(Character character)
	{
		if (character.m_head != null)
		{
			return character.m_head.position;
		}
		Bounds bounds = ((character.m_collider != null) ? character.m_collider.bounds : new Bounds(character.transform.position, Vector3.one));
		return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
	}

	internal static Character LockedTarget()
	{
		foreach (HomingProjectile value in Flights.Values)
		{
			if (value != null && value.InFlight && value.Target != null)
			{
				return value.Target;
			}
		}
		return null;
	}

	private static bool HasLineOfSight(Vector3 origin, Character character)
	{
		if (_losMask == 0)
		{
			_losMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");
		}
		return !Physics.Linecast(origin, character.GetCenterPoint(), _losMask);
	}
}
