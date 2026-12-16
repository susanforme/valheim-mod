// Adapted from Chistix Dry Pits 1.0.0 (plugin 0.3.0), with permission.
using System;
using System.Collections.Generic;

namespace AllInOne.Terrain.Water;

internal sealed partial class FloodGrid
{
	// Near-zone collision triangles in Valheim join (x+1,z) and (x,z+1).
	// The opposite diagonal cuts across a bank and is intentionally absent.
	private static readonly int[] Dx = { -1, 1, 0, 0, -1, 1 };
	private static readonly int[] Dz = { 0, 0, -1, 1, 1, -1 };
	private const float Dt = .02f;
	private const float Resolution = .0005f;
	private readonly List<Node> nodes = new();
	private readonly List<Pipe> pipes = new();
	private readonly Dictionary<(int x, int z), int> indices = new();
	private readonly HashSet<(int x, int z)> seaFed = new();
	private readonly Queue<(int x, int z)> search = new();
	private double elapsed;

	private sealed class Node
	{
		internal FloodPage Page;
		internal int Index;
		internal float Published, Outward, Delta;
		internal float Ground => Page.Ground[Index];
		internal float Depth => Page.Depth[Index];
		internal float Level => Ground + Depth;
	}

	// Each undirected edge has one signed flux. A null B is a boundary
	// condition (ocean or a synchronized ocean-fed channel across ownership).
	private struct Pipe
	{
		internal Node A, B;
		internal float Boundary, Crest, Speed, Rate;
	}

	private void RebuildNodes()
	{
		nodesDirty = false;
		indices.Clear();
		pipes.Clear();
		seaFed.Clear();
		disconnected.Clear();
		int count = 0;
		bool remote = false;
		foreach (var page in pages.Values)
		{
			if (!page.Loaded) continue;
			for (int z = 0; z < 64; z++)
			for (int x = 0; x < 64; x++)
			{
				int i = z * FloodPage.Size + x;
				if (!page.IsNode(i)) continue;
				if (!page.Authority)
				{
					remote |= page.Depth[i] > 0;
					continue;
				}
				if (count == nodes.Count) nodes.Add(new Node());
				var node = nodes[count];
				node.Page = page;
				node.Index = i;
				node.Published = page.Depth[i];
				indices.Add((page.OriginX + x, page.OriginZ + z), count++);
			}
		}
		if (count < nodes.Count) nodes.RemoveRange(count, nodes.Count - count);
		if (count == 0) return;

		foreach (var pair in indices)
		{
			var a = nodes[pair.Value];
			for (int d = 0; d < Dx.Length; d++)
			{
				int x = pair.Key.x + Dx[d], z = pair.Key.z + Dz[d];
				float rate = d < 4 ? 1f : 0.70710678f;
				if (indices.TryGetValue((x, z), out int index))
				{
					if (index <= pair.Value) continue;
					var b = nodes[index];
					pipes.Add(new Pipe { A = a, B = b, Crest = Math.Max(a.Ground, b.Ground), Rate = rate });
					continue;
				}

				if (!TrySample(x, z, out var page, out int i) || page.Ground[i] >= 0f) continue;
				float level = 0;
				if (!page.IsSource(i))
				{
					if (!remote || !page.Loaded || page.Authority || page.Depth[i] <= 0) continue;
					// Don't turn a disconnected neighbour's finite stored water into an infinite source.
					if (!seaFed.Contains((x, z)) && !HasSeaPath(x, z)) continue;
					level = Math.Min(0f, page.Ground[i] + page.Depth[i]);
				}
				pipes.Add(new Pipe { A = a, Boundary = level, Crest = Math.Max(a.Ground, page.Ground[i]), Rate = rate });
			}
		}
	}

	private readonly HashSet<(int x, int z)> visited = new();
	private readonly HashSet<(int x, int z)> disconnected = new();
	private bool HasSeaPath(int x, int z)
	{
		if (disconnected.Contains((x, z)) || !visited.Add((x, z))) return false;
		search.Enqueue((x, z));
		bool fed = false;
		while (search.Count > 0)
		{
			var point = search.Dequeue();
			for (int d = 0; d < Dx.Length; d++)
			{
				int nx = point.x + Dx[d], nz = point.z + Dz[d];
				if (!TrySample(nx, nz, out var page, out int i) || page.Ground[i] >= 0) continue;
				if (page.IsSource(i)) fed = true;
				else if (page.Loaded && !page.Authority && page.Depth[i] > 0 && visited.Add((nx, nz)))
					search.Enqueue((nx, nz));
			}
		}
		if (fed) seaFed.UnionWith(visited);
		else disconnected.UnionWith(visited);
		visited.Clear();
		return fed;
	}

	internal void Step(float seconds)
	{
		if (seconds <= 0 || sleeping) return;
		if (nodesDirty) RebuildNodes();
		if (pipes.Count == 0)
		{
			sleeping = true;
			elapsed = 0;
			return;
		}
		// Integrate on simulation time. A high FPS / low multiplier must not
		// round the first, small inflow to zero and permanently put a canal to sleep.
		elapsed = Math.Min(1.0, elapsed + seconds);
		int steps = Math.Min((int)(elapsed / Dt), Math.Max(1, MaxWork / nodes.Count));
		if (steps == 0) return;
		for (int i = 0; i < steps; i++)
		{
			elapsed -= Dt;
			if (Substep()) continue;
			sleeping = true;
			elapsed = 0;
			break;
		}
		Publish();
	}

	private bool Substep()
	{
		foreach (var node in nodes) node.Outward = node.Delta = 0f;
		bool moving = false;
		for (int i = 0; i < pipes.Count; i++)
		{
			var pipe = pipes[i];
			float left = pipe.A.Level, right = pipe.B?.Level ?? pipe.Boundary;
			float gradient = left - right;
			float head = Math.Max(left, right) - pipe.Crest;
			if (head <= 0 || Math.Abs(gradient) < Resolution || (pipe.B == null && gradient > 0))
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
		foreach (var pipe in pipes)
		{
			if (pipe.Speed == 0) continue;
			var donor = pipe.Speed > 0 ? pipe.A : pipe.B;
			float amount = pipe.Speed * Dt;
			if (donor != null && donor.Outward * Dt > donor.Depth)
				amount *= donor.Depth / (donor.Outward * Dt);
			pipe.A.Delta -= amount;
			if (pipe.B != null) pipe.B.Delta += amount;
		}
		foreach (var node in nodes)
			node.Page.Depth[node.Index] = Math.Max(0f, Math.Min(-node.Ground, node.Depth + node.Delta));
		return true;
	}

	private void Publish()
	{
		touched.Clear();
		foreach (var node in nodes)
		{
			var page = node.Page;
			int i = node.Index;
			if (node.Published == node.Depth) continue;
			if (!sleeping && Math.Abs(node.Published - node.Depth) < Resolution && (node.Depth > 0 || node.Published == 0)) continue;
			node.Published = node.Depth;
			page.Revision++;
			page.PersistDirty = true;
			touched.Add(page);
			if (i % FloodPage.Size == 0 || i / FloodPage.Size == 0)
				SetDepth(page.OriginX + i % FloodPage.Size, page.OriginZ + i / FloodPage.Size, node.Depth);
		}
		RefreshTouched();
	}
}
