// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class PlantRemovalPolicy
{
	private static bool Finite(float n)
	{
		if (!float.IsNaN(n))
		{
			return !float.IsInfinity(n);
		}
		return false;
	}

	internal static bool InReach(Vector3 position, Vector3 eye, float reach)
	{
		float sqrMagnitude = (position - eye).sqrMagnitude;
		if (Finite(sqrMagnitude) && Finite(reach) && reach > 0f)
		{
			return (double)sqrMagnitude < (double)reach * (double)reach;
		}
		return false;
	}

	internal static float Score(Vector3 position, Vector3 aim, Vector3 eye, float reach, bool terrain, bool picked)
	{
		float sqrMagnitude = (position - aim).sqrMagnitude;
		if (!(terrain || picked) || !Finite(sqrMagnitude) || !(sqrMagnitude <= 1f) || !InReach(position, eye, reach))
		{
			return float.PositiveInfinity;
		}
		return sqrMagnitude;
	}

	internal static bool RemovalPending(float now, float pressed)
	{
		if (Finite(now) && Finite(pressed) && now >= pressed)
		{
			return now - pressed < 0.2f;
		}
		return false;
	}
}

internal static class PlantRemovalTarget
{
	private static readonly AccessTools.FieldRef<Player, int> RemoveMask = AccessTools.FieldRefAccess<Player, int>("m_removeRayMask");

	private static readonly AccessTools.FieldRef<ZNetScene, Dictionary<ZDO, ZNetView>> Instances = AccessTools.FieldRefAccess<ZNetScene, Dictionary<ZDO, ZNetView>>("m_instances");

	private static readonly AccessTools.FieldRef<Player, float> RemovePressed = AccessTools.FieldRefAccess<Player, float>("m_removePressedTime");

	internal static void FixRemovalHover(Player player, ref Piece result)
	{
		if (!Flora.PluginUtils.HoldingCultivator || player != Player.m_localPlayer || !player.InPlaceMode() || !PlantRemovalPolicy.RemovalPending(Time.time, RemovePressed(player)))
		{
			return;
		}
		Pickable pickable = FindTarget(player);
		if (!(pickable == null))
		{
			Piece piece = pickable.GetComponent<Piece>();
			if (piece != null)
			{
				result = piece;
			}
		}
	}

	internal static Pickable FindTarget(Player player)
	{
		if (player != Player.m_localPlayer || GameCamera.instance == null || ZNetScene.instance == null)
		{
			return null;
		}
		int num = LayerMask.NameToLayer("item");
		if (num < 0)
		{
			return null;
		}
		int num2 = RemoveMask(player);
		Transform transform = GameCamera.instance.transform;
		if (!Physics.Raycast(transform.position, transform.forward, out var hitInfo, 50f, num2 | (1 << num), QueryTriggerInteraction.Ignore) || !PlantRemovalPolicy.InReach(hitInfo.point, player.m_eye.position, player.m_maxPlaceDistance))
		{
			return null;
		}
		Pickable pickable = hitInfo.collider.GetComponentInParent<Pickable>();
		if (pickable != null)
		{
			if (!Planted(pickable) || !PlantRemovalPolicy.InReach(pickable.transform.position, player.m_eye.position, player.m_maxPlaceDistance))
			{
				return null;
			}
		}
		else
		{
			bool flag = hitInfo.collider.GetComponent<Heightmap>() != null;
			if (!flag && hitInfo.collider.GetComponentInParent<Piece>() == null)
			{
				return null;
			}
			pickable = Closest(hitInfo.point, player, transform.position, num2, flag);
		}
		return pickable;
	}

	private static bool Planted(Pickable pickable)
	{
		ZNetView component = pickable.GetComponent<ZNetView>();
		if (component != null)
		{
			return PlantEverything.IsPlantedZdo(component.GetZDO());
		}
		return false;
	}

	private static Pickable Closest(Vector3 aim, Player player, Vector3 camera, int mask, bool terrain)
	{
		Pickable result = null;
		float num = float.PositiveInfinity;
		foreach (KeyValuePair<ZDO, ZNetView> item in Instances(ZNetScene.instance))
		{
			if (!PlantEverything.IsPlantedZdo(item.Key) || item.Value == null)
			{
				continue;
			}
			Pickable component = item.Value.GetComponent<Pickable>();
			if (component == null)
			{
				continue;
			}
			Vector3 position = component.transform.position;
			float num2 = PlantRemovalPolicy.Score(position, aim, player.m_eye.position, player.m_maxPlaceDistance, terrain, component.GetPicked());
			if (!(num2 >= num))
			{
				Vector3 vector = position + Vector3.up * 0.1f - camera;
				float magnitude = vector.magnitude;
				if (!(magnitude > 0.05f) || !Physics.Raycast(camera, vector / magnitude, magnitude - 0.05f, mask, QueryTriggerInteraction.Ignore))
				{
					result = component;
					num = num2;
				}
			}
		}
		return result;
	}
}

[HarmonyPatch(typeof(Player), "GetHoveringPiece")]
internal static class Patch_Player_PlantRemovalHover
{
	private static void Postfix(Player __instance, ref Piece __result)
	{
		PlantRemovalTarget.FixRemovalHover(__instance, ref __result);
	}
}
