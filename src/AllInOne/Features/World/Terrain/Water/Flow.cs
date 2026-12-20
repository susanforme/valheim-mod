// Adapted from Chistix Dry Pits 1.0.0 (plugin 0.3.0), with permission.
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace AllInOne.Terrain.Water;

internal sealed partial class FloodGrid
{
	// Near-zone collision triangles in Valheim join (x+1,z) and (x,z+1).
	// The opposite diagonal cuts across a bank and is intentionally absent.
	private static readonly int[] Dx = { -1, 1, 0, 0, -1, 1 };
	private static readonly int[] Dz = { 0, 0, -1, 1, 1, -1 };
	// Seven terrain edges of overland spread beyond a dug channel. Standing
	// water on natural ground never restarts this range after a save/rebuild.
	private const int BankSpread = 7;
	private const float Dt = .02f;
	private const float Resolution = .0005f;
	private readonly List<Node> nodes = new();
	private readonly List<Pipe> pipes = new();
	private readonly List<int> activePipes = new();
	private readonly List<Node> activeNodes = new();
	private sealed class Supply
	{
		internal float Limit = float.NegativeInfinity;
		internal bool Blocked;
	}
	private readonly Dictionary<(int x, int z), Supply> supplies = new();
	private readonly HashSet<(int x, int z)> dryFront = new();
	private readonly List<(int index, FloodPage page, int cell, Supply supply)> inlets = new();
	private bool refreshInlets, rebuildAfterStep;
	private float ceiling;
	private readonly Queue<(int x, int z)> search = new();
	private double elapsed;
	private int stableSteps;

	private sealed class Node
	{
		internal FloodPage Page;
		internal int Index;
		internal float Published, Outward, Delta;
		internal bool Runoff, Active;
		internal int DryHead;
		internal float Ground => Page.Ground[Index];
		internal float Depth => Page.Depth[Index];
		internal float Level => Ground + Depth;
	}

	// Each undirected edge has one signed flux. A null B is a boundary
	// condition (ocean, river or a synchronized supply across ownership).
	private struct Pipe
	{
		internal Node A, B;
		internal bool Outlet, Active;
		internal int NextA, NextB;
		internal float Boundary, Crest, Speed, Rate;
	}

	// A dry edge cannot conduct until an endpoint first receives water.
	// Thread those edges through both endpoints without a list per vertex.
	// Once activated, retain them until the next topology change.
	private void Connect(Pipe pipe)
	{
		int index = pipes.Count;
		if (pipe.A.Depth > 0 || (pipe.B != null ? pipe.B.Depth > 0 : pipe.Boundary > pipe.Crest))
			Activate(index, ref pipe);
		else
		{
			pipe.NextA = pipe.A.DryHead;
			pipe.A.DryHead = index;
			if (pipe.B != null)
			{
				pipe.NextB = pipe.B.DryHead;
				pipe.B.DryHead = index;
			}
		}
		pipes.Add(pipe);
	}

	private void Activate(int index, ref Pipe pipe)
	{
		pipe.Active = true;
		activePipes.Add(index);
		if (!pipe.A.Active) { pipe.A.Active = true; activeNodes.Add(pipe.A); }
		if (pipe.B != null && !pipe.B.Active) { pipe.B.Active = true; activeNodes.Add(pipe.B); }
	}

	private void Wet(Node node)
	{
		for (int index = node.DryHead; index >= 0;)
		{
			var pipe = pipes[index];
			if (!pipe.Active)
			{
				Activate(index, ref pipe);
				pipes[index] = pipe;
			}
			index = pipe.A == node ? pipe.NextA : pipe.NextB;
		}
		node.DryHead = -1;
	}

	// Keep the solver on its owner thread. Yield between batches so neither
	// a large floodplain nor a long remote supply search monopolizes Update.
	private const int BatchSize = 32;
	private const int MaxBatches = 128;
	internal const double BuildBudgetMs = .65;
	private double deferred;
	private int buildWork;
	private bool Checkpoint() => ++buildWork % BatchSize == 0;
	private IEnumerator<byte> build;
	internal bool Rebuilding => build != null;

