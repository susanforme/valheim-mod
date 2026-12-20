using System.Collections.Generic;
using AllInOne.Planting;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Flora;

// Only consider saved crops as their sector loads. Fresh placements are projected
// before payment. Never enumerate the world, respawn a crop or reset its timers.
[HarmonyPatch(typeof(ZNetScene), "CreateObject")]
internal static class CropRecovery
{
	private static readonly Dictionary<int, bool> RequiresCreator = new();
	private static readonly Queue<(ZDOID Id, float Due, float Until)> Pending = new();
	private static readonly Dictionary<Vector2s, bool> AreaReady = new();
	private static readonly Collider[] Hits = new Collider[16];
	private static readonly int Obstructions = LayerMask.GetMask("piece", "piece_nonsolid", "Default",
		"Default_small", "static_solid", "vehicle", "buildplacement", "plant");

	internal static void ClearTypes() => RequiresCreator.Clear();

	internal static void Register(string seedling, string mature, float respawn)
	{
		RequiresCreator[seedling.GetStableHashCode()] = true;
		// Grow replaces the seedling and loses its creator. Exclude wild seed
		// plants, mushrooms, respawning resources and arbitrary mod prefabs.
		if (respawn <= 0 && seedling is "sapling_carrot" or "sapling_turnip" or "sapling_onion")
			RequiresCreator[mature.GetStableHashCode()] = false;
	}

	internal static void Reset()
	{
		Pending.Clear();
		AreaReady.Clear();
		ClearTypes();
	}

	[HarmonyPostfix]
	internal static void AllInOne_QueueCrop(ZDO zdo, GameObject __result, bool __runOriginal)
	{
		if (!__runOriginal || !__result || !RequiresCreator.ContainsKey(zdo.GetPrefab())) return;
		float now = Time.time;
		Pending.Enqueue((zdo.m_uid, now + 1f, now + 30f));
	}

	internal static void Tick()
	{
		if (Pending.Count == 0 || !ZoneSystem.instance || ZDOMan.instance == null) return;
		float now = Time.time;
		AreaReady.Clear();
		for (int i = 0; i < 8 && Pending.Count > 0 && Pending.Peek().Due <= now; i++)
		{
			var entry = Pending.Dequeue();
			if (Retry(entry.Id) && now < entry.Until)
				Pending.Enqueue((entry.Id, now + 1f, entry.Until));
		}
	}

	private static bool Retry(ZDOID id)
	{
		var record = ZDOMan.instance.GetZDO(id);
		if (record == null || !record.IsValid() || !RequiresCreator.TryGetValue(record.GetPrefab(), out bool planted) ||
			record.GetBool(StaticMembers.PlaceAnywhereHash)) return false;
		long creator = record.GetLong(ZDOVars.s_creator);
		if (planted && creator == 0) return false;
		var crop = ZNetScene.instance.FindInstance(id);
		if (!crop || crop.transform.parent) return false;
		var saved = record.GetPosition();
		var map = Heightmap.FindHeightmap(saved);
		if (!map || map.m_doLateUpdate != 0 || !ZoneSystem.instance.IsZoneLoaded(saved)) return true;
		if (!PlantSurface.TryTerrain(map, saved, out float height)) return false;
		var live = crop.transform.position;
		if (live.x != saved.x || live.z != saved.z) return false;
		// Static objects on other peers do not automatically follow a ZDO move.
		if (Mathf.Abs(saved.y - height) < .05f && live.y - saved.y > .5f)
			crop.transform.position = saved;
		if (!(saved.y - height > .5f) || live.y != saved.y) return false;
		var target = new Vector3(saved.x, height, saved.z);
		if (!map.IsCultivated(target)) return false;
		if (!record.IsOwner()) return true;
		// IsAreaReady scans nine sectors. Share only the streaming check for
		// this tick, and still check collisions and permissions for every plant.
		var zone = ZoneSystem.GetZone(target);
		if (!AreaReady.TryGetValue(zone, out bool ready))
			AreaReady[zone] = ready = ZNetScene.instance.IsAreaReady(target);
		if (!ready) return true;
		if (Location.IsInsideNoBuildLocation(target) || !ClearPath(crop, target, saved) ||
			!WorldAccess.CanChange(target, creator)) return false;
		record.SetPosition(target);
		crop.transform.position = target;
		ZDOMan.instance.ForceSendZDO(id);
		return false;
	}

	private static bool ClearPath(GameObject crop, Vector3 target, Vector3 saved)
	{
		int count = Physics.OverlapCapsuleNonAlloc(target, saved, .16f, Hits, Obstructions, QueryTriggerInteraction.Ignore);
		bool clear = count < Hits.Length;
		for (int i = 0; i < count; i++)
		{
			if (!Hits[i].transform.IsChildOf(crop.transform)) clear = false;
			Hits[i] = null;
		}
		return clear;
	}
}
