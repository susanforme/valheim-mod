// Adapted from Chistix Dry Pits 1.0.0 (plugin 0.3.0), with permission.
using AllInOne.Terrain.Caves.Voxels;
using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne.Terrain.Water;

internal static partial class WaterSystem
{
	private static ConfigEntry<bool> enabled, verbose;
	private static ConfigEntry<float> fillSpeed;
	internal static bool Active => DungeonVolumes.Active;
	private static bool Logging => verbose.Value && AllInOnePlugin.Log.InfoEnabled;

	internal static void Initialize()
	{
		enabled = ExtensionSettings.Bind("DryPits", "General", "Enabled", true);
		fillSpeed = ExtensionSettings.Bind("DryPits", "Water", "FillSpeedMultiplier", 1f, new AcceptableValueRange<float>(0f, 10f));
		verbose = ExtensionSettings.Bind("DryPits", "Debug", "VerboseLog", false, local: true);
	}

	private sealed class Binding
	{
		internal readonly int Zx;
		internal readonly int Zz;

		internal readonly Heightmap Heightmap;
		internal WaterSurfaceView View;

		internal readonly float LoadedAt;
		internal WaterRecord Record;

		internal ZNetView Terrain;
		internal int ShownRevision = -1;

		internal float NextVisual;
		internal float NextTerrainLookup;

		internal float NextRecordCheck;
		internal bool WasCustom;

		private BoxCollider trigger;
		private Vector3 originalSize, originalCenter;
		private float raisedTo;

		// Floating and swimming are trigger-driven, also on a headless owner.
		// Only extend the existing water trigger when a high branch needs it.
		internal void FitTrigger(float peak)
		{
			if (peak <= 0f)
			{
				if (trigger && raisedTo > 0f)
				{
					trigger.center = originalCenter;
					trigger.size = originalSize;
				}
				raisedTo = 0f;
				return;
			}
			if (peak <= raisedTo || !Heightmap) return;
			if (!trigger)
			{
				var root = Heightmap.transform.parent;
				var volume = root ? root.GetComponentInChildren<WaterVolume>(true) : null;
				if (!volume || volume.m_heightmap != Heightmap) return;
				var candidate = volume.GetComponent<BoxCollider>();
				if (!candidate || !candidate.isTrigger) return;
				trigger = candidate;
				originalSize = trigger.size;
				originalCenter = trigger.center;
			}
			raisedTo = Mathf.Ceil(peak) + 2f;
			float extra = ZoneSystem.instance.m_waterLevel + raisedTo - trigger.bounds.max.y;
			if (extra <= 0f) return;
			var growth = Vector3.up * (extra / Mathf.Max(.001f, trigger.transform.lossyScale.y));
			trigger.size += growth;
			trigger.center += growth * .5f;
		}

		internal Binding(int zx, int zz, Heightmap heightmap, float now)
		{
			Zx = zx;
			Zz = zz;
			Heightmap = heightmap;
			LoadedAt = now;
		}
	}

	internal static readonly FloodGrid Grid = new();
	internal static bool QueryActive;

	internal static bool HasMesh(Heightmap hm) => QueryActive && hm && zoneOf.TryGetValue(hm, out long key)
		&& bindings.TryGetValue(key, out var binding) && binding.View?.Shown == true;

	private static readonly Dictionary<long, Binding> bindings = new();
	private static readonly TerrainVisualQueue<Binding> visuals = new(RefreshVisual);

	private static readonly Dictionary<Heightmap, long> zoneOf = new();

	private static readonly Dictionary<Heightmap, float[]> baseHeights = new();

	private static readonly Dictionary<long, WaterRecord> records = new();

	private static readonly Dictionary<ZNetView, WaterRecord> recordViews = new();

	private static readonly List<WaterRecord> duplicates = new();
	private static readonly float[] groundBuffer = new float[FloodPage.Count];

	private static readonly float[] originalBuffer = new float[FloodPage.Count];
	private static World checkedWorld;

	private static bool worldAllowed;
	private static bool suspended;

	private static float nextFlush;

	private static bool WorldAllowed()
	{
		if (!ZNet.instance || ZNet.instance.HaveStopped || !ZoneSystem.instance || WorldGenerator.instance == null)
		{
			return false;
		}
		World world = WorldGenerator.instance.m_world;
		if (world != checkedWorld)
		{
			checkedWorld = world;
			worldAllowed = world != null && !world.m_menu && world.m_startingGlobalKeys?.Contains(SaveKeys.PlanetPrototype) != true;
			if (Logging && world != null && !world.m_menu && !worldAllowed)
			{
				AllInOnePlugin.Log.LogInfo("Local water is inactive in this PlanetPrototype world.");
			}
		}
		return worldAllowed;
	}