	private bool AdvanceBuild(double budgetMs)
	{
		long deadline = Stopwatch.GetTimestamp() + (long)(budgetMs * Stopwatch.Frequency / 1000d);
		build ??= RebuildNodes();
		try
		{
			for (int batch = 0; batch < MaxBatches; batch++)
			{
				if (!build.MoveNext())
				{
					build.Dispose();
					build = null;
					nodesDirty = false;
					return true;
				}
				if (Stopwatch.GetTimestamp() >= deadline) break;
			}
			return false;
		}
		catch
		{
			Wake();
			throw;
		}
	}

	private IEnumerator<byte> RebuildNodes()
	{
		buildWork = 0;
		search.Clear();
		stableSteps = 0;
		pipes.Clear();
		activeNodes.Clear();
		activePipes.Clear();
		ClearRemote();
		int count = 0;
		void Add(FloodPage page, int i, bool runoff = false)
		{
			if (count == nodes.Count) nodes.Add(new Node());
			var node = nodes[count];
			node.Page = page;
			node.Index = i;
			node.Runoff = runoff;
			node.Active = false;
			node.DryHead = -1;
			node.Published = page.Depth[i];
			page.IndexNode(i, count++);
		}

		// Follow cuts from elevated water once per topology change. A dry
		// foundation elsewhere in the loaded world costs no simulation steps.
		ceiling = 0f;
		foreach (var page in pages.Values)
		{
			if (Checkpoint()) yield return 0;
			page.ResetNodes();
			// An unedited tile has no TerrainComp or depth record, but a
			// river section can still feed a cut just across its border.
			if (!page.Loaded && page.RiverPeak <= 0f) continue;
			if (!page.Authority)
			{
				// Snapshots can replace Candidates and RiverCells between slices.
				// Read only the home border, never hold a remote list enumerator.
				if (!BordersOwner(page)) continue;
				foreach (int i in Border)
				{
					if (Checkpoint()) yield return 0;
					float level = Surface(page, i);
					if (level <= 0f || !TouchesLocalCut(page, i)) continue;
					ceiling = Math.Max(ceiling, level);
					search.Enqueue((page.OriginX + i % FloodPage.Size, page.OriginZ + i / FloodPage.Size));
				}
				continue;
			}
			ceiling = Math.Max(ceiling, Math.Max(page.Peak, page.RiverPeak));
			if (page.RiverPeak > 0f)
				foreach (int i in page.RiverCells)
				{
					if (Checkpoint()) yield return 0;
					search.Enqueue((page.OriginX + i % FloodPage.Size, page.OriginZ + i / FloodPage.Size));
				}
			// Adopting a remote edge can append a non-home copy mid-slice.
			var candidates = page.Candidates;
			for (int j = 0; j < candidates.Count; j++)
			{
				if (Checkpoint()) yield return 0;
				int i = candidates[j];
				if (!FloodPage.IsHome(i) || page.Depth[i] <= Resolution) continue;
				if (page.Ground[i] + page.Depth[i] <= 0f) continue;
				int x = page.OriginX + i % FloodPage.Size, z = page.OriginZ + i / FloodPage.Size;
				if (page.IsChannel(i)) Add(page, i);
				search.Enqueue((x, z));
			}
		}

		while (search.Count != 0)
		{
			if (Checkpoint()) yield return 0;
			var point = search.Dequeue();
			for (int d = 0; d < Dx.Length; d++)
			{
				int x = point.x + Dx[d], z = point.z + Dz[d];
				if (!TryHome(x, z, out var page, out int i) || !page.Authority || page.Ground[i] >= ceiling ||
					page.NodeAt(i) >= 0 || !page.IsChannel(i) || !page.CanHold(i)) continue;
				Add(page, i);
				search.Enqueue((x, z));
			}
		}

		// Only newly discovered cells form the next fringe. Do not expand
		// from a sea source, an uncut river bank or a remote owner's page.
		int first = 0;
		for (int step = 0; step < BankSpread && first < count; step++)
		{
			int end = count;
			for (; first < end; first++)
			{
				if (Checkpoint()) yield return 0;
				var node = nodes[first];
				int x = node.Page.OriginX + node.Index % FloodPage.Size;
				int z = node.Page.OriginZ + node.Index / FloodPage.Size;
				for (int d = 0; d < Dx.Length; d++)
				{
					int nx = x + Dx[d], nz = z + Dz[d];
					if (!TryHome(nx, nz, out var page, out int i) || !page.Authority || page.Ground[i] >= ceiling ||
						page.NodeAt(i) >= 0 || page.IsChannel(i) || !page.CanHold(i)) continue;
					Add(page, i, runoff: step + 1 == BankSpread);
				}
			}
		}
		foreach (var page in pages.Values)
		{
			if (Checkpoint()) yield return 0;
			if (!page.Authority) continue;
			var candidates = page.Candidates;
			for (int j = 0; j < candidates.Count; j++)
			{
				if (Checkpoint()) yield return 0;
				int i = candidates[j];
				if (!FloodPage.IsHome(i) || (page.Ground[i] >= 0f && page.Depth[i] == 0f)) continue;
				if (page.NodeAt(i) < 0) Add(page, i);
			}
		}
		if (count < nodes.Count) nodes.RemoveRange(count, nodes.Count - count);
		if (count == 0) yield break;

		// A dense grid has about three undirected edges per sample. Grow
		// once while empty instead of copying the pipe array mid-slice.
		if (pipes.Capacity < count * 3) pipes.Capacity = Math.Max(count * 3, pipes.Capacity * 2);
		for (int n = 0; n < count; n++)
		{
			if (Checkpoint()) yield return 0;
			var a = nodes[n];
			int col = a.Index % FloodPage.Size, row = a.Index / FloodPage.Size;
			for (int d = 0; d < Dx.Length; d++)
			{
				int nx = col + Dx[d], nz = row + Dz[d];
				int x = a.Page.OriginX + nx, z = a.Page.OriginZ + nz;
				var page = a.Page;
				int i = nz * FloodPage.Size + nx;
				// Interior neighbours are direct array reads. Only a boundary
				// can need another owner or a fallback copy of a shared sample.
				if (((uint)nx >= 64 || (uint)nz >= 64) && !TrySample(x, z, out page, out i)) continue;
				float rate = d < 4 ? 1f : 0.70710678f;
				int index = page.NodeAt(i);
				if (index >= 0)
				{
					if (index <= n) continue;
					var b = nodes[index];
					Connect(new Pipe { A = a, B = b, Crest = Math.Max(a.Ground, b.Ground), Rate = rate });
					continue;
				}

				bool fixedLevel = page.Supply(i, out float level);
				if (a.Runoff && !fixedLevel && page.Authority && page.CanHold(i) && !page.IsChannel(i))
				{
					// An open edge drains downhill, never back into the last
					// cell. An uphill rim still retains water up to its crest.
					float spill = Math.Max(a.Ground, page.Ground[i]);
					Connect(new Pipe { A = a, Boundary = spill, Outlet = true, Crest = spill, Rate = rate });
					continue;
				}
				if (!fixedLevel)
				{
					if (!page.Loaded || page.Authority) continue;
					if (page.Depth[i] <= 0) { dryFront.Add((x, z)); continue; }
					// Don't turn a disconnected neighbour's finite stored water into an infinite source.
					if (!supplies.TryGetValue((x, z), out var supply))
					{
						supply = new Supply();
						foreach (byte checkpoint in TraceSupply(x, z, supply)) yield return checkpoint;
					}
					if (supply.Blocked) continue;
					level = Math.Min(supply.Limit, page.Ground[i] + page.Depth[i]);
					if (level <= page.Ground[i]) continue;
					inlets.Add((pipes.Count, page, i, supply));
				}
				Connect(new Pipe { A = a, Boundary = level, Outlet = fixedLevel, Crest = Math.Max(a.Ground, page.Ground[i]), Rate = rate });
			}
		}
	}

