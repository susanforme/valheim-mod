using System;
using System.Diagnostics;
using System.Text;
using UnityEngine;

namespace AllInOne;

internal enum Phase
{
	SpawnZone, PlaceLocations, SpawnLocation, SpawnProxyLocation, ProxyInstantiate, ProxyActivate, LocationInstantiate, PlaceVegetation,
	CreateDestroyObjects, FindSectorObjects, CreateObjects, CreateObjectsSorted, CreateDistantObjects, NearObject, DistantObject, RemoveObjects,
	CaveRestore, CaveDecode, CaveReplay, CaveGrid, CaveDensity, CaveCarve, CaveNeighbors, CaveMesh, CaveChunk, CaveSurface, CaveClip, WaterFlow,
	SnapPoints, RecipeCache, RecipeFilter, ShipMapInject, ShipMapSave, TransportCapture, TransportArrival,
	Regenerate, RebuildCollisionMesh, RebuildRenderMesh, CompassDraw, CompassScale, CompassTitles,
	CompassIcons, CompassFocus, CompassGlyphs, CompassFormat, CompassLabel, PartyLookup, PartyUpdate,
	RenderEnable, LocationAwake, CaveRemesh, PrefabInspect, EffectCreate, TerrainSync,
	UpdateSpawning, WorldSpawnRules, GetPlayersInZone, UpdateSpawnList, SpawnAttract, SpawnSectors,
	SpawnCount, FindBaseSpawnPoint, IsSpawnPointGood, HaveInstanceInRange, SpawnLog, Spawn,
	SpawnInstantiate, SpawnCharacterAwake, SpawnHumanoidAwake, SpawnBaseAIAwake, SpawnEquipItem,
	SpawnSetLevel, SpawnHumanoidStart, SpawnStartEquip, CllcAwake, CllcLevel, CllcPostfix, UpdateCamera, DisplayCamera, BuildCamera, BlueprintCamera, ArcheryCamera,
	DiveCamera, AllInOneUpdate, ClientTick, AllInOneLateUpdate, PerformanceLog,
	MonoFixed, MonoUpdate, MonoLate, ZoneUpdate, NetUpdate, ClutterLate, AutoPickup,
	BuildingWear, BaseAI, CharacterFixed, SyncFixed, EffectAreaFixed, InstanceDraw, Lights,
	TraceFormat, TraceWrite
}

// Main thread only. Unity reports the interval for frame N at the start of N+1.
// Other components can already have started recording N+1 before the plugin polls.
internal static class FrameTrace
{
	internal struct Sample
	{
		internal int Calls, X, Y, Pending, Collections, Inspected, Hits;
		internal long Total, Peak, Start;
		internal bool HasZone;
		internal int? Origin;
		internal string Mode, Prefab;
	}

	// Values are inclusive. Several creatures can be created by one list in one frame.
	private struct Creature
	{
		internal string Prefab;
		internal int Instances, Collections;
		internal long Start, Total, Instantiate, Awake, Equip, Level, Postfix, Effects;
	}

	private struct Tile
	{
		internal int Id, X, Y, Calls;
		internal long Ticks;
		internal string Source;
	}

	private sealed class Frame
	{
		internal int Index = -1;
		internal double BudgetMs;
		internal long BudgetTicks;
		internal CreationTrace Near, Far, Proxy;
		internal int TileCount, Deferred, CreatureCount, Current = -1;
		internal bool DistantYield;
		internal readonly Creature[] Creatures = new Creature[8];
		internal readonly Tile[] Tiles = new Tile[24];
		internal readonly Sample[] Samples = new Sample[Enum.GetValues(typeof(Phase)).Length];

		internal void Clear(int index)
		{
			Array.Clear(Samples, 0, Samples.Length);
			Array.Clear(Creatures, 0, Math.Min(CreatureCount, Creatures.Length));
			Index = index;
			TileCount = Deferred = CreatureCount = 0;
			DistantYield = false;
			BudgetMs = BudgetTicks = 0;
			Near = Far = Proxy = default;
			Current = -1;
		}
	}

	private static readonly Frame[] Frames = { new(), new() };
	private static FrameIntervals intervals;
	private static StringBuilder details;
	private static readonly object[] phaseArgs = new object[5];
	private static readonly string[] PhaseNames = Enum.GetNames(typeof(Phase));
	private static int? playingFrame;
	internal static void Reset()
	{
		playingFrame = null;
		CrossingTrace.Reset();
		details = null;
		intervals?.Clear();
		foreach (var frame in Frames) frame.Clear(-1);
	}

	internal readonly struct Scope(Phase phase) : IDisposable
	{
		internal readonly PerformanceMetrics.Timer Timer = PerformanceMetrics.Start();
		public void Dispose()
		{
			if (Timer.Active) Record(phase, Timer.Start);
		}
	}

