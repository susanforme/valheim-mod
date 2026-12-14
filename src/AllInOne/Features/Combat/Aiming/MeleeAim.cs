// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[HarmonyPatch(typeof(Attack), "GetMeleeAttackDir")]
internal static class Patch_Attack_GetMeleeAttackDir_MeleeAim
{
	private static void Postfix(Attack __instance, Humanoid ___m_character, Transform originJoint, ref Vector3 attackDir)
	{
		if (Settings.Ready && AllInOnePlugin.MeleeAimAngle != null)
		{
			float num = Mathf.Clamp(AllInOnePlugin.MeleeAimAngle.Value, 0f, 90f);
			if (!(num <= 0.01f) && !(___m_character == null) && (object)___m_character == Player.m_localPlayer && !(originJoint == null) && (__instance.m_attackType == Attack.AttackType.Horizontal || __instance.m_attackType == Attack.AttackType.Vertical))
			{
				float maxAngle = Mathf.Max(num, __instance.m_maxYAngle);
				attackDir = MeleeAimMath.Direction(___m_character.transform.forward, ___m_character.GetAimDir(originJoint.position), maxAngle, attackDir);
			}
		}
	}
}

internal static class MeleeAimMath
{
	internal static Vector3 Direction(Vector3 forward, Vector3 aim, float maxAngle, Vector3 fallback)
	{
		double num = Math.Sqrt((double)forward.x * (double)forward.x + (double)forward.z * (double)forward.z);
		double num2 = Math.Sqrt((double)aim.x * (double)aim.x + (double)aim.z * (double)aim.z);
		double num3 = Math.Sqrt(num2 * num2 + (double)aim.y * (double)aim.y);
		if (num < 1E-06 || num3 < 1E-06 || double.IsNaN(num) || double.IsInfinity(num) || double.IsNaN(num3) || double.IsInfinity(num3) || float.IsNaN(maxAngle) || float.IsInfinity(maxAngle))
		{
			return fallback;
		}
		double num4 = Math.Max(0.0, Math.Min(90.0, maxAngle)) * Math.PI / 180.0;
		double val = Math.Atan2(aim.y, num2);
		val = Math.Max(0.0 - num4, Math.Min(num4, val));
		double num5 = Math.Cos(val) / num;
		return new Vector3((float)((double)forward.x * num5), (float)Math.Sin(val), (float)((double)forward.z * num5));
	}
}
