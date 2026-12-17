using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using HarmonyLib;

namespace AllInOne.CommunityPatch;

// Only intercept the game's point-generation request. Cache selection, sector
// flood fill, seeding and serialization remain in the game's original order.
[HarmonyPatch(typeof(AltBiomeWorldData), "GenerateBiomePoints")]
internal static class BiomeMap
{
	private const int Size = 2048;
	private static bool reported;
	private static readonly MethodInfo Clone = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);

	private static bool Compatible(MethodBase generate)
	{
		// The known loop uses a 2048 square grid, 12 m spacing and a 10500 m radius.
		if (generate.GetMethodBody()?.GetILAsByteArray().Length != 294 ||
			AltBiomeWorldData.MapSpaceToWorldSpace(0) != -12282f ||
			AltBiomeWorldData.MapSpaceToWorldSpace(2047) != 12282f) return false;
		return CompatibleSamplers(generate);
	}

	internal static bool CompatibleSamplers(MethodBase generate, Func<MethodBase, Patches, bool> reviewed = null)
	{
		foreach (var method in Harmony.GetAllPatchedMethods())
		{
			if (method != generate && method.DeclaringType != typeof(WorldGenerator) &&
				method.DeclaringType != typeof(BiomeHelpers) && method.DeclaringType != typeof(AltBiomeWorldData) &&
				method.DeclaringType != typeof(DUtils) && method.DeclaringType != typeof(FastNoise)) continue;
			var patches = Harmony.GetPatchInfo(method);
			if (patches == null) continue;
			foreach (var owner in patches.Owners)
			{
				if (owner == AllInOnePlugin.PluginGuid) continue;
				if (reviewed == null || !reviewed(method, patches)) return false;
				break;
			}
		}
		return true;
	}

	[HarmonyPriority(Priority.Last)]
	private static bool Prefix(World world, MethodBase __originalMethod, bool __runOriginal)
	{
		var source = WorldGenerator.instance;
		int count = Math.Min(Environment.ProcessorCount, 8);
		if (!__runOriginal || count < 2 || world == null || world.m_menu || source?.m_world != world ||
			!Rules.ParallelMap.Active()) return true;

		try
		{
			if (!Compatible(__originalMethod)) return true;
			var before = world.m_biomeData;
			var data = new AltBiomeWorldData(Size) { dt = DateTime.Now, m_world = world };
			var coords = new float[Size];
			for (int i = 0; i < Size; ++i) coords[i] = AltBiomeWorldData.MapSpaceToWorldSpace(i);
			var workers = CreateWorkers(source, count);
			try { Fill(data, coords, workers); }
			finally { foreach (var worker in workers) worker.m_riverCacheLock.Dispose(); }

			if (source != WorldGenerator.instance || world.m_biomeData != before) return true;
			data.PointsGenerated = true;
			world.m_biomeData = data;
			return false;
		}
		catch (Exception e)
		{
			if (!reported) AllInOnePlugin.Log.LogWarning(string.Format("Parallel biome generation failed. Using the original generator for this run. Reason: {0}", e.GetBaseException().Message));
			reported = true;
			return true;
		}
	}

	internal static WorldGenerator[] CreateWorkers(WorldGenerator source, int count)
	{
		// A constructor would reset shared noise, random state and biome caches.
		// Share read-only river tables but isolate the mutable last-cell cache.
		var workers = new WorldGenerator[count];
		for (int i = 0; i < count; ++i)
		{
			var worker = (WorldGenerator)Clone.Invoke(source, null);
			worker.m_riverCacheLock = new ReaderWriterLockSlim();
			worker.m_cachedRiverGrid = new Vector2i(int.MinValue, int.MinValue);
			worker.m_cachedRiverPoints = null;
			workers[i] = worker;
		}
		return workers;
	}

	internal static void Fill(AltBiomeWorldData data, float[] coords, WorldGenerator[] workers)
	{
		int next = -8;
		var ocean = Heightmap.Biome.Ocean.ToBiomeIndex();
		Parallel.For(0, workers.Length, new ParallelOptions { MaxDegreeOfParallelism = workers.Length }, i =>
		{
			var generator = workers[i];
			// Each stripe owns complete contiguous rows of both [x,y] arrays.
			for (int start; (start = Interlocked.Add(ref next, 8)) < coords.Length;)
			{
				int end = Math.Min(start + 8, coords.Length);
				for (int x = start; x < end; ++x)
				{
					float wx = coords[x];
					for (int y = 0; y < coords.Length; ++y)
					{
						float wy = coords[y];
						if (wx * wx + wy * wy > 110250000f)
						{
							data.PointBiomes[x, y] = ocean;
							data.PointHeights[x, y] = -1000f;
							continue;
						}
						var biome = generator.GetBiome(wx, wy);
						data.PointBiomes[x, y] = biome.ToBiomeIndex();
						data.PointHeights[x, y] = generator.GetBiomeHeight(biome, wx, wy, out _);
					}
				}
			}
		});
	}
}