	private static readonly int[] Border = HomeBorder();
	private static int[] HomeBorder()
	{
		var border = new List<int>();
		for (int i = 0; i < FloodPage.Count; i++)
			if (FloodPage.IsHome(i) && IsBorder(i)) border.Add(i);
		return border.ToArray();
	}

	private static bool IsBorder(int i) => i % FloodPage.Size is 0 or 63 || i / FloodPage.Size is 0 or 63;

	private bool TouchesLocalCut(FloodPage page, int i)
	{
		int x = page.OriginX + i % FloodPage.Size, z = page.OriginZ + i / FloodPage.Size;
		for (int d = 0; d < Dx.Length; d++)
			if (TryHome(x + Dx[d], z + Dz[d], out var next, out int index) &&
				next.Authority && next.IsNode(index)) return true;
		return false;
	}

	private void ClearRemote()
	{
		supplies.Clear();
		dryFront.Clear();
		inlets.Clear();
		refreshInlets = rebuildAfterStep = false;
	}

	private void RemoteDepthChanged(FloodPage page, int i, float depth)
	{
		if (nodesDirty && !Rebuilding) return;
		var point = (page.OriginX + i % FloodPage.Size, page.OriginZ + i / FloodPage.Size);
		bool rebuild = page.Depth[i] == 0 && depth > 0 && dryFront.Contains(point);
		if (supplies.TryGetValue(point, out var supply) && depth == 0)
		{
			// Never integrate from a path that broke during a sliced search.
			supply.Blocked = true;
			refreshInlets = rebuild = true;
		}
		if (IsBorder(i) && (supply != null || TouchesLocalCut(page, i)))
		{
			refreshInlets = true;
			if (depth > 0 && (page.Depth[i] == 0 || page.Ground[i] + depth > ceiling))
				rebuild = true;
		}
		if (refreshInlets) sleeping = false;
		if (!rebuild) return;
		// A frame may finish the graph without taking the first step. Keep
		// that step even if another update arrives before the next frame.
		if (Rebuilding || deferred > 0) rebuildAfterStep = true;
		else Wake();
	}

