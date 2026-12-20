// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class ContainerScanner
{
	private static readonly ContainerIndex<Container> Index = new(static box =>
	{
		if (!box) return (float.NaN, float.NaN);
		var point = box.transform.position;
		return (point.x, point.z);
	}, static box => box && box.TryGetComponent<WearNTear>(out var wear) && wear.m_staticPosition &&
		wear.m_piece && !box.GetComponentInParent<Rigidbody>() && !box.GetComponentInParent<ZSyncTransform>() &&
		!box.GetComponentInParent<Ship>() && !box.GetComponentInParent<Vagon>());

	internal static IReadOnlyList<Container> All => Index.All;
	internal static void Register(Container box) => Index.Add(box);
	internal static void Remove(Container box) => Index.Remove(box);
	internal static void Reset() => Index.Reset();
	internal static void Prune()
	{
		Index.Advance(Time.frameCount);
		Index.Prune(static box => !box);
	}
	internal static void Invalidate() => Index.Invalidate();

	internal static Container Resolve(ZDOID id)
	{
		var scene = ZNetScene.instance;
		var obj = scene ? scene.FindInstance(id) : null;
		var box = obj ? obj.GetComponentInChildren<Container>(true) : null;
		return box && box.m_nview && box.m_nview.IsValid() && box.m_nview.GetZDO().m_uid == id ? box : null;
	}

	// Only a broad phase. Never retain or mutate this list. Each operation must
	// still check the exact radius, current actor and its own container rules.
	internal static List<Container> Candidates(Vector3 center, float range)
	{
		using var sample = PerformanceMetrics.Measure(WorkKind.Containers);
		var boxes = Index.Candidates(center.x, center.z, range, Time.frameCount, PerformanceMetrics.Enabled);
		if (PerformanceMetrics.Enabled) PerformanceMetrics.Count(WorkKind.Containers, boxes.Count, Index.CacheHit ? 1 : 0);
		return boxes;
	}

	// Local-player reads. Server/AI actions supply their own validated identity
	// and must check unloaded wards as well when acting on remote ZDOs.
	internal static bool CanAccess(Container box, long playerId)
	{
		if (!Settings.Ready || playerId == 0 || !box || box.m_loading || !box.m_nview ||
			!box.m_nview.IsValid() || box.GetInventory() == null) return false;
		var record = box.m_nview.GetZDO();
		return !record.GetBool(SaveKeys.ChestIgnore) && !MultiUser.ChestRequests.Blocked(record) &&
			ContainerAccess.AllowsLive(box, playerId) && (!box.m_checkGuardStone || WardAccess.Allows(box.transform.position, playerId));
	}

	internal static List<Container> GetNearby(Vector3 center, float range)
	{
		var result = new List<Container>(NearbyForPlayer(center, range, false));
		if (result.Count > 1) result.Sort((a, b) =>
			(a.transform.position - center).sqrMagnitude.CompareTo((b.transform.position - center).sqrMagnitude));
		return result;
	}

	// Each read gets an independent traversal. No shared mutable result or
	// cached permissions between the warehouse, signs and recipe tracker.
	internal static IEnumerable<Container> GetNearbyWithOpen(Vector3 center, float range) =>
		NearbyForPlayer(center, range, true);

	private static IEnumerable<Container> NearbyForPlayer(Vector3 center, float range, bool allowOpen)
	{
		if (!Settings.Ready || Settings.Dedicated || !Player.m_localPlayer) yield break;
		long player = Player.m_localPlayer.GetPlayerID();
		float squared = range * range;
		foreach (var box in Candidates(center, range))
		{
			if (!box || !((box.transform.position - center).sqrMagnitude <= squared) ||
				!CanAccess(box, player) || !allowOpen && IsOpen(box) ||
				box.GetComponentInParent<Incinerator>() || box.GetComponentInParent<TombStone>() ||
				box.m_defaultItems?.m_drops?.Count > 0) continue;
			yield return box;
		}
	}

	internal static bool IsOpen(Container box)
	{
		if (!box) return false;
		var view = box.m_nview;
		return box.IsInUse() || view && view.IsValid() && view.GetZDO().GetInt(ZDOVars.s_inUse) == 1;
	}

	internal static ZNetView GetNView(Container box) => box ? box.m_nview : null;

	internal static void Refresh(Container box)
	{
		if (box && box.m_nview && box.m_nview.IsValid()) box.Load();
	}

	internal static void Save(Container box) => box.Save();
}

[HarmonyPatch]
internal static class Patch_Container_Awake_Register
{
	[HarmonyPostfix, HarmonyPatch(typeof(Container), "Awake")]
	private static void Register(Container __instance)
	{
		if (__instance) ContainerScanner.Register(__instance);
	}

	[HarmonyPrefix, HarmonyPatch(typeof(Container), "OnDestroyed")]
	private static void Remove(Container __instance)
	{
		if (__instance) ContainerScanner.Remove(__instance);
	}
}
