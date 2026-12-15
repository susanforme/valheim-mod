using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Warrior_Glory;

internal static class DirectionalTrailFix
{
	private sealed class TrailState
	{
		internal Vector3 PreviousTrailDirection;
		internal bool HasPreviousDirection;
		internal Vector3 OriginalBasePosition;
		internal Vector3 OriginalTipPosition;
		internal bool PositionsModified;
	}

	[HarmonyPatch(typeof(MeleeWeaponTrail), "CustomFixedUpdate")]
	private static class MeleeWeaponTrail_CustomFixedUpdate_Patch
	{
		private static readonly AccessTools.FieldRef<MeleeWeaponTrail, Transform> BaseRef = AccessTools.FieldRefAccess<MeleeWeaponTrail, Transform>("_base");
		private static readonly AccessTools.FieldRef<MeleeWeaponTrail, Transform> TipRef = AccessTools.FieldRefAccess<MeleeWeaponTrail, Transform>("_tip");
		private static void Prefix(MeleeWeaponTrail __instance)
		{
			if (__instance == null || !ManagedTrails.Contains(__instance))
			{
				return;
			}
			Transform transform = BaseRef(__instance);
			Transform transform2 = TipRef(__instance);
			if (transform == null || transform2 == null)
			{
				return;
			}
			if (!States.TryGetValue(__instance, out var value))
			{
				value = new TrailState();
				States.Add(__instance, value);
			}
			value.PositionsModified = false;
			Vector3 position = transform.position;
			Vector3 position2 = transform2.position;
			Vector3 vector = position2 - position;
			float sqrMagnitude = vector.sqrMagnitude;
			if (sqrMagnitude < 1E-06f)
			{
				return;
			}
			float num = Mathf.Sqrt(sqrMagnitude);
			Vector3 vector2 = vector / num;
			if (!value.HasPreviousDirection)
			{
				value.PreviousTrailDirection = vector2;
				value.HasPreviousDirection = true;
				return;
			}
			Vector3 previousTrailDirection = value.PreviousTrailDirection;
			if (previousTrailDirection.sqrMagnitude < 1E-06f)
			{
				value.PreviousTrailDirection = vector2;
				return;
			}
			previousTrailDirection.Normalize();
			float num2 = Vector3.Angle(previousTrailDirection, vector2);
			if (num2 <= 2f)
			{
				value.PreviousTrailDirection = vector2;
				return;
			}
			Vector3 vector3;
			if (num2 <= 9f)
			{
				vector3 = vector2;
			}
			else
			{
				float t = 9f / num2;
				vector3 = Vector3.Slerp(previousTrailDirection, vector2, t);
				vector3.Normalize();
			}
			value.PreviousTrailDirection = vector3;
			if (!(num2 <= 9f))
			{
				Vector3 vector4 = (position + position2) * 0.5f;
				float num3 = num * 0.5f;
				Vector3 position3 = vector4 - vector3 * num3;
				Vector3 position4 = vector4 + vector3 * num3;
				value.OriginalBasePosition = position;
				value.OriginalTipPosition = position2;
				transform.position = position3;
				transform2.position = position4;
				value.PositionsModified = true;
			}
		}

		private static void Postfix(MeleeWeaponTrail __instance)
		{
			if (!(__instance == null) && States.TryGetValue(__instance, out var value) && value.PositionsModified)
			{
				Transform transform = BaseRef(__instance);
				Transform transform2 = TipRef(__instance);
				if (transform != null)
				{
					transform.position = value.OriginalBasePosition;
				}
				if (transform2 != null)
				{
					transform2.position = value.OriginalTipPosition;
				}
				value.PositionsModified = false;
			}
		}
	}

	private static readonly HashSet<string> ManagedPrefabs = new HashSet<string>(StringComparer.Ordinal)
	{
		"SaberCaptain_DO", "SaberEmir_DO", "KatanaHeavyBronze_DO", "KatanaHeavySilver_DO", "KatanaHeavyBlackmetal_DO", "KatanaHeavyPetal_DO", "KatanaHeavyFlametal_DO", "ClawDualBoneDO", "ClawDualIronDO", "ClawDualSilverDO",
		"ClawDualBlackmetalDO", "ClawDualFlametalDO"
	};
	private const float MaxDirectionChangePerUpdate = 9f;
	private const float CorrectionStartAngle = 2f;
	private const float MinimumBladeLengthSqr = 1E-06f;
	private static readonly HashSet<MeleeWeaponTrail> ManagedTrails = new HashSet<MeleeWeaponTrail>();
	private static readonly Dictionary<MeleeWeaponTrail, TrailState> States = new Dictionary<MeleeWeaponTrail, TrailState>();
	internal static void RegisterVisual(GameObject visual, string prefabName)
	{
		if (visual == null || string.IsNullOrEmpty(prefabName) || !ManagedPrefabs.Contains(prefabName))
		{
			return;
		}
		MeleeWeaponTrail[] componentsInChildren = visual.GetComponentsInChildren<MeleeWeaponTrail>(includeInactive: true);
		foreach (MeleeWeaponTrail meleeWeaponTrail in componentsInChildren)
		{
			if (!(meleeWeaponTrail == null))
			{
				ManagedTrails.Add(meleeWeaponTrail);
				if (!States.ContainsKey(meleeWeaponTrail))
				{
					States.Add(meleeWeaponTrail, new TrailState());
				}
			}
		}
	}

	internal static void UnregisterVisual(GameObject visual)
	{
		if (visual == null)
		{
			return;
		}
		MeleeWeaponTrail[] componentsInChildren = visual.GetComponentsInChildren<MeleeWeaponTrail>(includeInactive: true);
		foreach (MeleeWeaponTrail meleeWeaponTrail in componentsInChildren)
		{
			if (!(meleeWeaponTrail == null))
			{
				ManagedTrails.Remove(meleeWeaponTrail);
				States.Remove(meleeWeaponTrail);
			}
		}
	}
}