	internal static Scope Measure(Phase phase) => PerformanceMetrics.Enabled ? new Scope(phase) : default;
	internal static long Begin() => PerformanceMetrics.Enabled ? Stopwatch.GetTimestamp() : 0;

	// Charge unavoidable work to the adaptive budget. Use the same timestamps
	// for debug traces. Nested local budgets cannot double bill this interval.
	internal readonly struct Budgeted : IDisposable
	{
		internal readonly Phase Kind;
		internal readonly long Start;
		private readonly int session;
		private readonly bool charged;

		internal Budgeted(Phase phase, bool budget = true)
		{
			Kind = phase;
			session = PerformanceMetrics.Session;
			charged = budget && FrameBudget.Adaptive;
			// -1 marks an untimed call, 0 is an uninitialized Harmony state.
			Start = charged || session != 0 ? Stopwatch.GetTimestamp() : -1;
			if (charged) FrameBudget.Shared.Begin(Time.frameCount, Start);
		}

		internal bool Elapsed(out long ticks)
		{
			ticks = 0;
			bool trace = session != 0 && session == PerformanceMetrics.Session;
			if (!charged && !trace) return false;
			long now = Stopwatch.GetTimestamp();
			if (charged) FrameBudget.EndShared(Time.frameCount, now);
			if (!trace) return false;
			ticks = now - Start;
			return true;
		}

		internal bool Finish() => Elapsed(out long ticks) && Record(Kind, Start, ticks);
		public void Dispose() => Finish();
	}

	private static Frame CurrentFrame()
	{
		int index = Time.frameCount;
		var frame = Frames[index & 1];
		if (frame.Index != index) frame.Clear(index);
		return frame;
	}

	internal static void Budget(double limit, long spent)
	{
		var frame = CurrentFrame();
		frame.BudgetMs = limit;
		frame.BudgetTicks = spent;
	}

	// Capture collection counts only within spawn-related work. A change
	// indicates overlap, not the duration or the cause of a collection.
	internal readonly struct SpawnTimer : IDisposable
	{
		private readonly Budgeted timer;
		private readonly int collections, previous;
		internal long Start => timer.Start;

		internal SpawnTimer(Phase phase)
		{
			previous = -1;
			collections = 0;
			timer = new Budgeted(phase, phase == Phase.UpdateSpawning);
			if (!PerformanceMetrics.Enabled) return;
			if (phase == Phase.Spawn)
			{
				var frame = CurrentFrame();
				previous = frame.Current;
				int slot = frame.CreatureCount++;
				frame.Current = slot;
				if (slot < frame.Creatures.Length) frame.Creatures[slot] = default;
			}
			collections = GC.CollectionCount(0);
		}

		internal bool Finish(out long ticks, int inspected = 0, bool hit = false, string prefab = null)
		{
			if (!timer.Elapsed(out ticks)) return false;
			var phase = timer.Kind;
			int delta = GC.CollectionCount(0) - collections;
			bool peak = Record(phase, Start, ticks);
			// GC, frame detail and the 30-second totals share a single timestamp pair.
			switch (phase)
			{
				case Phase.UpdateSpawning: PerformanceMetrics.Record(WorkKind.SpawnCycle, ticks); break;
				case Phase.Spawn: PerformanceMetrics.Record(WorkKind.SpawnCreate, ticks); break;
				case Phase.IsSpawnPointGood: PerformanceMetrics.Record(WorkKind.SpawnPoint, ticks); break;
				case Phase.SpawnSectors: PerformanceMetrics.Record(WorkKind.Spawn, ticks, inspected, hit); break;
				case Phase.SpawnCount: PerformanceMetrics.Record(WorkKind.SpawnCount, ticks, inspected, hit); break;
			}
			var frame = CurrentFrame();
			ref var sample = ref frame.Samples[(int)phase];
			sample.Collections += delta;
			sample.Inspected += inspected;
			if (hit) sample.Hits++;
			int slot = frame.Current;
			if (phase == Phase.Spawn) frame.Current = previous;
			if ((uint)slot < (uint)frame.Creatures.Length)
			{
				ref var c = ref frame.Creatures[slot];
				switch (phase)
				{
					case Phase.Spawn:
						c.Start = Start;
						c.Total = ticks;
						c.Prefab = prefab;
						c.Collections = delta;
						break;
					case Phase.SpawnInstantiate: c.Instantiate += ticks; c.Instances++; break;
					case Phase.SpawnCharacterAwake: c.Awake += ticks; break;
					case Phase.SpawnEquipItem: c.Equip += ticks; break;
					case Phase.CllcLevel: c.Level += ticks; break;
					case Phase.CllcPostfix: c.Postfix += ticks; break;
					case Phase.CllcAwake: c.Effects += ticks; break;
				}
			}
			return peak;
		}

		public void Dispose() => Finish(out _);
	}