	private void RefreshInlets()
	{
		refreshInlets = false;
		foreach (var (index, page, cell, supply) in inlets)
		{
			var pipe = pipes[index];
			pipe.Boundary = supply.Blocked ? float.NegativeInfinity :
				Math.Min(supply.Limit, page.Ground[cell] + page.Depth[cell]);
			if (!pipe.Active && pipe.Boundary > pipe.Crest) Activate(index, ref pipe);
			pipes[index] = pipe;
		}
	}

	private IEnumerable<byte> TraceSupply(int x, int z, Supply supply)
	{
		supplies.Add((x, z), supply);
		search.Enqueue((x, z));
		while (search.Count > 0)
		{
			if (Checkpoint()) yield return 0;
			var point = search.Dequeue();
			for (int d = 0; d < Dx.Length; d++)
			{
				int nx = point.x + Dx[d], nz = point.z + Dz[d];
				if (!TrySample(nx, nz, out var page, out int i)) continue;
				if (page.Supply(i, out float level))
				{
					if (TrySample(point.x, point.z, out var from, out int index) && from.Ground[index] < level)
						supply.Limit = Math.Max(supply.Limit, level);
				}
				else if (page.Loaded && !page.Authority)
				{
					if (page.Depth[i] == 0) { dryFront.Add((nx, nz)); continue; }
					if (supplies.ContainsKey((nx, nz))) continue;
					supplies.Add((nx, nz), supply);
					search.Enqueue((nx, nz));
				}
			}
		}
	}

	internal void Step(float seconds, double buildMs = BuildBudgetMs)
	{
		if (seconds <= 0 || sleeping) return;
		// No partial graph may change the queried or persisted depth. Keep
		// build time separate from the normal one-second integration cap.
		if (nodesDirty)
		{
			bool resumed = Rebuilding;
			if (!AdvanceBuild(buildMs) || (resumed && pipes.Count != 0))
			{
				deferred += seconds;
				return;
			}
		}
		if (refreshInlets) RefreshInlets();
		if (activePipes.Count == 0)
		{
			sleeping = true;
			elapsed = deferred = 0;
			if (rebuildAfterStep) Wake();
			return;
		}
		// Repay at most one extra fixed step per frame, leaving any
		// fractional time in the accumulator even at high refresh rates.
		double repayment = Math.Min(deferred, Dt);
		deferred -= repayment;
		elapsed = Math.Min(1.0, elapsed + seconds) + repayment;
		if (elapsed < Dt) return;
		int remaining = MaxWork;
		while (elapsed >= Dt)
		{
			int cost = activeNodes.Count + activePipes.Count;
			if (remaining < cost && remaining != MaxWork) break;
			remaining -= cost;
			elapsed -= Dt;
			if (Substep()) continue;
			sleeping = true;
			elapsed = deferred = 0;
			break;
		}
		Publish();
		if (rebuildAfterStep) Wake();
	}

