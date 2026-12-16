using System;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal static class Travel
{
	internal static Vector3 BackPosition;

	internal static Quaternion BackRotation = Quaternion.identity;

	internal static void GoBack(Player player, Transform room)
	{
		if (room != null)
		{
			DungeonRun.Cleanup(room.position);
		}
		if (DungeonRun.TryBack(player, out var position, out var rotation))
		{
			player.TeleportTo(position, rotation, distantTeleport: true);
			return;
		}
		if (BackPosition != Vector3.zero)
		{
			player.TeleportTo(BackPosition, BackRotation, distantTeleport: false);
			return;
		}
		Vector3 position2 = room.position;
		position2.y = Ground(new Vector3(position2.x, 0f, position2.z)) + 0.5f;
		player.TeleportTo(position2, player.transform.rotation, distantTeleport: false);
	}

	internal static void Entry(RoomTemplateFile template, out Vector3 position, out Quaternion facing)
	{
		position = Vector3.up;
		facing = Quaternion.identity;
		foreach (TemplateObject @object in template.Objects)
		{
			if (string.Equals(@object.Prefab, "testdung_mark_entry", StringComparison.OrdinalIgnoreCase))
			{
				position = @object.Position + Vector3.up * 0.2f;
				facing = @object.Rotation;
				break;
			}
		}
	}

	internal static GameObject Stamp(string name, Vector3 spot, Quaternion turn)
	{
		RoomTemplateFile roomTemplateFile = Blueprints.Find(name);
		if (roomTemplateFile == null)
		{
			return null;
		}
		GameObject gameObject = Spawn("itdung_room", spot, turn);
		if (gameObject == null)
		{
			return null;
		}
		gameObject.GetComponent<ZNetView>().GetZDO().Set("tdr_name", name);
		Entry(roomTemplateFile, out var position, out var facing);
		Vector3 arrive = spot + turn * position;
		Quaternion arriveFacing = turn * facing;
		TemplateRoom component = gameObject.GetComponent<TemplateRoom>();
		if (component != null)
		{
			component.OnBuilt = () =>
			{
				Player localPlayer = Player.m_localPlayer;
				if (localPlayer != null)
				{
					localPlayer.TeleportTo(arrive, arriveFacing, distantTeleport: false);
				}
			};
		}
		else if (Player.m_localPlayer != null)
		{
			Player.m_localPlayer.TeleportTo(arrive, arriveFacing, distantTeleport: false);
		}
		return gameObject;
	}

	internal static float Ground(Vector3 at)
	{
		if (!(ZoneSystem.instance != null) || !ZoneSystem.instance.GetGroundHeight(at, out var height))
		{
			return at.y;
		}
		return height;
	}

	private static GameObject Spawn(string prefabName, Vector3 position, Quaternion rotation)
	{
		GameObject prefab = ZNetScene.instance.GetPrefab(prefabName);
		if (!(prefab != null))
		{
			return null;
		}
		return UnityEngine.Object.Instantiate(prefab, position, rotation);
	}
}
