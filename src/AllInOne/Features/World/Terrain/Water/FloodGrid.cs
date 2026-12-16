// Adapted from Chistix Dry Pits 1.0.0 (plugin 0.3.0), with permission.
using System;
using System.Collections.Generic;

namespace AllInOne.Terrain.Water;

internal sealed partial class FloodGrid
{
	private readonly Dictionary<long, FloodPage> pages = new();

	private readonly Dictionary<long, ZoneState> saved = new();

	private readonly HashSet<FloodPage> touched = new();
	private readonly FloodPage[] copyPages = new FloodPage[4];

	private readonly int[] copyIndex = new int[4];
	private bool nodesDirty = true;

	private bool sleeping;
	private const int MaxWork = 250000;

	internal Dictionary<long, FloodPage>.ValueCollection Pages => pages.Values;
	internal int SimulatedSamples => nodes.Count;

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
		saved.Clear();
		touched.Clear();
		nodes.Clear();
		pipes.Clear();
		indices.Clear();
		seaFed.Clear();
		disconnected.Clear();
		search.Clear();
		visited.Clear();
		elapsed = 0;
		Array.Clear(copyPages, 0, copyPages.Length);
		Wake();
	}

	private void Wake()
	{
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

	private void SetDepth(int x, int z, float depth)
	{
		int count = Copies(x, z);
		for (int i = 0; i < count; i++)
		{
			FloodPage page = copyPages[i];
			int index = copyIndex[i];
			if (page.Depth[index] != depth)
			{
				page.Depth[index] = depth;
				page.Revision++;
				page.PersistDirty = true;
				touched.Add(page);
			}
		}
	}

	internal FloodPage UpdateGround(int zx, int zz, float[] ground, float[] original, bool authority, bool ready = true)
	{
		long key = Key(zx, zz);
		if (!pages.TryGetValue(key, out var page))
		{
			pages.Add(key, page = new FloodPage(zx, zz));
		}
		if (!page.HasGround)
		{
			saved.TryGetValue(key, out page.Pending);
		}
		if (page.HasGround && page.Loaded == ready && page.Authority == authority && Unchanged(page, ground, original))
			return page;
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
			Load(floodPage, state);
			Clamp(floodPage);
			floodPage.Revision++;
			touched.Add(floodPage);
			RefreshTouched();
			Wake();
		}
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

	private void Load(FloodPage p, ZoneState state)
	{
		for (int i = 0; i < FloodPage.Count; i++)
		{
			if (state.Reclaimed[i])
			{
				p.Reclaim(i);
			}
		}
		for (int j = 0; j < FloodPage.Count; j++)
		{
			p.Depth[j] = (p.IsNode(j) ? state.DepthAt(j, p.Ground[j]) : 0f);
		}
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
			float limit = p.IsNode(i) ? -p.Ground[i] : 0f;
			float depth = Math.Max(0f, Math.Min(p.Depth[i], limit));
			if (depth == p.Depth[i]) continue;
			p.Depth[i] = depth;
			p.PersistDirty = true;
			p.Revision++;
		}
	}

	private void RefreshTouched()
	{
		foreach (var page in touched)
		{
			page.Custom = page.Dungeon;
			if (page.Custom) continue;
			foreach (int i in page.Candidates)
			{
				if (page.Ground[i] + page.Depth[i] >= -Resolution) continue;
				page.Custom = true;
				break;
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

	internal static float Mask(FloodPage p, int i, out bool wet, out float level)
	{
		float ground = p.Ground[i];
		if (p.IsSource(i))
		{
			wet = ground < 0f;
			level = 0f;
			return ground;
		}
		if (p.IsNode(i))
		{
			float depth = p.Depth[i];
			if (depth > Resolution)
			{
				wet = true;
				level = ground + depth;
				return 0f - depth;
			}
			wet = false;
			level = ground;
			return 1f;
		}
		wet = false;
		level = 0f;
		return Math.Max(ground, 0.01f);
	}

	internal static int Classify(FloodPage p, int i, out float level)
	{
		Mask(p, i, out var wet, out level);
		if (!wet)
		{
			if (!p.IsNode(i))
			{
				return 0;
			}
			return 2;
		}
		return 1;
	}

	// Interpolate the same two triangles as Heightmap.RebuildCollisionMesh. Using
	// four bilinear weights can hide a narrow wet edge between two high banks.
	internal bool Query(float x, float z, out bool wet, out float level)
	{
		wet = false;
		level = 0f;
		var page = Page((int)Math.Floor((x + 32f) / 64f), (int)Math.Floor((z + 32f) / 64f));
		if (page == null || !page.Custom) return false;
		float localX = x - page.OriginX, localZ = z - page.OriginZ;
		int col = Math.Min(63, Math.Max(0, (int)localX)), row = Math.Min(63, Math.Max(0, (int)localZ));
		float u = localX - col, v = localZ - row;
		int index = row * FloodPage.Size + col;
		float mask = 0f, water = 0f, sum = 0f;
		void Add(int sample, float weight)
		{
			mask += weight * Mask(page, sample, out bool submerged, out float height);
			if (!submerged) return;
			water += weight;
			sum += weight * height;
		}
		if (u + v < 1f)
		{
			Add(index, 1f - u - v);
			Add(index + 1, u);
			Add(index + FloodPage.Size, v);
		}
		else
		{
			Add(index + FloodPage.Size + 1, u + v - 1f);
			Add(index + 1, 1f - v);
			Add(index + FloodPage.Size, 1f - u);
		}
		wet = mask <= -Resolution && water > 0.0001f;
		if (wet) level = sum / water;
		return true;
	}
}
