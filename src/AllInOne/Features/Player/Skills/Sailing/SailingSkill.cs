using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

public sealed class SailingSkill : BaseSkill
{
	private struct ShipState
	{
		internal bool Applied;

		internal float RudderSpeed;

		internal float SailForce;

		internal float BackwardForce;

		internal bool HasRudder;

		internal bool HasSailForce;

		internal bool HasBackwardForce;
	}

	[HarmonyPatch]
	private static class ShipFixedUpdatePatch
	{
		private static MethodBase TargetMethod()
		{
			MethodBase methodBase = AccessTools.DeclaredMethod(typeof(Ship), "CustomFixedUpdate") ?? AccessTools.DeclaredMethod(typeof(Ship), "FixedUpdate");
			if (methodBase == null)
			{
				SkillServices.Log?.LogWarning("[BES Sailing] Ship physics update method was not found; handling/propulsion bonuses are disabled, but Sailing XP remains active.");
			}
			else
			{
				SkillServices.Log?.LogInfo("[BES Sailing] Ship handling patch target: " + methodBase.Name);
			}
			return methodBase;
		}

		[HarmonyPrefix]
		private static void Prefix(Ship __instance, ref ShipState __state)
		{
			__state = default(ShipState);
			if (!(__instance == null) && !(s_ship == null) && (object)__instance == s_ship && !Mathf.Approximately(s_cachedFactor, 0f))
			{
				__state.Applied = true;
				if (TryReadFloat(RudderSpeedField, __instance, out __state.RudderSpeed))
				{
					__state.HasRudder = true;
					SetFloat(RudderSpeedField, __instance, Mathf.Max(0.01f, __state.RudderSpeed * s_rudderMultiplier));
				}
				if (TryReadFloat(SailForceField, __instance, out __state.SailForce))
				{
					__state.HasSailForce = true;
					SetFloat(SailForceField, __instance, Mathf.Max(0.01f, __state.SailForce * s_sailForceMultiplier));
				}
				if (TryReadFloat(BackwardForceField, __instance, out __state.BackwardForce))
				{
					__state.HasBackwardForce = true;
					SetFloat(BackwardForceField, __instance, Mathf.Max(0.01f, __state.BackwardForce * s_backwardForceMultiplier));
				}
			}
		}

		[HarmonyFinalizer]
		private static Exception Finalizer(Ship __instance, ShipState __state, Exception __exception)
		{
			Restore(__instance, __state);
			return __exception;
		}

		private static void Restore(Ship ship, ShipState state)
		{
			if (state.Applied && !(ship == null))
			{
				if (state.HasRudder)
				{
					SetFloat(RudderSpeedField, ship, state.RudderSpeed);
				}
				if (state.HasSailForce)
				{
					SetFloat(SailForceField, ship, state.SailForce);
				}
				if (state.HasBackwardForce)
				{
					SetFloat(BackwardForceField, ship, state.BackwardForce);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Ship), "GetWindAngleFactor")]
	private static class ShipWindAngleFactorPatch
	{
		[HarmonyPostfix]
		[HarmonyPriority(0)]
		private static void Postfix(Ship __instance, ref float __result)
		{
			if (s_headwindEnabled && !(EnvMan.instance == null) && !(__instance == null) && !(s_ship == null) && (object)__instance == s_ship)
			{
				float num = Vector3.Dot(EnvMan.instance.GetWindDir(), -__instance.transform.forward);
				float num2 = Mathf.Lerp(0.7f, 1f, 1f - Mathf.Abs(num));
				float num3 = 1f - Utils.LerpStep(0.75f, 0.8f, num);
				float num4 = 1f - Utils.LerpStep(s_headwindStart, s_headwindEnd, num);
				float num5 = num2 * num3;
				float num6 = num2 * num4;
				if (num5 > 0.0001f)
				{
					__result = Mathf.Max(0f, __result * (num6 / num5));
				}
				else if (num6 > 0f)
				{
					__result = Mathf.Max(__result, num6);
				}
			}
		}
	}

