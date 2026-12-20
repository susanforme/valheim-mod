using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.Config;

[HarmonyPatch]
internal static class ServerConfigSession
{
	private static readonly Dictionary<string, Action> Required = new(StringComparer.Ordinal);
	private static readonly HashSet<string> Received = new(StringComparer.Ordinal);
	private static float deadline;
	private static bool failed;
	private static bool pendingNotice;

	internal static void Require(string file, Action restore) => Required[file] = restore;

	internal static bool FromServer(long sender) =>
		ZNet.instance && !ZNet.instance.IsServer() && ZNet.instance.GetServerPeer()?.m_uid == sender;

	internal static bool Apply(long sender, string file, Action initialize)
	{
		if (failed || !FromServer(sender) || !Required.ContainsKey(file)) return false;
		try
		{
			initialize();
			Received.Add(file);
			return true;
		}
		catch (Exception ex)
		{
			Fail($"Cannot apply {file}: {ex}");
			return false;
		}
	}

	// Jötunn delivers each file via a separate, potentially fragmented RPC.
	// A connected peer alone doesn't imply that the entire snapshot is usable.
	[HarmonyPrefix, HarmonyPatch(typeof(Game), "FindSpawnPoint")]
	internal static bool EpicLoot_WaitForConfig()
	{
		if (!ZNet.instance || ZNet.instance.IsServer()) return true;
		if (failed) return false;
		if (Received.Count == Required.Count) return true;
		if (ZNet.instance.GetServerPeer() == null) return false;
		if (deadline == 0f) deadline = Time.realtimeSinceStartup + 60f;
		else if (Time.realtimeSinceStartup >= deadline)
			Fail($"Timed out waiting for server files ({Received.Count}/{Required.Count}).");
		return false;
	}

	private static void Fail(string reason)
	{
		failed = true;
		pendingNotice = true;
		EpicLoot.LogErrorForce("Epic Loot configuration sync failed. Disconnecting. " + reason);
		ZNet.instance.GetServerPeer()?.m_socket?.Close();
	}

	// The disconnect panel appears after the world and its ZNet are gone.
	[HarmonyPostfix, HarmonyPatch(typeof(FejdStartup), "ShowConnectError")]
	internal static void EpicLoot_ShowSyncError(FejdStartup __instance)
	{
		if (!pendingNotice) return;
		pendingNotice = false;
		__instance.m_connectionFailedPanel.SetActive(true);
		__instance.m_connectionFailedError.text = Localization.instance.Localize("$el_config_sync_failed");
	}

	internal static void End()
	{
		bool restore = failed || Received.Count > 0;
		deadline = 0f;
		failed = false;
		Received.Clear();
		if (restore)
			foreach (var loadLocal in Required.Values) loadLocal();
	}
}