	internal static bool InSpawn => PerformanceMetrics.Enabled && CurrentFrame().Current >= 0;

	// Only the slowest call needs metadata. Avoid reading Unity names for every object.
	internal static bool Record(Phase phase, long start, long elapsed = -1)
	{
		if (start <= 0 || !PerformanceMetrics.Enabled) return false;
		if (elapsed < 0) elapsed = Stopwatch.GetTimestamp() - start;
		if (phase == Phase.FindSectorObjects) PerformanceMetrics.Record(WorkKind.Scene, elapsed);
		var frame = CurrentFrame();
		ref var s = ref frame.Samples[(int)phase];
		s.Calls++;
		s.Total += elapsed;
		if (s.Calls > 1 && elapsed <= s.Peak) return false;
		s.Start = start;
		s.Peak = elapsed;
		s.HasZone = false;
		s.Origin = null;
		s.Prefab = s.Mode = null;
		return true;
	}

	internal static void Peak(Phase phase, string prefab, int? x = null, int y = 0, string mode = null, int? origin = null)
	{
		if (!PerformanceMetrics.Enabled) return;
		ref var s = ref Frames[Time.frameCount & 1].Samples[(int)phase];
		s.Prefab = prefab;
		s.Mode = mode;
		s.Origin = origin;
		s.HasZone = x.HasValue;
		s.X = x.GetValueOrDefault();
		s.Y = y;
	}

	internal static void Creation(Phase phase, CreationTrace peak)
	{
		var frame = CurrentFrame();
		if (phase == Phase.NearObject) frame.Near = peak;
		else if (phase == Phase.DistantObject) frame.Far = peak;
		else if (phase == Phase.ProxyInstantiate) frame.Proxy = peak;
	}

	internal static void SceneRemovals(int queued, int pending)
	{
		ref var sample = ref CurrentFrame().Samples[(int)Phase.RemoveObjects];
		sample.Inspected += queued;
		sample.Pending = pending;
	}

	internal static void Backlog(Phase phase, int pending)
	{
		if (PerformanceMetrics.Enabled) Frames[Time.frameCount & 1].Samples[(int)phase].Pending = pending;
	}

	internal static void DeferTile()
	{
		if (PerformanceMetrics.Enabled) CurrentFrame().Deferred++;
	}

	internal static void DeferDistantForTerrain() => CurrentFrame().DistantYield = true;

	// Group repeated requests by tile and caller without retaining any Unity objects.
	internal static void Terrain(int id, int x, int y, string source, long ticks)
	{
		if (!PerformanceMetrics.Enabled) return;
		var frame = Frames[Time.frameCount & 1];
		for (int i = 0; i < frame.TileCount; ++i)
		{
			ref var tile = ref frame.Tiles[i];
			if (tile.Id != id || tile.Source != source || tile.X != x || tile.Y != y) continue;
			tile.Calls++;
			tile.Ticks += ticks;
			return;
		}
		if (frame.TileCount < frame.Tiles.Length)
			frame.Tiles[frame.TileCount++] = new Tile { Id = id, X = x, Y = y, Source = source, Calls = 1, Ticks = ticks };
	}

	internal static void ReportIntervals()
	{
		if (intervals == null || intervals.Count == 0) return;
		AllInOnePlugin.Log.LogDebug(string.Format("Frame intervals over {0} frames, approximate P99 {1:F2} ms, peak {2:F2} ms, {3} above 25 ms, {4} over the shared work budget", intervals.Count,
			intervals.P99, intervals.Peak, intervals.Long, intervals.OverBudget));
		intervals.Clear();
	}

