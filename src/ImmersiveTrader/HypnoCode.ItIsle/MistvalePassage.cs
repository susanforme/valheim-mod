using System;
using System.Reflection;
using HarmonyLib;
using HypnoCode.Dungeons;
using UnityEngine;

namespace HypnoCode.ItIsle;

internal sealed class MistvalePassage : MonoBehaviour
{
	private RoomState state;

	private string solved;

	private GameObject glow;

	private Transform island;

	private Vector3 exit;

	private Quaternion facing;

	internal Collider ExitTrigger;

	private bool used;

	private static readonly int StructureMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");

	private static readonly int OccupiedMask = StructureMask | LayerMask.GetMask("character", "character_net", "character_noenvhit", "vehicle");

	private static readonly FieldInfo AirAltitude = AccessTools.Field(typeof(Character), "m_maxAirAltitude");

	private static readonly Vector3[] Offsets = new Vector3[4]
	{
		Vector3.zero,
		Vector3.forward * 0.8f,
		Vector3.left * 0.7f,
		Vector3.right * 0.7f
	};

	internal void Init(RoomState room, string solvedKey, GameObject effect, Transform space, Vector3 landing, Quaternion rotation)
	{
		state = room;
		solved = solvedKey;
		glow = effect;
		island = space;
		exit = landing;
		facing = rotation;
	}

	private void Update()
	{
		bool flag = state.Valid && state.GetLong(solved, 0L) != 0;
		if (glow.activeSelf != flag)
		{
			glow.SetActive(flag);
		}
	}

	private void OnTriggerStay(Collider hit)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!used && !(localPlayer == null) && !(hit != localPlayer.GetCollider()) && localPlayer.IsOwner() && !localPlayer.IsDead() && !localPlayer.IsTeleporting() && !localPlayer.IsAttached() && state.Valid && state.GetLong(solved, 0L) != 0L)
		{
			used = true;
			Vector3 vector = island.TransformPoint(exit);
			Quaternion quaternion = island.rotation * facing;
			Vector3 vector2;
			if (!TryLanding(localPlayer.GetCollider(), vector, quaternion, out var landing))
			{
				localPlayer.Message(MessageHud.MessageType.Center, "$msg_portal_blocked");
				Host.DungLog log = Host.Log;
				vector2 = vector;
				log.LogWarning("Mistvale portal: no clear landing near " + vector2.ToString() + "; player stayed at the entrance.");
				return;
			}
			Rigidbody attachedRigidbody = hit.attachedRigidbody;
			attachedRigidbody.position = landing;
			attachedRigidbody.rotation = quaternion;
			attachedRigidbody.linearVelocity = Vector3.zero;
			localPlayer.transform.SetPositionAndRotation(landing, quaternion);
			AirAltitude?.SetValue(localPlayer, landing.y);
			localPlayer.SetLookDir(quaternion * Vector3.forward);
			localPlayer.ResetCloth();
			Host.DungLog log2 = Host.Log;
			string[] array = new string[5]
			{
				"Mistvale portal: player moved from ",
				transform.position.ToString(),
				" to ",
				null,
				null
			};
			vector2 = landing;
			array[3] = vector2.ToString();
			array[4] = ".";
			log2.LogInfo(string.Concat(array));
		}
	}

	private void OnTriggerExit(Collider hit)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null && hit == localPlayer.GetCollider())
		{
			used = false;
		}
	}

	private bool TryLanding(CapsuleCollider capsule, Vector3 aim, Quaternion turn, out Vector3 landing)
	{
		Bounds bounds = capsule.bounds;
		float num = Mathf.Max(bounds.extents.x, bounds.extents.z);
		float num2 = capsule.attachedRigidbody.position.y - bounds.min.y;
		Vector3[] offsets = Offsets;
		foreach (Vector3 vector in offsets)
		{
			if (!Physics.Raycast(aim + turn * vector + Vector3.up * 1.25f, Vector3.down, out var hitInfo, 2.5f, StructureMask, QueryTriggerInteraction.Ignore) || hitInfo.normal.y < 0.7f)
			{
				continue;
			}
			Piece componentInParent = hitInfo.collider.GetComponentInParent<Piece>();
			if (!(componentInParent == null) && Utils.GetPrefabName(componentInParent.gameObject).IndexOf("floor", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				Vector3 vector2 = hitInfo.point + Vector3.up * 0.08f;
				Vector3 start = vector2 + Vector3.up * num;
				Vector3 end = vector2 + Vector3.up * Mathf.Max(num, bounds.size.y - num);
				if (!(ExitTrigger == null) && !ExitTrigger.bounds.Intersects(new Bounds(vector2 + Vector3.up * bounds.extents.y, bounds.size)) && !Physics.CheckCapsule(start, end, num, OccupiedMask, QueryTriggerInteraction.Ignore))
				{
					landing = vector2 + Vector3.up * num2;
					return true;
				}
			}
		}
		landing = default;
		return false;
	}
}
