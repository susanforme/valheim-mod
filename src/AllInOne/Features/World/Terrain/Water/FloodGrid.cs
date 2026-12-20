// Adapted from Chistix Dry Pits 1.0.0 (plugin 0.3.0), with permission.
using System;
using System.Collections.Generic;

namespace AllInOne.Terrain.Water;

internal sealed partial class FloodGrid
{
	private readonly Dictionary<long, FloodPage> pages = new();

	// Sections are already split at zone boundaries by RiverSection. Their
	// ZDOs can arrive before terrain, overlap, or survive a heightmap reload.
	private readonly Dictionary<long, List<float[]>> rivers = new();
	private bool riverEnabled = true;

	private readonly Dictionary<long, ZoneState> saved = new();

	private readonly HashSet<FloodPage> touched = new();
	private readonly FloodPage[] copyPages = new FloodPage[4];

	private readonly int[] copyIndex = new int[4];
	private bool nodesDirty = true;

	private bool sleeping;
	private const int MaxWork = 250000;

	internal Dictionary<long, FloodPage>.ValueCollection Pages => pages.Values;
	internal int SimulatedSamples => nodesDirty ? 0 : nodes.Count;

	internal bool Sleeping => sleeping;

	internal static long Key(int zx, int zz)
	{
		return ((long)zx << 32) | (uint)zz;
	}

	internal static int ZoneOf(int sample)
	{
		int num = sample + 32;
		if (num < 0)
		{
			return -((63 - num) / 64);
		}
		return num / 64;
	}

	internal FloodPage Page(int zx, int zz)
	{
		if (!pages.TryGetValue(Key(zx, zz), out var value) || !value.HasGround)
		{
			return null;
		}
		return value;
	}

	internal void Clear()
	{
		pages.Clear();
		rivers.Clear();
		riverEnabled = true;
		saved.Clear();
		touched.Clear();
		nodes.Clear();
		pipes.Clear();
		activeNodes.Clear();
		activePipes.Clear();
		search.Clear();
		ClearRemote();
		elapsed = 0;
		Array.Clear(copyPages, 0, copyPages.Length);
		Wake();
	}

	private void Wake()
	{
		// Terrain, sources, records or ownership changed. Never resume an
		// enumerator over the old pages or spend its time on a new channel.
		build?.Dispose();
		build = null;
		rebuildAfterStep = false;
		deferred = 0;
		nodesDirty = true;
		sleeping = false;
	}

	internal void SetAuthority(FloodPage p, bool authority)
	{
		authority &= p.Loaded;
		if (p.Authority != authority)
		{
			p.Authority = authority;
			if (authority)
			{
				Reclaim(p);
				RefreshTouched();
			}
			Wake();
		}
	}

	internal bool TryHome(int x, int z, out FloodPage page, out int index)
	{
		page = Page(ZoneOf(x), ZoneOf(z));
		index = ((page == null) ? (-1) : ((z - page.OriginZ) * 65 + x - page.OriginX));
		return page != null;
	}

	internal bool TrySample(int x, int z, out FloodPage page, out int index)
	{
		int num = Copies(x, z);
		page = ((num > 0) ? copyPages[0] : null);
		index = ((num > 0) ? copyIndex[0] : (-1));
		return num > 0;
	}

	// Shared samples have up to four copies. Visit the owning tile first.
	private int Copies(int x, int z)
	{
		int zx = ZoneOf(x), zz = ZoneOf(z);
		int count = 0;
		int columns = x == zx * 64 - 32 ? 2 : 1;
		int rows = z == zz * 64 - 32 ? 2 : 1;
		for (int row = 0; row < rows; row++)
		for (int col = 0; col < columns; col++)
		{
			var page = Page(zx - col, zz - row);
			if (page == null) continue;
			copyPages[count] = page;
			copyIndex[count++] = (z - page.OriginZ) * FloodPage.Size + x - page.OriginX;
		}
		return count;
	}

	private void SetDepth(int x, int z, float depth, bool publish = true)
	{
		int count = Copies(x, z);
		for (int i = 0; i < count; i++)
		{
			FloodPage page = copyPages[i];
			int index = copyIndex[i];
			if (page.Depth[index] != depth)
			{
				if (depth > 0f && page.Depth[index] == 0f) page.TrackWater(index);
				page.Depth[index] = depth;
				if (!publish) continue;
				page.Revision++;
				page.PersistDirty = true;
				touched.Add(page);
			}
		}
	}

	internal void SetRiver(long key, float[] samples, bool add)
	{
		if (!rivers.TryGetValue(key, out var sections))
		{
			if (!add) return;
			rivers[key] = sections = new();
		}
		if (add) sections.Add(samples);
		else if (!sections.Remove(samples)) return;
		if (sections.Count == 0) rivers.Remove(key);
		if (riverEnabled && pages.TryGetValue(key, out var page)) RefreshRiver(key, page);
	}

