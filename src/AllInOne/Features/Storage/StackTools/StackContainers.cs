// Adapted from Goldenrevolver’s Quick Stack Store Sort Trash Restock 1.4.16 (Copyright © Goldenrevolver 2022).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using AllInOne;

namespace QuickStackStore;

internal class AreaStackRestockHelper
{
	internal static bool IsTrueSingleplayer()
	{
		return !ZNet.m_openServer && !ZNet.m_publicServer && (bool)ZNet.instance && ZNet.instance.IsServer() && !ZNet.instance.IsDedicated() && ZNet.instance.GetConnectedPeers().Count == 0;
	}

	private static bool CheckWard(Container container)
	{
		return !container.m_checkGuardStone || PrivateArea.CheckAccess(container.transform.position);
	}

	private static bool CheckContainerPrivacy(Container container, long playerID)
	{
		return container.CheckAccess(playerID);
	}

	private static bool CheckPieceConfigs(Container container)
	{
		if ((bool)container.m_piece)
		{
			return container.m_piece.IsPlacedByPlayer() || QSSConfig.QuickStackRestockConfig.AllowAreaStackingToPhysicalNonPlayerBuiltContainers.Value;
		}
		return container.m_name == "piece_chest_drawer" || QSSConfig.QuickStackRestockConfig.AllowAreaStackingToNonPhysicalContainers.Value;
	}

	internal static bool CanAccess(Container container, Player player)
	{
		if (!AllInOne.Settings.Ready || !player || player != Player.m_localPlayer || player.IsDead() ||
			player.IsTeleporting() || !container || !container.m_nview || !container.m_nview.IsValid() ||
			container.m_inventory == null || container.m_inventory == player.GetInventory()) return false;
		var owner = container.m_nview.GetComponent<Player>();
		return (!owner || owner == player) && CheckContainerPrivacy(container, player.GetPlayerID()) && CheckWard(container);
	}

	// Nearby transfers use the server's stack/restock ranges even when the player
	// happens to stand close enough to open the container normally.
	internal static bool VisitingNearby { get; private set; }

	private static bool MultiUser => AllInOne.MultiUser.ChestModule.Enabled;

	private static bool CanUseNearby(Container container, Player player)
	{
		if (!CanAccess(container, player) || AllInOne.Logistics.StoragePreferences.IsSkipped(container) || container == InventoryGui.instance.m_currentContainer ||
			!CheckPieceConfigs(container) ||
			!AllInOne.MultiUser.ChestModule.AllowsNearby(container.m_nview.GetZDO(), container)) return false;
		if (MultiUser) return container.m_nview.IsOwner() || AllInOne.MultiUser.ChestModule.Shareable(container);
		return (!container.m_wagon || !container.m_wagon.InUse()) &&
			(IsTrueSingleplayer() || !container.transform.root.GetComponentInChildren<Ship>());
	}

	private static Player waiting;
	internal static bool WaitingForOwner => waiting;

	internal static bool WaitForOwner(Player player, float range, Action resume)
	{
		if (MultiUser) return false;
		if (waiting == player) return true;
		var pending = ContainerFinder.FindContainersInRange(player.transform.position, range)
			.Where(c => CanUseNearby(c, player) && !c.m_nview.IsOwner()).ToList();
		if (pending.Count == 0) return false;
		waiting = player;
		player.StartCoroutine(Acquire(player, pending, InventoryGui.instance.m_currentContainer, resume));
		return true;
	}

	private static IEnumerator Acquire(Player player, List<Container> pending, Container opened, Action resume)
	{
		try
		{
			foreach (var container in pending) ChestHandoff.Prefetch(container);
			float deadline = Time.time + 2.8f;
			while (Time.time < deadline && pending.Count != 0)
			{
				yield return null;
				if (!player || player != Player.m_localPlayer || !AllInOne.Settings.Ready ||
					!InventoryGui.instance || InventoryGui.instance.m_currentContainer != opened ||
					player.IsDead() || player.IsTeleporting()) yield break;
				pending.RemoveAll(c => !c || !c.m_nview || !c.m_nview.IsValid() ||
					(c.m_nview.IsOwner() && ChestHandoff.Acquire(c)));
			}
			resume();
		}
		finally { waiting = null; }
	}

	internal static int Visit(Player player, List<Container> containers, Func<Container,int> move)
	{
		int moved = 0;
		foreach (var container in containers)
		{
			if (!CanUseNearby(container, player)) continue;
			if (MultiUser)
			{
				VisitingNearby = true;
				try { moved += move(container); }
				finally { VisitingNearby = false; }
				continue;
			}
			if (!container.m_nview.IsOwner() || !ChestHandoff.Acquire(container)) continue;
			try
			{
				SetNonMUCContainerInUse(container, true);
				moved += move(container);
			}
			finally
			{
				if (container && container.m_nview && container.m_nview.IsValid() && container.m_nview.IsOwner())
					SetNonMUCContainerInUse(container, false);
			}
		}
		player.GetInventory().Changed(false, false);
		return moved;
	}

