// Adapted from Chistix Dry Pits 1.0.0 (plugin 0.3.0), with permission.
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.Terrain.Water;

internal static partial class WaterSystem
{
	private static readonly List<ZDO> sectorObjects = new();

	private static void CreateRecordIfNeeded(Binding b, FloodPage page, float now, bool saving = false)
	{
		if (b.Record != null || !page.Authority || !page.PersistDirty || (!saving && (now < b.NextRecordCheck || now - b.LoadedAt < 5f)))
		{
			return;
		}
		b.NextRecordCheck = now + 2f;
		if (ZoneState.Capture(page).Trivial)
		{
			page.PersistDirty = false;
			return;
		}
		Vector2s vector2s = new Vector2s(b.Zx, b.Zz);
		if (!ZNetScene.instance || !ZNetScene.instance.enabled || ZDOMan.instance == null ||
			!ZoneSystem.instance || !ZoneSystem.instance.IsZoneLoaded(vector2s))
		{
			return;
		}
		sectorObjects.Clear();
		ZDOMan.instance.FindSectorObjects(vector2s, new SimulationDistance(0, 0), sectorObjects);
		foreach (ZDO sectorObject in sectorObjects)
		{
			if (sectorObject.GetPrefab() != WaterRecord.PrefabHash) continue;
			sectorObjects.Clear();
			return;
		}
		sectorObjects.Clear();
		GameObject prefab = ZNetScene.instance.GetPrefab(WaterRecord.PrefabHash);
		if (prefab && IsAuthority(b, now))
		{
			UnityEngine.Object.Instantiate(prefab, new Vector3((float)b.Zx * 64f, ZoneSystem.instance.m_waterLevel, (float)b.Zz * 64f), Quaternion.identity);
			Flush(b);
			if (Logging) AllInOnePlugin.Log.LogInfo(string.Format("Saved a new water record for zone ({0}, {1}).", b.Zx, b.Zz));
		}
	}

	internal static void RegisterRecord(WaterRecord record)
	{
		long key = FloodGrid.Key(record.Zx, record.Zz);
		if (records.TryGetValue(key, out var current) && current != record && current != null && current.Valid)
		{
			bool keepCurrent = current.Uid.CompareTo(record.Uid) <= 0;
			WaterRecord duplicate = (keepCurrent ? record : current);
			if (duplicate.Owned)
			{
				duplicates.Add(duplicate);
			}
			if (keepCurrent)
			{
				record.Rejected = true;
				return;
			}
			UnregisterRecord(current);
			current.Rejected = true;
		}
		records[key] = record;
		recordViews[record.View] = record;
		record.Registered = true;
		if (bindings.TryGetValue(key, out var binding))
		{
			binding.Record = record;
			binding.NextTerrainLookup = 0f;
		}
		RecordChanged(record);
	}

	internal static void UnregisterRecord(WaterRecord record)
	{
		if (record.Registered)
		{
			record.Registered = false;
			long key = FloodGrid.Key(record.Zx, record.Zz);
			if (records.TryGetValue(key, out var current) && current == record)
			{
				records.Remove(key);
				Grid.Forget(key);
			}
			if ((object)record.View != null)
			{
				recordViews.Remove(record.View);
			}
			if (bindings.TryGetValue(key, out var binding) && binding.Record == record)
			{
				binding.Record = null;
			}
		}
	}

	internal static void RecordChanged(WaterRecord record)
	{
		if (!record.Registered)
		{
			return;
		}
		byte[] array = record.Read();
		if (array == null || array.Length == 0)
		{
			return;
		}
		var zoneState = ZoneState.Decode(array);
		record.Damaged = zoneState == null;
		if (record.Damaged)
		{
			AllInOnePlugin.Log.LogWarning(string.Format("Could not read the water record for zone ({0}, {1}). Its saved data will be preserved.", record.Zx, record.Zz));
			return;
		}
		// Local writes update the revision in WaterRecord.Write. Every
		// other change is a received snapshot, including an ownership handoff.
		Grid.ApplyRecord(record.Zx, record.Zz, zoneState);
	}

	private static void RemoveDuplicates()
	{
		if (duplicates.Count == 0 || ZNetScene.instance == null)
		{
			return;
		}
		foreach (WaterRecord duplicate in duplicates)
		{
			if (duplicate != null && duplicate.Owned)
			{
				ZNetScene.instance.Destroy(duplicate.gameObject);
			}
		}
		duplicates.Clear();
	}

	private static void Flush(Binding b, bool saving = false)
	{
		if (!Settings.Ready) return;
		var floodPage = Grid.Page(b.Zx, b.Zz);
		if (floodPage == null || !floodPage.Loaded || !floodPage.Authority || !floodPage.PersistDirty) return;
		// Save and unload can precede the normal five-second discovery window.
		// Creation registers the record synchronously and flushes via that view.
		if (saving && Active && !b.Record)
		{
			CreateRecordIfNeeded(b, floodPage, Time.time, saving: true);
			return;
		}
		if (b.Record && !b.Record.Damaged && b.Record.Owned)
		{
			var snapshot = ZoneState.Capture(floodPage);
			b.Record.Write(Utils.Compress(snapshot.Serialize()));
			Grid.Remember(FloodGrid.Key(b.Zx, b.Zz), snapshot);
			floodPage.PersistDirty = false;
		}
	}

	internal static void FlushAll(bool saving = false)
	{
		foreach (var binding in bindings.Values) Flush(binding, saving);
	}

	internal static void BeforeViewReset(ZNetView view)
	{
		if (recordViews.Count != 0 && recordViews.TryGetValue(view, out var value))
		{
			if (bindings.TryGetValue(FloodGrid.Key(value.Zx, value.Zz), out var binding) && binding.Record == value)
			{
				TerrainDomain.FlushSurface(binding.Heightmap);
				Flush(binding);
			}
			UnregisterRecord(value);
		}
	}
}
