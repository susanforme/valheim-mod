// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class AutoDoors
{
	private const float OpenRange = 2.2f;

	private const float CloseRange = 3.8f;

	private const float CheckEvery = 0.15f;

	internal static readonly HashSet<Door> All = new HashSet<Door>();

	private static readonly HashSet<Door> Opened = new HashSet<Door>();

	private static readonly List<Door> Scratch = new List<Door>();

	private static readonly List<Player> Near = new List<Player>();

	private static float _next;

	private static readonly AccessTools.FieldRef<Door, ZNetView> _nview = AccessTools.FieldRefAccess<Door, ZNetView>("m_nview");

	internal static void Poll()
	{
		if (AllInOnePlugin.AutoDoors == null || !AllInOnePlugin.AutoDoors.Value)
		{
			Opened.Clear();
		}
		else
		{
			if (Time.time < _next)
			{
				return;
			}
			_next = Time.time + 0.15f;
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer == null || localPlayer.IsDead() || localPlayer.IsTeleporting() || localPlayer.IsAttached())
			{
				return;
			}
			Vector3 position = localPlayer.transform.position;
			Vector3 velocity = localPlayer.GetVelocity();
			velocity.y = 0f;
			All.RemoveWhere((Door d) => d == null);
			Scratch.Clear();
			foreach (Door item in All)
			{
				ZNetView zNetView = _nview(item);
				if (zNetView == null || !zNetView.IsValid())
				{
					continue;
				}
				Vector3 vector = item.transform.position - position;
				vector.y = 0f;
				float magnitude = vector.magnitude;
				int num = zNetView.GetZDO().GetInt(ZDOVars.s_state);
				if (num == 0 && magnitude < 2.2f && Usable(item) && velocity.magnitude > 0.5f && Vector3.Dot(velocity.normalized, vector.normalized) > 0.5f)
				{
					if (item.Interact(localPlayer, hold: false, alt: false))
					{
						Opened.Add(item);
					}
				}
				else if (num != 0 && Opened.Contains(item) && magnitude > 3.8f)
				{
					Near.Clear();
					Player.GetPlayersInRange(item.transform.position, 3.8f, Near);
					if (Near.Count == 0)
					{
						item.Interact(localPlayer, hold: false, alt: false);
					}
					Scratch.Add(item);
				}
				else if (num == 0 && Opened.Contains(item))
				{
					Scratch.Add(item);
				}
			}
			foreach (Door item2 in Scratch)
			{
				Opened.Remove(item2);
			}
		}
	}

	private static bool Usable(Door d)
	{
		if (d.m_keyItem != null || d.m_canNotBeClosed)
		{
			return false;
		}
		if (d.m_checkGuardStone && !PrivateArea.CheckAccess(d.transform.position, 0f, flash: false))
		{
			return false;
		}
		Piece component = d.GetComponent<Piece>();
		if (component != null)
		{
			return component.IsPlacedByPlayer();
		}
		return false;
	}
}

[HarmonyPatch(typeof(Door), "Awake")]
internal static class Patch_Door_Awake_Auto
{
	private static void Postfix(Door __instance)
	{
		AutoDoors.All.Add(__instance);
	}
}