	[HarmonyPatch(typeof(WearNTear), "Damage")]
	private static class ShipCollisionDamagePatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(0)]
		private static void Prefix(WearNTear __instance, HitData hit)
		{
			if (!(__instance == null) && hit != null && !Mathf.Approximately(s_collisionDamageMultiplier, 1f))
			{
				Ship component = __instance.GetComponent<Ship>();
				if (!(component == null) && !(s_ship == null) && (object)component == s_ship && hit.m_hitType == HitData.HitType.Boat)
				{
					hit.m_damage.Modify(s_collisionDamageMultiplier);
				}
			}
		}

	}

	private static SailingSkill _instance;

	private const float SampleInterval = 0.2f;

	private static Ship s_ship;

	private static Vector3 s_last;

	private static float s_distance;

	private static float s_nextSampleAt;

	private static float s_cachedFactor;

	private static float s_rudderMultiplier = 1f;

	private static float s_sailForceMultiplier = 1f;

	private static float s_backwardForceMultiplier = 1f;

	private static float s_collisionDamageMultiplier = 1f;

	private static bool s_headwindEnabled;

	private static float s_headwindStart = 0.75f;

	private static float s_headwindEnd = 0.8f;

	private static readonly FieldInfo RudderSpeedField = AccessTools.Field(typeof(Ship), "m_rudderSpeed");

	private static readonly FieldInfo SailForceField = AccessTools.Field(typeof(Ship), "m_sailForceFactor");

	private static readonly FieldInfo BackwardForceField = AccessTools.Field(typeof(Ship), "m_backwardForce");

	private static readonly MethodInfo GetControlledShipMethod = AccessTools.Method(typeof(Player), "GetControlledShip");

	private static readonly MethodInfo GetSpeedSettingMethod = AccessTools.Method(typeof(Ship), "GetSpeedSetting");

	public static SailingSkill Instance => _instance ?? (_instance = new SailingSkill());

	private SailingSkill()
		: base(15007, "sailingskill", "sailing")
	{
	}

	internal static bool HandlesSpeed(Ship ship) => s_ship == ship && !Mathf.Approximately(s_sailForceMultiplier, 1f);

	internal static bool HandlesWind(Ship ship) => s_ship == ship && s_headwindEnabled;

	internal static void ResetRuntimeState()
	{
		Voyaging.Reset();
		s_ship = null;
		s_last = Vector3.zero;
		s_distance = 0f;
		s_nextSampleAt = 0f;
		ResetEffectCache();
	}

	private static void ResetEffectCache()
	{
		s_cachedFactor = 0f;
		s_rudderMultiplier = 1f;
		s_sailForceMultiplier = 1f;
		s_backwardForceMultiplier = 1f;
		s_collisionDamageMultiplier = 1f;
		s_headwindEnabled = false;
		s_headwindStart = 0.75f;
		s_headwindEnd = 0.8f;
	}

	private static Ship ControlledShip(Player player)
	{
		if (player == null)
		{
			return null;
		}
		try
		{
			return player.GetControlledShip();
		}
		catch
		{
			try
			{
				return (GetControlledShipMethod != null) ? (GetControlledShipMethod.Invoke(player, null) as Ship) : null;
			}
			catch
			{
				return null;
			}
		}
	}

	private static bool IsActivelyPropelled(Ship ship)
	{
		if (ship == null)
		{
			return false;
		}
		if (GetSpeedSettingMethod == null)
		{
			return true;
		}
		try
		{
			object obj = GetSpeedSettingMethod.Invoke(ship, null);
			if (obj == null)
			{
				return true;
			}
			string a = obj.ToString();
			if (string.Equals(a, "Stop", StringComparison.OrdinalIgnoreCase) || string.Equals(a, "Stopped", StringComparison.OrdinalIgnoreCase) || string.Equals(a, "None", StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}
			try
			{
				return Convert.ToInt32(obj) != 0;
			}
			catch
			{
				return true;
			}
		}
		catch
		{
			return true;
		}
	}

	private static void RefreshEffectCache(Player player, ExtraSkillsConfig config)
	{
		ResetEffectCache();
		if (player == null || config == null || !config.SailingEnabled.Value)
		{
			return;
		}
		float num = (s_cachedFactor = Mathf.Clamp(SkillRuntime.SignedFactor(player, Instance.SkillType) * Mathf.Max(0f, config.SailingEffectMultiplier.Value), -1f, 1f));
		if (!Mathf.Approximately(num, 0f))
		{
			s_rudderMultiplier = Mathf.Max(0.05f, 1f + num * Mathf.Max(0f, config.SailingSteeringBonusAt100.Value));
			float num2 = Mathf.Max(0.05f, 1f + num * Mathf.Max(0f, config.SailingAccelerationBonusAt100.Value));
			float num3 = Mathf.Max(0.05f, 1f + num * Mathf.Max(0f, config.SailingTopSpeedBonusAt100.Value));
			s_sailForceMultiplier = num2 * num3;
			s_backwardForceMultiplier = num2;
			float num4 = Mathf.Clamp(config.SailingCollisionDamageReductionAt100.Value, 0f, 0.95f);
			s_collisionDamageMultiplier = Mathf.Clamp(1f - num * num4, 0.05f, 3f);
			s_headwindEnabled = config.SailingHeadwindAssistEnabled.Value;
			if (s_headwindEnabled)
			{
				float num5 = Mathf.Clamp(config.SailingDeadZoneStartAt100.Value, 0.75f, 0.99f);
				float num6 = Mathf.Clamp(config.SailingDeadZoneEndAt100.Value, Mathf.Max(0.8f, num5 + 0.005f), 0.999f);
				s_headwindStart = Mathf.Clamp(0.75f + num * (num5 - 0.75f), 0.1f, 0.99f);
				s_headwindEnd = Mathf.Clamp(0.8f + num * (num6 - 0.8f), s_headwindStart + 0.005f, 0.999f);
			}
		}
	}

	internal static void OnPlayerStatsUpdate(Player player)
	{
		if (!Settings.Ready || !SkillRuntime.IsLocal(player) || !SkillRegistry.IsSkillEnabled(Instance.SkillType))
		{
			if (SkillRuntime.IsLocal(player))
			{
				ResetRuntimeState();
			}
		}
		else
		{
			if (Time.unscaledTime < s_nextSampleAt)
			{
				return;
			}
			s_nextSampleAt = Time.unscaledTime + 0.2f;
			ExtraSkillsConfig settings = SkillServices.Settings;
			Ship ship = ControlledShip(player);
			// A helmsman earns distance XP. Crew members keep the old interval
			// reward, but a player can never be paid by both paths for one trip.
			if (settings.Sailing.Fallback || (settings.Sailing.Perks && !ship))
				Voyaging.Sample(player, ship ? ship : player.GetStandingOnShip() ?? player.GetComponentInParent<Ship>());
			else Voyaging.Reset();
			if (!settings.Sailing.Core || ship == null || player.IsTeleporting() || player.IsDead())
			{
				s_ship = null;
				s_distance = 0f;
				ResetEffectCache();
				return;
			}
			RefreshEffectCache(player, settings);
			if ((object)s_ship != ship)
			{
				s_ship = ship;
				s_last = ship.transform.position;
				s_distance = 0f;
				return;
			}
			Vector3 position = ship.transform.position;
			Vector3 vector = position - s_last;
			s_last = position;
			vector.y = 0f;
			float magnitude = vector.magnitude;
			if (IsActivelyPropelled(ship) && !(magnitude <= 0f) && !(magnitude > 20f))
			{
				s_distance += magnitude;
				float num = ((settings != null) ? Mathf.Max(1f, settings.SailingAwardDistance.Value) : 25f);
				if (!(s_distance < num))
				{
					float amount = s_distance * ((settings != null) ? Mathf.Max(0f, settings.SailingXpPerMeter.Value) : 0.02f);
					s_distance = 0f;
					SkillXpRouter.Raise(player, Instance.SkillType, amount, "Sailing distance");
				}
			}
		}
	}

	private static bool TryReadFloat(FieldInfo field, object owner, out float value)
	{
		value = 0f;
		if (field == null || owner == null || field.FieldType != typeof(float))
		{
			return false;
		}
		try
		{
			value = (float)field.GetValue(owner);
			return !float.IsNaN(value) && !float.IsInfinity(value);
		}
		catch
		{
			return false;
		}
	}

	private static void SetFloat(FieldInfo field, object owner, float value)
	{
		if (field == null || owner == null || field.FieldType != typeof(float))
		{
			return;
		}
		try
		{
			field.SetValue(owner, value);
		}
		catch
		{
		}
	}
}
