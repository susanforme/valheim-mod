using System.Collections.Generic;

namespace Magic_Supremacy;

// Server main thread only. A ZNetView can unload and ZDO instances are pooled.
// Retain IDs, never the ZDOs or the enumerator of a live sector across frames.
internal sealed class RikoWorldIndex
{
	private const int SectorsPerUpdate = 4096;
	private const int ObjectsPerUpdate = 2048;
	private const float RefreshSeconds = 90f;
	private readonly HashSet<int> prefabs = new();
	private readonly HashSet<ZDOID> ids = new();
	private ZDOMan world;
	private List<ZDO>[] sectors;
	private int next;
	private float refreshAt;
	private bool ready;

	internal bool Active => world != null;
	internal bool HasCandidates => ready && ids.Count != 0;
	internal bool Scanning => sectors != null && next < sectors.Length;

	internal void Register(string prefab) => prefabs.Add(prefab.GetStableHashCode());

	internal void Reset()
	{
		world = null;
		sectors = null;
		ids.Clear();
		ready = false;
		next = 0;
		refreshAt = 0;
	}

	internal void Observe(ZDO zdo)
	{
		if (Active && zdo != null && prefabs.Contains(zdo.GetPrefab()))
			ids.Add(zdo.m_uid);
	}

	// A refresh only adds candidates. It cannot overwrite a spawn observed
	// after its sector was visited. Only discard IDs after checking the live map.
	internal bool Advance(ZDOMan manager, float now)
	{
		if (world != manager || sectors != manager.m_objectsBySector)
		{
			Reset();
			world = manager;
			sectors = manager.m_objectsBySector;
		}
		if (sectors == null || sectors.Length == 0) return false;
		if (next == sectors.Length)
		{
			if (now < refreshAt) return true;
			next = 0;
		}

		// Finish one sector atomically: removing an item between updates must
		// not shift an unvisited record behind an intra-sector cursor.
		int end = System.Math.Min(next + SectorsPerUpdate, sectors.Length);
		int remaining = ObjectsPerUpdate;
		while (next < end && remaining > 0)
		{
			var objects = sectors[next++];
			if (objects == null) continue;
			foreach (var zdo in objects) Observe(zdo);
			remaining -= objects.Count;
		}
		if (next == sectors.Length)
		{
			// Match the game's extra portal buckets, without double counting
			// records already seen in sector zero or another bucket.
			foreach (var bucket in manager.m_portalObjects.Values)
				foreach (var zdo in bucket) Observe(zdo);
			ids.RemoveWhere(Stale);
			refreshAt = now + RefreshSeconds;
			ready = true;
		}
		return ready;
	}

	private bool Stale(ZDOID id)
	{
		var zdo = world.GetZDO(id);
		return zdo == null || !zdo.IsValid() || !prefabs.Contains(zdo.GetPrefab());
	}

	// Snapshot before invoking any code that may destroy or register objects.
	// Killed records are still needed by the delayed removal and TTL checks.
	internal void Collect(string prefab, List<ZDO> results)
	{
		results.Clear();
		if (!ready) return;
		int hash = prefab.GetStableHashCode();
		foreach (var id in ids)
		{
			var zdo = world.GetZDO(id);
			if (zdo != null && zdo.IsValid() && zdo.m_uid == id && zdo.GetPrefab() == hash)
				results.Add(zdo);
		}
	}

	internal int Alive(string prefab, List<ZDO> results)
	{
		if (!ready) return int.MaxValue;
		Collect(prefab, results);
		int count = 0;
		foreach (var zdo in results)
			if (zdo.GetInt("MS_Riko_Killed") != 1) count++;
		results.Clear();
		return count;
	}
}