	internal static void Reset()
	{
		foreach (Binding value in bindings.Values)
		{
			value.FitTrigger(0f);
			value.View?.Dispose();
		}
		visuals.Clear();
		bindings.Clear();
		zoneOf.Clear();
		baseHeights.Clear();
		// Do not let a retiring scene's late Update/OnDestroy callbacks
		// register or remove records in a new world at the same coordinates.
		foreach (var record in records.Values)
			if (record)
			{
				record.Registered = false;
				record.Rejected = true;
			}
		records.Clear();
		recordViews.Clear();
		duplicates.Clear();
		Grid.Clear();
		DungeonVolumes.Clear();
		DungeonVolumes.Active = false;
		QueryActive = false;
		checkedWorld = null;
		worldAllowed = false;
		suspended = false;
		nextFlush = 0f;
		sectorObjects.Clear();
	}

	internal static void DungeonsChanged()
	{
		foreach (FloodPage item in Grid.Pages)
		{
			Grid.SetDungeon(item.Zx, item.Zz, DungeonVolumes.WaterZones.Contains(FloodGrid.Key(item.Zx, item.Zz)));
		}
	}

	internal static void CaptureBase(Heightmap hm, float[] heights)
	{
		if (hm != null && !hm.IsDistantLod && heights != null)
		{
			baseHeights[hm] = heights;
		}
	}

	internal static void HeightsChanged(Heightmap hm)
	{
		if (hm.IsDistantLod || hm.m_width != 64 || Mathf.Abs(hm.m_scale - 1f) > 0.001f || !WorldAllowed())
		{
			return;
		}
		List<float> heights = hm.m_heights;
		if (heights == null || heights.Count != FloodPage.Count)
		{
			return;
		}
		Vector3 position = hm.transform.position;
		int zx = Mathf.RoundToInt(position.x / 64f);
		int zz = Mathf.RoundToInt(position.z / 64f);
		if (Mathf.Abs(position.x - (float)zx * 64f) > 0.01f || Mathf.Abs(position.z - (float)zz * 64f) > 0.01f)
		{
			return;
		}
		long key = FloodGrid.Key(zx, zz);
		float time = Time.time;
		if (!bindings.TryGetValue(key, out var binding) || !ReferenceEquals(binding.Heightmap, hm))
		{
			if (binding != null)
			{
				Flush(binding);
				Release(key, binding);
			}
			binding = (bindings[key] = new Binding(zx, zz, hm, time));
			zoneOf[hm] = key;
			if (records.TryGetValue(key, out var record))
			{
				binding.Record = record;
			}
		}
		float offset = position.y - ZoneSystem.instance.m_waterLevel;
		baseHeights.TryGetValue(hm, out var original);
		var cave = VoxelWorld.GetZone(hm);
		// A first pickaxe cut can create a TerrainComp without a vanilla height
		// edit. Capture the untouched surface before projecting the dig. A later
		// ApplyToHeightmap always replaces this snapshot with the game's own.
		if (original == null && cave != null && cave.Operations.Count != 0)
			baseHeights[hm] = original = heights.ToArray();
		bool hasOriginal = original != null && original.Length == FloodPage.Count;
		for (int i = 0; i < FloodPage.Count; i++)
		{
			groundBuffer[i] = heights[i] + offset;
			originalBuffer[i] = (hasOriginal ? original[i] : heights[i]) + offset;
		}

		// Vanilla retains the uncut heightmap under a voxel dig. An open trench
		// changes the hydraulic surface. A tunnel with an intact roof does not.
		cave?.ProjectSurface(groundBuffer, ZoneSystem.instance.m_waterLevel);
		if (binding.Record == null)
		{
			binding.NextTerrainLookup = 0f;
		}
		// Headless simulation uses the same ground samples as a player host.
		// Unmodified zones may have no TerrainComp at all.
		Grid.UpdateGround(zx, zz, groundBuffer, originalBuffer, IsAuthority(binding, time), hasOriginal);
		Grid.SetDungeon(zx, zz, DungeonVolumes.WaterZones.Contains(key));
	}

	internal static void HeightmapDestroyed(Heightmap hm)
	{
		if (zoneOf.TryGetValue(hm, out var key) && bindings.TryGetValue(key, out var binding) &&
			ReferenceEquals(binding.Heightmap, hm))
		{
			// The authority check for a first record still needs the base heights.
			try { Flush(binding, saving: true); }
			finally { Release(key, binding); }
			return;
		}
		zoneOf.Remove(hm);
		baseHeights.Remove(hm);
	}

	private static void Release(long key, Binding binding)
	{
		visuals.Cancel(binding);
		TerrainDomain.ForgetSurface(binding.Heightmap);
		baseHeights.Remove(binding.Heightmap);
		bindings.Remove(key);
		zoneOf.Remove(binding.Heightmap);
		Grid.Remove(binding.Zx, binding.Zz);
		binding.FitTrigger(0f);
		binding.View?.Dispose();
	}