	internal static void Poll(bool playing, long pollStart)
	{
		int index = Time.frameCount - 1;
		var frame = Frames[index & 1];
		bool continuous = playing && playingFrame == index;
		playingFrame = playing ? Time.frameCount : null;
		if (index < 0 || frame.Index != index) return;
		if (continuous && !Settings.Dedicated)
		{
			RenderTimings.Accumulate(index, frame.Samples);
			CrossingTrace.Accumulate(index, Time.unscaledDeltaTime, frame.Samples, pollStart, frame.DistantYield);
		}
		frame.Index = -1;
		double duration = Time.unscaledDeltaTime * 1000d;
		if (continuous)
			(intervals ??= new FrameIntervals()).Add(Time.unscaledDeltaTime,
				frame.BudgetMs > 0 && frame.BudgetTicks > FrameBudget.Ticks(frame.BudgetMs));
		bool report = frame.Samples[(int)Phase.PartyUpdate].Calls > 0 || frame.CreatureCount > 0 || frame.Samples[(int)Phase.SpawnHumanoidStart].Calls > 0 ||
			!Settings.Dedicated && duration >= 25;
		// The whole engine batches are included in slow traces and foreground
		// averages. A busy but steady physics tick should not force a log line.
		long threshold = Stopwatch.Frequency * 4 / 1000;
		for (int i = 0; !report && i <= (int)Phase.PerformanceLog; ++i)
			report = frame.Samples[i].Total >= threshold;
		if (!report || !AllInOnePlugin.Log.DebugEnabled) return;

		long format = Begin();
		if (details == null || details.Capacity > 16384) details = new StringBuilder(2048);
		else details.Clear();
		details.AppendFormat("Frame trace frame={0} logged at {1:HH:mm:ss.fff} QPC={2} interval {3:F2} ms, clock {4} Hz, inclusive timings",
			index, DateTime.Now, format, duration, Stopwatch.Frequency);
		const string phaseFormat = " | {0} ×{1} total {2:F2} ms peak {3:F2} ms start QPC={4}";
		double ms = 1000d / Stopwatch.Frequency;
		if (frame.BudgetMs > 0)
			details.AppendFormat(" shared work {0:F2}/{1:F2} ms", frame.BudgetTicks * ms, frame.BudgetMs);
		for (int i = 0; i < frame.Samples.Length; ++i)
		{
			ref var s = ref frame.Samples[i];
			if (s.Calls == 0) continue;
			phaseArgs[0] = PhaseNames[i];
			phaseArgs[1] = s.Calls;
			phaseArgs[2] = s.Total * ms;
			phaseArgs[3] = s.Peak == s.Total ? phaseArgs[2] : s.Peak * ms;
			phaseArgs[4] = s.Start;
			details.AppendFormat(phaseFormat, phaseArgs);
			if ((Phase)i is Phase.SpawnSectors or Phase.SpawnCount)
				details.AppendFormat(" entries {0}, cache hits {1}", s.Inspected, s.Hits);
			if (s.Collections > 0) details.AppendFormat(" GC0 count increased by {0}", s.Collections);
			if ((Phase)i is Phase.CreateObjectsSorted or Phase.CreateDistantObjects)
				details.AppendFormat(" not created {0}", s.Pending);
			if ((Phase)i == Phase.RemoveObjects && (s.Inspected > 0 || s.Pending > 0))
				details.AppendFormat(" Destroy queued {0}, candidates remaining {1}", s.Inspected, s.Pending);
			if (s.Origin.HasValue) details.AppendFormat(" source frame {0}", s.Origin.Value);
			if (s.HasZone) details.AppendFormat(" zone ({0},{1})", s.X, s.Y);
			if (s.Mode != null) details.Append(' ').Append(s.Mode);
			if (s.Prefab != null) details.Append(' ').Append(s.Prefab);
		}
		frame.Near.Append(details, Phase.NearObject, ms);
		frame.Far.Append(details, Phase.DistantObject, ms);
		frame.Proxy.Append(details, Phase.ProxyInstantiate, ms);
		for (int i = 0; i < frame.TileCount; ++i)
		{
			ref var tile = ref frame.Tiles[i];
			details.AppendFormat(" | Tile #{0} ({1},{2}) {3} ×{4} total {5:F2} ms", tile.Id, tile.X, tile.Y, tile.Source, tile.Calls, tile.Ticks * ms);
		}
		for (int i = 0; i < Math.Min(frame.CreatureCount, frame.Creatures.Length); ++i)
		{
			ref var c = ref frame.Creatures[i];
			details.AppendFormat(" | Spawn detail {0} QPC={1} total {2:F3} ms, instantiate ×{3} {4:F3} ms, character initialization {5:F3} ms, equip {6:F3} ms, CLLC initialization {7:F3} ms, level {8:F3} ms, post-spawn {9:F3} ms", c.Prefab, c.Start, c.Total * ms, c.Instances,
				c.Instantiate * ms, c.Awake * ms, c.Equip * ms, c.Effects * ms, c.Level * ms, c.Postfix * ms);
			if (c.Collections > 0) details.AppendFormat(" GC0 count increased by {0}", c.Collections);
		}
		if (frame.CreatureCount > frame.Creatures.Length)
			details.AppendFormat(" | {0} additional spawn calls in totals only", frame.CreatureCount - frame.Creatures.Length);
		if (frame.Deferred > 0) details.AppendFormat(" | deferred terrain tiles {0}", frame.Deferred);
		string message = details.ToString();
		Record(Phase.TraceFormat, format);
		using var write = Measure(Phase.TraceWrite);
		AllInOnePlugin.Log.LogDebug(message);
	}
}
