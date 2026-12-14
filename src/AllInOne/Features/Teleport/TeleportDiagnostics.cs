// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class TeleportDiagnostics
{
	private static readonly float[] ReportAt = new float[2] { 20f, 60f };

	private static readonly AccessTools.FieldRef<Player, bool> _teleporting = AccessTools.FieldRefAccess<Player, bool>("m_teleporting");

	private static readonly AccessTools.FieldRef<Player, bool> _distant = AccessTools.FieldRefAccess<Player, bool>("m_distantTeleport");

	private static readonly AccessTools.FieldRef<Player, float> _timer = AccessTools.FieldRefAccess<Player, float>("m_teleportTimer");

	private static readonly AccessTools.FieldRef<Player, Vector3> _target = AccessTools.FieldRefAccess<Player, Vector3>("m_teleportTargetPos");

	private static int _reports;

	internal static void Check(Player p)
	{
		if (p == null || p != Player.m_localPlayer)
		{
			return;
		}
		if (!_teleporting(p) || !_distant(p))
		{
			_reports = 0;
			return;
		}
		float num = _timer(p);
		if (_reports >= ReportAt.Length || num < ReportAt[_reports])
		{
			return;
		}
		_reports++;
		try
		{
			AllInOnePlugin.Log.LogWarning(Describe(_target(p), num));
		}
		catch (Exception ex)
		{
			AllInOnePlugin.Log.LogWarning("Teleport diagnostics failed: " + ex.Message);
		}
	}

	private static string Describe(Vector3 target, float timer)
	{
		StringBuilder stringBuilder = new StringBuilder("Teleport still loading after ").Append(Mathf.RoundToInt(timer)).Append(" s. version ").Append("41")
			.Append(", role ")
			.Append((ZNet.instance == null) ? "unknown" : (ZNet.instance.IsServer() ? "host or single player" : "client"))
			.Append(", loading screen setting ")
			.Append((AllInOnePlugin.TeleportLoadSeconds != null) ? AllInOnePlugin.TeleportLoadSeconds.Value.ToString("0.#") : "?")
			.Append(" s, target ")
			.Append(target.ToString("F0"));
		if (ZoneSystem.instance == null || ZNetScene.instance == null || ZDOMan.instance == null)
		{
			return stringBuilder.ToString();
		}
		Vector2s zone = ZoneSystem.GetZone(target);
		stringBuilder.Append(", zone loaded ").Append(ZoneSystem.instance.IsZoneLoaded(zone));
		List<ZDO> list = new List<ZDO>();
		ZDOMan.instance.FindSectorObjects(zone, new SimulationDistance(1, 0), list);
		Dictionary<int, int> dictionary = new Dictionary<int, int>();
		int num = 0;
		foreach (ZDO item in list)
		{
			if (ZNetScene.instance.IsPrefabZDOValid(item) && !ZNetScene.instance.FindInstance(item))
			{
				dictionary.TryGetValue(item.GetPrefab(), out var value);
				dictionary[item.GetPrefab()] = value + 1;
				num++;
			}
		}
		stringBuilder.Append(", objects in range ").Append(list.Count).Append(", not yet created ")
			.Append(num);
		foreach (KeyValuePair<int, int> item2 in dictionary.OrderByDescending((KeyValuePair<int, int> x) => x.Value).Take(10))
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(item2.Key);
			stringBuilder.Append(", ").Append((prefab != null) ? prefab.name : item2.Key.ToString()).Append(" x")
				.Append(item2.Value);
		}
		return stringBuilder.ToString();
	}
}

[HarmonyPatch(typeof(Player), "UpdateTeleport")]
internal static class Patch_Player_UpdateTeleport_Diagnostics
{
	private static void Prefix(Player __instance)
	{
		TeleportDiagnostics.Check(__instance);
	}
}