	private static bool IsAuthority(Binding b, float now)
	{
		if (!Settings.Ready || !enabled.Value) return false;
		WaterRecord record = b.Record;
		if (record != null)
		{
			return !record.Damaged && record.Owned;
		}
		// Only terrain compiler zones have player edits; natural ocean pages
		// provide a fixed boundary without polling every nearby compiler.
		if (!baseHeights.ContainsKey(b.Heightmap)) return false;
		if (now >= b.NextTerrainLookup)
		{
			b.NextTerrainLookup = now + 1f;
			TerrainComp terrainComp = TerrainComp.FindTerrainCompiler(new Vector3((float)b.Zx * 64f, 0f, (float)b.Zz * 64f));
			b.Terrain = terrainComp ? terrainComp.m_nview : null;
		}
		if (b.Terrain != null && b.Terrain.IsValid())
		{
			return b.Terrain.IsOwner();
		}
		return false;
	}

	internal static void Tick()
	{
		try { UpdateWater(); }
		catch (Exception e) { WaterPatches.Report(nameof(UpdateWater), e); }
	}

	private static void UpdateWater()
	{
		DungeonVolumes.Active = Settings.Ready && enabled.Value && WorldAllowed();
		DungeonVolumes.Refresh();
		if (!DungeonVolumes.Active)
		{
			if (suspended) return;
			suspended = true;
			visuals.Clear();
			QueryActive = false;
			foreach (var binding in bindings.Values)
			{
				binding.FitTrigger(0f);
				binding.View?.Restore();
			}
			return;
		}
		if (suspended)
		{
			suspended = false;
			foreach (Binding binding in bindings.Values)
			{
				binding.ShownRevision = -1;
				binding.NextVisual = 0f;
			}
		}
		float time = Time.time;
		RemoveDuplicates();
		foreach (var record in records.Values) record.Poll();
		foreach (Binding binding in bindings.Values)
		{
			FloodPage page = Grid.Page(binding.Zx, binding.Zz);
			if (page != null && page.Loaded)
			{
				Grid.SetAuthority(page, IsAuthority(binding, time));
			}
		}
		Grid.EnableRivers(TerrainTools.LandscapeTools.Enabled && TerrainTools.LandscapeSettings.enableRiver.Value);
		float speed = fillSpeed.Value;
		if (speed > 0f && speed <= 10f)
		{
			// Leave room for other terrain work, but always progress on busy frames.
			double buildMs = Math.Max(.25, Math.Min(FloodGrid.BuildBudgetMs, FrameBudget.RemainingMs));
			Grid.Step(Mathf.Min(Time.deltaTime, 0.1f) * speed, buildMs);
		}
		bool hasLocal = false;
		foreach (Binding binding in bindings.Values)
		{
			FloodPage page = Grid.Page(binding.Zx, binding.Zz);
			if (page == null)
			{
				continue;
			}
			hasLocal |= page.Custom;
			if (page.Revision != binding.ShownRevision) binding.FitTrigger(page.Peak);
			if (page.Revision != binding.ShownRevision && time >= binding.NextVisual)
			{
				if (Settings.Dedicated || !page.Custom)
				{
					visuals.Cancel(binding);
					Present(binding, page, time);
				}
				else visuals.Schedule(binding);
			}
			// Initial meshes and collider cooks can be more expensive than
			// subsequent visual changes. Share their FIFO and frame budget.
			else if (binding.View?.CookDue(time) == true) visuals.Schedule(binding);
			CreateRecordIfNeeded(binding, page, time);
		}
		QueryActive = hasLocal;
		if (time >= nextFlush)
		{
			nextFlush = time + 1f;
			FlushAll();
		}
	}

	internal static void DrainVisuals()
	{
		if (!Active) return;
		try { visuals.Drain(Time.frameCount, TerrainDomain.HasDisplayTime); }
		catch (Exception e) { WaterPatches.Report(nameof(DrainVisuals), e); }
	}

	private static void RefreshVisual(Binding binding)
	{
		if (!binding.Heightmap) return;
		var page = Grid.Page(binding.Zx, binding.Zz);
		if (page == null) return;
		float time = Time.time;
		if (page.Revision != binding.ShownRevision && time >= binding.NextVisual) Present(binding, page, time);
		else binding.View?.Update(time);
	}

	private static void Present(Binding binding, FloodPage page, float time)
	{
		binding.ShownRevision = page.Revision;
		binding.NextVisual = time + .2f;
		if (!page.Custom) binding.View?.Restore();
		else if (!Settings.Dedicated)
		{
			binding.View ??= WaterSurfaceView.Find(binding.Heightmap);
			binding.View?.Show(page, time);
			if (binding.View == null) binding.ShownRevision = -1;
		}
		if (page.Custom == binding.WasCustom) return;
		binding.WasCustom = page.Custom;
		if (Logging)
			AllInOnePlugin.Log.LogInfo(string.Format("Zone ({0}, {1}), local water {2}, surface triangles {3}.", binding.Zx, binding.Zz, page.Custom, binding.View?.TriangleCount ?? 0));
	}
}