	internal void EnableRivers(bool enabled)
	{
		if (riverEnabled == enabled) return;
		riverEnabled = enabled;
		foreach (long key in rivers.Keys)
			if (pages.TryGetValue(key, out var page)) RefreshRiver(key, page);
	}

	private void RefreshRiver(long key, FloodPage page)
	{
		page.River = null;
		if (riverEnabled && rivers.TryGetValue(key, out var sections))
		{
			page.River = sections[0];
			if (sections.Count > 1)
			{
				page.River = (float[])page.River.Clone();
				for (int n = 1; n < sections.Count; n++)
					for (int i = 0; i < FloodPage.Count; i++)
						page.River[i] = Math.Max(page.River[i], sections[n][i]);
			}
		}
		if (!page.HasGround) return;
		page.GroundChanged();
		Clamp(page);
		page.Revision++;
		touched.Add(page);
		RefreshTouched();
		Wake();
	}

	internal FloodPage UpdateGround(int zx, int zz, float[] ground, float[] original, bool authority, bool ready = true)
	{
		long key = Key(zx, zz);
		if (!pages.TryGetValue(key, out var page))
		{
			pages.Add(key, page = new FloodPage(zx, zz));
			RefreshRiver(key, page);
		}
		if (!page.HasGround)
		{
			saved.TryGetValue(key, out page.Pending);
		}
		if (page.HasGround && page.Loaded == ready && page.Authority == authority && Unchanged(page, ground, original))
			return page;
		// Filling a wet cell displaces water. Never lift its old column on
		// top of new solid terrain. Digging deeper keeps the same volume.
		if (page.Loaded)
			foreach (int i in page.Candidates)
				if (page.Depth[i] > 0f && ground[i] > page.Ground[i])
				{
					page.Depth[i] = Math.Max(0f, page.Depth[i] - (ground[i] - page.Ground[i]));
					page.PersistDirty = true;
				}
		Array.Copy(ground, page.Ground, FloodPage.Count);
		Array.Copy(original, page.Original, FloodPage.Count);
		page.HasGround = true;
		page.GroundChanged();
		touched.Clear();
		if (!page.Loaded && ready)
		{
			page.Loaded = true;
			if (page.Pending != null)
			{
				Load(page, page.Pending);
			}
			else
			{
				AdoptEdges(page);
			}
			page.Pending = null;
		}
		page.Authority = authority && page.Loaded;
		if (page.Authority)
		{
			Reclaim(page);
		}
		if (page.Loaded)
		{
			Clamp(page);
		}
		page.Revision++;
		touched.Add(page);
		RefreshTouched();
		Wake();
		return page;
	}

	internal void ApplyRecord(int zx, int zz, ZoneState state)
	{
		Remember(Key(zx, zz), state);
		FloodPage floodPage = Page(zx, zz);
		if (floodPage != null)
		{
			if (!floodPage.Loaded)
			{
				floodPage.Pending = state;
				return;
			}
			touched.Clear();
			if (floodPage.Authority) Wake();
			Load(floodPage, state, observeRemote: !floodPage.Authority);
			Clamp(floodPage);
			floodPage.Revision++;
			touched.Add(floodPage);
			RefreshTouched();
		}
	}

	private bool BordersOwner(FloodPage page)
	{
		for (int z = page.Zz - 1; z <= page.Zz + 1; z++)
		for (int x = page.Zx - 1; x <= page.Zx + 1; x++)
			if (Page(x, z)?.Authority == true) return true;
		return false;
	}

	internal void SetDungeon(int zx, int zz, bool dungeon)
	{
		FloodPage floodPage = Page(zx, zz);
		if (floodPage != null && floodPage.Dungeon != dungeon)
		{
			floodPage.Dungeon = dungeon;
			touched.Clear();
			floodPage.Revision++;
			touched.Add(floodPage);
			RefreshTouched();
		}
	}

	internal void Remove(int zx, int zz)
	{
		long key = Key(zx, zz);
		if (pages.TryGetValue(key, out var value))
		{
			if (value.Loaded && value.Authority && value.PersistDirty)
			{
				Remember(key, ZoneState.Capture(value));
			}
			else if (value.Pending != null)
			{
				Remember(key, value.Pending);
			}
			pages.Remove(key);
			Wake();
		}
	}

	internal void Forget(long key) => saved.Remove(key);

	internal void Remember(long key, ZoneState state)
	{
		if (state.Trivial)
		{
			saved.Remove(key);
		}
		else
		{
			saved[key] = state;
		}
	}

	private void Load(FloodPage p, ZoneState state, bool observeRemote = false)
	{
		for (int i = 0; i < FloodPage.Count; i++)
		{
			if (state.Reclaimed[i] && !p.Reclaimed[i])
			{
				// A reclaimed sea source changes the terrain, not just pressure.
				if (observeRemote) Wake();
				p.Reclaim(i);
			}
		}
		for (int j = 0; j < FloodPage.Count; j++)
		{
			float depth = p.CanHold(j) ? state.DepthAt(j, p.Ground[j]) : 0f;
			if (observeRemote && depth != p.Depth[j] && FloodPage.IsHome(j))
				RemoteDepthChanged(p, j, depth);
			p.Depth[j] = depth;
		}
		p.GroundChanged();
		AdoptEdges(p);
	}

