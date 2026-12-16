using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Dungeons;

[HarmonyPatch(typeof(Character), "UpdateWalking")]
internal static class SlideSteerPatch
{
	private static readonly FieldInfo normalField = AccessTools.Field(typeof(Character), "m_lastGroundNormal");

	private static readonly FieldInfo bodyField = AccessTools.Field(typeof(Character), "m_body");

	private static bool told;

	private static void Postfix(Character __instance)
	{
		try
		{
			if (SlideZone.All.Count == 0 || __instance == null || __instance != Player.m_localPlayer || normalField == null || bodyField == null)
			{
				return;
			}
			SlideZone slideZone = SlideZone.At(__instance.transform.position);
			if (slideZone == null || !__instance.IsOnGround())
			{
				return;
			}
			Vector3 planeNormal = (Vector3)normalField.GetValue(__instance);
			if (planeNormal.y > 0.92f)
			{
				return;
			}
			Rigidbody rigidbody = bodyField.GetValue(__instance) as Rigidbody;
			if (rigidbody == null)
			{
				return;
			}
			Vector3 rhs = Vector3.ProjectOnPlane(Vector3.down, planeNormal);
			if (rhs.sqrMagnitude < 0.0001f)
			{
				return;
			}
			rhs.Normalize();
			Vector3 vector = Vector3.Cross(Vector3.up, rhs);
			vector.y = 0f;
			if (!(vector.sqrMagnitude < 0.0001f))
			{
				vector.Normalize();
				float num = Mathf.Clamp(Vector3.Dot(__instance.GetMoveDir(), vector), -1f, 1f) * slideZone.Steer;
				Vector3 linearVelocity = rigidbody.linearVelocity;
				float num2 = Vector3.Dot(linearVelocity, vector);
				float num3 = 1f - Mathf.Exp((0f - slideZone.Response) * Time.fixedDeltaTime);
				rigidbody.linearVelocity = linearVelocity + vector * ((num - num2) * num3);
				if (!told)
				{
					told = true;
					Host.Log.LogInfo("IT dung slide: steering is on (speed down the slope " + Vector3.Dot(linearVelocity, rhs).ToString("0.0") + " m/s, ground normal " + planeNormal.ToString("0.00") + ").");
				}
			}
		}
		catch (Exception ex)
		{
			Host.Log.LogWarning("IT dung slide: " + ex.Message);
		}
	}
}
