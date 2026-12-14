// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class FastTeleport
{
	internal const float VanillaWait = 8f;

	private const float Settle = 1f;

	private const float Near = 150f;

	private static readonly AccessTools.FieldRef<Player, bool> _teleporting = AccessTools.FieldRefAccess<Player, bool>("m_teleporting");

	private static readonly AccessTools.FieldRef<Player, bool> _distant = AccessTools.FieldRefAccess<Player, bool>("m_distantTeleport");

	private static readonly AccessTools.FieldRef<Player, float> _timer = AccessTools.FieldRefAccess<Player, float>("m_teleportTimer");

	private static readonly AccessTools.FieldRef<Player, Vector3> _target = AccessTools.FieldRefAccess<Player, Vector3>("m_teleportTargetPos");

	private static readonly AccessTools.FieldRef<ZNet, float> _periodicSend = AccessTools.FieldRefAccess<ZNet, float>("m_periodicSendTimer");

	private static float _lastNewNearTarget = -100f;

	private static float _movedAt = -1f;

	private static bool IsClient
	{
		get
		{
			if (ZNet.instance != null)
			{
				return !ZNet.instance.IsServer();
			}
			return false;
		}
	}

	private static float Wait
	{
		get
		{
			if (AllInOnePlugin.TeleportLoadSeconds == null)
			{
				return 8f;
			}
			return Mathf.Clamp(AllInOnePlugin.TeleportLoadSeconds.Value, 2f, 8f);
		}
	}

	private static bool Active(Player p)
	{
		if (p != null && p == Player.m_localPlayer && _teleporting(p))
		{
			return _distant(p);
		}
		return false;
	}

	internal static void OnNewZdo(Vector3 pos)
	{
		if (Wait >= 7.99f)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (Active(localPlayer))
		{
			Vector3 vector = pos - _target(localPlayer);
			vector.y = 0f;
			if (vector.sqrMagnitude < 22500f)
			{
				_lastNewNearTarget = Time.time;
			}
		}
	}

	internal static void BeforeUpdate(Player p, float dt)
	{
		float wait = Wait;
		if (wait >= 7.99f || !Active(p))
		{
			if (p == Player.m_localPlayer)
			{
				_movedAt = -1f;
			}
			return;
		}
		float num = _timer(p);
		if (!(num + dt <= wait) && !(num >= 8f) && (!IsClient || (!(_movedAt < 0f) && !(Time.time - _movedAt < 1f) && !(Time.time - _lastNewNearTarget < 1f))) && !(ZNetScene.instance == null) && ZNetScene.instance.IsAreaReady(_target(p)))
		{
			_timer(p) = 8f;
		}
	}

	internal static void AfterUpdate(Player p)
	{
		if (!(_movedAt >= 0f) && !(Wait >= 7.99f) && Active(p) && !(_timer(p) <= 2f))
		{
			_movedAt = Time.time;
			_lastNewNearTarget = -100f;
			if (IsClient)
			{
				ZNet.instance.SetReferencePosition(p.transform.position);
				_periodicSend(ZNet.instance) = 2f;
			}
		}
	}
}

[HarmonyPatch(typeof(Player), "UpdateTeleport")]
internal static class Patch_Player_UpdateTeleport_Fast
{
	private static void Prefix(Player __instance, float dt)
	{
		FastTeleport.BeforeUpdate(__instance, dt);
	}

	private static void Postfix(Player __instance)
	{
		FastTeleport.AfterUpdate(__instance);
	}
}

[HarmonyPatch(typeof(ZDOMan), "CreateNewZDO", new Type[]
{
	typeof(ZDOID),
	typeof(Vector3),
	typeof(int)
})]
internal static class Patch_ZDOMan_CreateNewZDO_Fast
{
	private static void Postfix(Vector3 position)
	{
		FastTeleport.OnNewZdo(position);
	}
}