	private void AdoptEdges(FloodPage p)
	{
		for (int i = 0; i < FloodPage.Count; i++)
		{
			int col = i % 65;
			int row = i / 65;
			if (col != 0 && col != 64 && row != 0 && row != 64)
			{
				continue;
			}
			int x = p.OriginX + col;
			int z = p.OriginZ + row;
			int count = Copies(x, z);
			if (count < 2)
			{
				continue;
			}
			bool reclaimed = false;
			for (int j = 0; j < count; j++)
			{
				reclaimed |= copyPages[j].Reclaimed[copyIndex[j]];
			}
			for (int k = 0; k < count; k++)
			{
				if (reclaimed && !copyPages[k].Reclaimed[copyIndex[k]])
				{
					copyPages[k].Reclaim(copyIndex[k]);
					copyPages[k].Revision++;
					touched.Add(copyPages[k]);
				}
			}
			if (TryHome(x, z, out var page, out var index) && page != p)
			{
				if (page.Loaded)
				{
					p.Depth[i] = (page.IsNode(index) ? page.Depth[index] : 0f);
				}
			}
			else
			{
				SetDepth(x, z, p.Depth[i]);
			}
		}
	}

	private void Reclaim(FloodPage p)
	{
		for (int i = 0; i < FloodPage.Count; i++)
		{
			if (FloodPage.IsHome(i) && !p.Reclaimed[i] && p.Original[i] <= 0f && p.Ground[i] > .05f)
			{
				int x = p.OriginX + i % 65;
				int z = p.OriginZ + i / 65;
				int num = Copies(x, z);
				for (int j = 0; j < num; j++)
				{
					FloodPage floodPage = copyPages[j];
					floodPage.Reclaim(copyIndex[j]);
					floodPage.PersistDirty = true;
					floodPage.Revision++;
					touched.Add(floodPage);
				}
				SetDepth(x, z, 0f);
			}
		}
	}

	private static void Clamp(FloodPage p)
	{
		for (int i = 0; i < FloodPage.Count; i++)
		{
			if (p.Depth[i] == 0f || p.CanHold(i)) continue;
			p.Depth[i] = 0f;
			p.PersistDirty = true;
			p.Revision++;
		}
	}

	private void RefreshTouched()
	{
		foreach (var page in touched)
		{
			page.Custom = page.Dungeon || page.River != null;
			page.Peak = 0f;
			foreach (int i in page.Candidates)
			{
				float level = page.Ground[i] + page.Depth[i];
				if (page.Depth[i] > Resolution) page.Peak = Math.Max(page.Peak, level);
				if (level < -Resolution || page.Peak > Resolution) page.Custom = true;
			}
		}
		touched.Clear();
	}

	private static bool Unchanged(FloodPage page, float[] heights, float[] original)
	{
		for (int i = 0; i < FloodPage.Count; i++)
			if (page.Ground[i] != heights[i] || page.Original[i] != original[i]) return false;
		return true;
	}

	internal static float Surface(FloodPage page, int i)
	{
		if (page.Supply(i, out float level)) return level;
		return page.Depth[i] > Resolution ? page.Ground[i] + page.Depth[i] : float.NegativeInfinity;
	}

	// A dry vertex below the advancing front must touch the ground. Extending
	// the wet corner's full height there leaves a sheet hanging over a dry pit.
	internal static float Shore(float ground, float surface, float top) =>
		float.IsNegativeInfinity(surface) ? Math.Min(ground, top) : surface;

	// Use the same terrain diagonal and shoreline vertices as WaterSurfaceView.
	internal bool Query(float x, float z, out bool wet, out float level)
	{
		wet = false;
		level = 0f;
		var page = Page((int)Math.Floor((x + 32f) / 64f), (int)Math.Floor((z + 32f) / 64f));
		if (page == null || !page.Custom) return false;
		float localX = x - page.OriginX, localZ = z - page.OriginZ;
		int col = Math.Min(63, Math.Max(0, (int)localX)), row = Math.Min(63, Math.Max(0, (int)localZ));
		float u = localX - col, v = localZ - row;
		int a = row * FloodPage.Size + col, b = a + 1, c = a + FloodPage.Size;
		if (u + v >= 1f)
		{
			a = c + 1;
			(u, v) = (1f - v, 1f - u);
		}
		float ha = Surface(page, a), hb = Surface(page, b), hc = Surface(page, c);
		float top = Math.Max(ha, Math.Max(hb, hc));
		if (float.IsNegativeInfinity(top)) return true;
		float ga = page.Ground[a], gb = page.Ground[b], gc = page.Ground[c];
		float w = 1f - u - v;
		level = w * Shore(ga, ha, top) + u * Shore(gb, hb, top) + v * Shore(gc, hc, top);
		wet = level > w * ga + u * gb + v * gc + Resolution;
		return true;
	}
}
