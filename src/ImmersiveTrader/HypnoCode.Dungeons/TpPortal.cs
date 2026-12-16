using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal sealed class TpPortal : MonoBehaviour
{
	internal TpRoom Net;

	internal string To = "";

	private static float lastUse = -10f;

	private static readonly FieldInfo timer = AccessTools.Field(typeof(Player), "m_teleportTimer");

	private void Update()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead() || localPlayer.IsTeleporting() || Net == null || Time.time - lastUse < 2f)
		{
			return;
		}
		Vector3 vector = transform.InverseTransformPoint(localPlayer.transform.position);
		if (Mathf.Abs(vector.x) > 1.4f || vector.y < -0.6f || vector.y > 3.4f || vector.z < -0.8f || vector.z > 0.9f || !Net.Spots.TryGetValue(To, out var value))
		{
			return;
		}
		Vector3 pos = Net.transform.TransformPoint(value.Key);
		Quaternion rot = Net.transform.rotation * value.Value;
		if (!localPlayer.TeleportTo(pos, rot, distantTeleport: false))
		{
			return;
		}
		lastUse = Time.time;
		try
		{
			if (timer != null)
			{
				timer.SetValue(localPlayer, 1f);
			}
		}
		catch (Exception)
		{
		}
	}
}