	internal static void SetNonMUCContainerInUse(Container container, bool isInUse)
	{
		container.m_inUse = isInUse;
		if (QSSConfig.QuickStackRestockConfig.SuppressContainerSoundAndVisuals.Value)
		{
			container.m_nview.GetZDO().Set("InUse", isInUse ? 1 : 0);
		}
		else
		{
			container.SetInUse(isInUse);
		}
		ZDOMan.instance.ForceSendZDO(ZNet.GetUID(), container.m_nview.GetZDO().m_uid);
	}
}

internal class ContainerFinder
{
	internal static readonly List<Container> AllContainers = new();

	public static List<Container> FindContainersInRange(Vector3 point, float range)
	{
		List<Container> list = new List<Container>();
		if (range <= 0f) return list;
		bool trace = QSSConfig.DebugConfig.ShowDebugLogs?.Value != QSSConfig.DebugLevel.Disabled &&
			QSSConfig.DebugConfig.DebugSeverity?.Value == QSSConfig.DebugSeverity.AlsoSpeedTests;
		var stopwatch = trace ? Stopwatch.StartNew() : null;
		float squared = range * range;
		foreach (var container in AllContainers)
		{
			if (container && container.m_nview && container.m_nview.IsValid() && container.m_nview.HasOwner() &&
				(point - container.transform.position).sqrMagnitude < squared) list.Add(container);
		}
		if (trace) Helper.Log($"Found {list.Count} container/s out of {AllContainers.Count} in range in {stopwatch.Elapsed}", QSSConfig.DebugSeverity.AlsoSpeedTests);
		return list;
	}
}

[HarmonyPatch(typeof(Container))]
internal static class PatchContainer
{
	[HarmonyPatch("Awake")]
	[HarmonyPostfix]
	internal static void Awake(Container __instance)
	{
		ContainerFinder.AllContainers.Add(__instance);
	}

	[HarmonyPatch("OnDestroyed")]
	[HarmonyPostfix]
	internal static void OnDestroyed(Container __instance)
	{
		ContainerFinder.AllContainers.Remove(__instance);
	}
}

public static class Helper
{
	internal static void Log(object s, QSSConfig.DebugSeverity debugSeverity = QSSConfig.DebugSeverity.Normal)
	{
		if (debugSeverity > (QSSConfig.DebugConfig.DebugSeverity?.Value ?? QSSConfig.DebugSeverity.Normal))
		{
			return;
		}
		string message = "AllInOne / Quick Stack: " + ((s != null) ? s.ToString() : "null");
		ConfigEntry<QSSConfig.DebugLevel> showDebugLogs = QSSConfig.DebugConfig.ShowDebugLogs;
		if (showDebugLogs != null && showDebugLogs.Value == QSSConfig.DebugLevel.Log)
		{
			UnityEngine.Debug.Log(message);
			return;
		}
		ConfigEntry<QSSConfig.DebugLevel> showDebugLogs2 = QSSConfig.DebugConfig.ShowDebugLogs;
		if (showDebugLogs2 != null && showDebugLogs2.Value == QSSConfig.DebugLevel.Warning)
		{
			UnityEngine.Debug.LogWarning(message);
		}
	}

	internal static void LogO(object s, QSSConfig.DebugLevel OverrideLevel = QSSConfig.DebugLevel.Warning)
	{
		string message = "AllInOne / Quick Stack: " + ((s != null) ? s.ToString() : "null");
		switch (OverrideLevel)
		{
		case QSSConfig.DebugLevel.Log:
			UnityEngine.Debug.Log(message);
			break;
		case QSSConfig.DebugLevel.Warning:
			UnityEngine.Debug.LogWarning(message);
			break;
		}
	}

	internal static int CompareSlotOrder(Vector2i a, Vector2i b)
	{
		int num = -a.y.CompareTo(b.y);
		if (QSSConfig.GeneralConfig.UseTopDownLogicForEverything.Value)
		{
			num *= -1;
		}
		return (num != 0) ? num : a.x.CompareTo(b.x);
	}

	public static Sprite LoadSprite(string path, Rect size, Vector2? pivot = null, int units = 100)
	{
		if (!pivot.HasValue)
		{
			pivot = new Vector2(0.5f, 0.5f);
		}
		Assembly executingAssembly = Assembly.GetExecutingAssembly();
		using Stream manifestResourceStream = executingAssembly.GetManifestResourceStream(path);
		Texture2D texture2D = new Texture2D((int)size.width, (int)size.height, TextureFormat.RGBA32, mipChain: false, linear: true);
		using MemoryStream memoryStream = new MemoryStream();
		manifestResourceStream.CopyTo(memoryStream);
		if (!UiImages.LoadImage(texture2D, memoryStream.ToArray()))
			throw new InvalidDataException($"Cannot decode AllInOne stack image {path}");
		texture2D.Apply();
		return Sprite.Create(texture2D, size, pivot.Value, units);
	}
}