	private bool Substep()
	{
		foreach (var node in activeNodes) node.Outward = node.Delta = 0f;
		bool moving = false;
		foreach (int i in activePipes)
		{
			var pipe = pipes[i];
			float left = pipe.A.Level, right = pipe.B?.Level ?? pipe.Boundary;
			float gradient = left - right;
			float head = Math.Max(left, right) - pipe.Crest;
			if (head <= 0 || Math.Abs(gradient) < Resolution || (pipe.B == null && !pipe.Outlet && gradient > 0))
			{
				if (pipe.Speed != 0) { pipe.Speed = 0; pipes[i] = pipe; }
				continue;
			}
			if (pipe.Speed * gradient < 0) pipe.Speed = 0;
			pipe.Speed = pipe.Speed * (1f - .5f * Dt) + 9.81f * gradient * head * pipe.Rate * Dt;
			// A node may lose water to six neighbours at once. Limit each
			// edge to a sixth of the remaining pressure difference.
			float limit = Math.Abs(gradient) / (6f * Dt);
			pipe.Speed = Math.Max(-limit, Math.Min(limit, pipe.Speed));
			if (pipe.Speed > 0) pipe.A.Outward += pipe.Speed;
			else if (pipe.B != null) pipe.B.Outward -= pipe.Speed;
			pipes[i] = pipe;
			moving = true;
		}
		if (!moving) return false;
		foreach (int index in activePipes)
		{
			var pipe = pipes[index];
			if (pipe.Speed == 0) continue;
			var donor = pipe.Speed > 0 ? pipe.A : pipe.B;
			float amount = pipe.Speed * Dt;
			if (donor != null && donor.Outward * Dt > donor.Depth)
				amount *= donor.Depth / (donor.Outward * Dt);
			pipe.A.Delta -= amount;
			if (pipe.B != null) pipe.B.Delta += amount;
		}
		// A river discharging to the sea can reach a steady through-flow
		// with nonzero pipe speeds. Sleep only after a full second of
		// unchanged depths, never on a small but advancing shallow front.
		bool changed = false;
		// Wet can append neighbours. Their first flux belongs to the next step.
		int count = activeNodes.Count;
		for (int i = 0; i < count; ++i)
		{
			var node = activeNodes[i];
			float depth = Math.Max(0f, node.Depth + node.Delta);
			if (depth > 0f && node.DryHead >= 0) Wet(node);
			changed |= depth != node.Depth;
			node.Page.Depth[node.Index] = depth;
		}
		stableSteps = changed ? 0 : stableSteps + 1;
		return stableSteps < 50;
	}

	private void Publish()
	{
		touched.Clear();
		foreach (var node in activeNodes)
		{
			var page = node.Page;
			int i = node.Index;
			if (node.Published == node.Depth) continue;
			bool edge = i % FloodPage.Size == 0 || i / FloodPage.Size == 0;
			if (!sleeping && Math.Abs(node.Published - node.Depth) < Resolution && (node.Depth > 0 || node.Published == 0))
			{
				// The adjacent mesh reads the shared sample even between
				// published revisions. Copy sub-millimetre changes silently.
				if (edge) SetDepth(page.OriginX + i % FloodPage.Size, page.OriginZ + i / FloodPage.Size, node.Depth, false);
				continue;
			}
			if (node.Published == 0f) page.TrackWater(i);
			node.Published = node.Depth;
			page.Revision++;
			page.PersistDirty = true;
			touched.Add(page);
			if (edge)
				SetDepth(page.OriginX + i % FloodPage.Size, page.OriginZ + i / FloodPage.Size, node.Depth);
		}
		RefreshTouched();
	}
}
