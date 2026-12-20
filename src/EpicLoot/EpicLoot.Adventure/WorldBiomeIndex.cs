using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using EpicLoot.Biomes;
using UnityEngine;

namespace EpicLoot.Adventure;

internal static class WorldBiomeIndex
{
	private sealed class BiomeBucket
	{
		public float[] Radius;

		public float[] X;

		public float[] Z;

		public int Count => Radius.Length;
	}

	private static readonly Dictionary<Heightmap.Biome, BiomeBucket> Buckets = new Dictionary<Heightmap.Biome, BiomeBucket>();

	private static BiomeIndexState _state = BiomeIndexState.NotBuilt;

	private static int _seed;

	private static float _stampPlayable;

	private static float _stampTotal;

	private static float _stampStretch;

	private static float _cellSize = 128f;

	private static int _cellCount;

	private static double _buildMs;

	private static int _buildFrames;

	private const float DefaultCellSize = 128f;

	private const int MaxCells = 400000;

	private const float FrameBudgetMs = 2f;

	private const int SamplesPerBudgetCheck = 128;

	private const int MaxCandidatesPerAttempt = 512;

	private const int MaxCellsPerAttempt = 64;

	private const int NearestCellCount = 64;

	private const int SpreadCellCount = 64;

	private const int VarietyAttempts = 6;

	private const int VarietyShuffleCount = 8;

	private const float PreferredSpacing = 200f;

	private static readonly HashSet<Heightmap.Biome> OpenWaterBiomes = new HashSet<Heightmap.Biome>();

	private const int OpenWaterSampleCount = 128;

	private const int OpenWaterMaxAboveWaterSamples = 2;

	private static readonly Dictionary<Heightmap.Biome, Vector3> LastIssued = new Dictionary<Heightmap.Biome, Vector3>();

	private static readonly int[] NearestScratch = new int[64];

	private static readonly float[] NearestDistanceScratch = new float[64];

	internal static BiomeIndexState State => _state;

	internal static float CellSize => _cellSize;

	internal static IEnumerable<Heightmap.Biome> IndexedBiomes => Buckets.Keys;

	internal static void EnsureBuilt()
	{
		if (_state != BiomeIndexState.Building)
		{
			WorldExtent.Refresh();
			if (!PreconditionsMet())
			{
				_state = BiomeIndexState.NotBuilt;
			}
			else if (_state != BiomeIndexState.Ready || !StampMatches())
			{
				_state = BiomeIndexState.Building;
				AdventureCacheDriver.Run(BuildRoutine());
			}
		}
	}

	internal static void Reset()
	{
		WorldExtent.InvalidateProbe();
		Buckets.Clear();
		OpenWaterBiomes.Clear();
		LastIssued.Clear();
		_state = BiomeIndexState.NotBuilt;
		_seed = 0;
		_stampPlayable = 0f;
		_stampTotal = 0f;
		_stampStretch = 0f;
		_cellCount = 0;
		_buildMs = 0.0;
		_buildFrames = 0;
	}

	private static bool PreconditionsMet()
	{
		if (WorldGenerator.instance != null && ZNet.instance != null && ZoneSystem.instance != null)
		{
			return Player.m_localPlayer != null;
		}
		return false;
	}

	private static bool StampMatches()
	{
		if (_seed == WorldGenerator.instance.GetSeed() && Mathf.Approximately(_stampPlayable, WorldExtent.PlayableRadius) && Mathf.Approximately(_stampTotal, WorldExtent.TotalRadius))
		{
			return Mathf.Approximately(_stampStretch, WorldExtent.Stretch);
		}
		return false;
	}

	private static float ResolveCellSize()
	{
		float a = 128f * Mathf.Clamp(WorldExtent.Stretch, 0.5f, 8f);
		float b = Mathf.Sqrt(UnityEngine.Mathf.PI * WorldExtent.TotalRadius * WorldExtent.TotalRadius / 400000f);
		return Mathf.Max(a, b);
	}

	private static IEnumerator BuildRoutine()
	{
		Dictionary<Heightmap.Biome, List<Vector2>> scratch = new Dictionary<Heightmap.Biome, List<Vector2>>();
		Stopwatch stopwatch = Stopwatch.StartNew();
		double elapsedMs = 0.0;
		int frames = 0;
		int sampled = 0;
		bool failed = false;
		float radius = WorldExtent.TotalRadius;
		float cellSize = ResolveCellSize();
		WorldGenerator worldGenerator = WorldGenerator.instance;
		int steps = Mathf.CeilToInt(radius * 2f / cellSize);
		float radiusSq = radius * radius;
		for (int iz = 0; iz < steps; iz++)
		{
			float z = 0f - radius + ((float)iz + 0.5f) * cellSize;
			for (int ix = 0; ix < steps; ix++)
			{
				float x = 0f - radius + ((float)ix + 0.5f) * cellSize;
				if (x * x + z * z > radiusSq)
				{
					continue;
				}
				Heightmap.Biome biome;
				try
				{
					biome = worldGenerator.GetBiome(x, z);
				}
				catch (Exception arg)
				{
					EpicLoot.LogErrorForce("Failed while sampling the world biome index at " + $"({x:0}, {z:0}): {arg}");
					failed = true;
					break;
				}
				sampled++;
				if (sampled % 128 == 0 && stopwatch.Elapsed.TotalMilliseconds >= 2.0)
				{
					elapsedMs += stopwatch.Elapsed.TotalMilliseconds;
					frames++;
					yield return null;
					stopwatch.Reset();
					stopwatch.Start();
				}
				if (biome != Heightmap.Biome.None)
				{
					if (!scratch.TryGetValue(biome, out var value))
					{
						value = new List<Vector2>();
						scratch.Add(biome, value);
					}
					value.Add(new Vector2(x, z));
				}
			}
			if (failed)
			{
				break;
			}
		}
		elapsedMs += stopwatch.Elapsed.TotalMilliseconds;
		stopwatch.Stop();
		if (failed)
		{
			Buckets.Clear();
			_state = BiomeIndexState.Unavailable;
			yield break;
		}
		yield return null;
		frames++;
		Buckets.Clear();
		foreach (KeyValuePair<Heightmap.Biome, List<Vector2>> item in scratch)
		{
			Buckets.Add(item.Key, BuildBucket(item.Value));
		}
		yield return null;
		frames++;
		OpenWaterBiomes.Clear();
		foreach (KeyValuePair<Heightmap.Biome, BiomeBucket> bucket in Buckets)
		{
			if (IsBucketOpenWater(worldGenerator, bucket.Key, bucket.Value))
			{
				OpenWaterBiomes.Add(bucket.Key);
			}
		}
		_cellSize = cellSize;
		_cellCount = sampled;
		_buildMs = elapsedMs;
		_buildFrames = frames;
		_seed = WorldGenerator.instance.GetSeed();
		_stampPlayable = WorldExtent.PlayableRadius;
		_stampTotal = WorldExtent.TotalRadius;
		_stampStretch = WorldExtent.Stretch;
		_state = BiomeIndexState.Ready;
		EpicLoot.LogForce($"World biome index built: {_cellCount} cells, {_cellSize:0.#}m grid, " + $"{_buildMs:0}ms over {_buildFrames} frames, {WorldExtent.Describe()}. {DescribeBuckets()}");
	}

	private static bool IsBucketOpenWater(WorldGenerator worldGenerator, Heightmap.Biome biome, BiomeBucket bucket)
	{
		if (bucket.Count == 0)
		{
			return false;
		}
		float waterLevel = ZoneSystem.instance.m_waterLevel;
		int num = Mathf.Min(128, bucket.Count);
		int num2 = Mathf.Min(2, num - 1);
		int num3 = 0;
		for (int i = 0; i < num; i++)
		{
			int num4 = (int)((long)i * (long)bucket.Count / num);
			if (worldGenerator.GetBiomeHeight(biome, bucket.X[num4], bucket.Z[num4], out var _) >= waterLevel)
			{
				num3++;
				if (num3 > num2)
				{
					return false;
				}
			}
		}
		return true;
	}

	internal static bool IsOpenWater(Heightmap.Biome biome)
	{
		if (_state != BiomeIndexState.Ready)
		{
			return biome == Heightmap.Biome.Ocean;
		}
		return OpenWaterBiomes.Contains(biome);
	}

	private static BiomeBucket BuildBucket(List<Vector2> cells)
	{
		int count = cells.Count;
		float[] array = new float[count];
		for (int i = 0; i < count; i++)
		{
			array[i] = cells[i].magnitude;
		}
		int[] array2 = new int[count];
		for (int j = 0; j < count; j++)
		{
			array2[j] = j;
		}
		float[] array3 = (float[])array.Clone();
		Array.Sort(array3, array2);
		BiomeBucket biomeBucket = new BiomeBucket
		{
			Radius = array3,
			X = new float[count],
			Z = new float[count]
		};
		for (int k = 0; k < count; k++)
		{
			Vector2 vector = cells[array2[k]];
			biomeBucket.X[k] = vector.x;
			biomeBucket.Z[k] = vector.y;
		}
		return biomeBucket;
	}

	internal static int CountCells(Heightmap.Biome biome)
	{
		if (!Buckets.TryGetValue(biome, out var value))
		{
			return 0;
		}
		return value.Count;
	}

	internal static int CountCellsInBand(Heightmap.Biome biome, float minRadius, float maxRadius)
	{
		if (!Buckets.TryGetValue(biome, out var value))
		{
			return 0;
		}
		int num = LowerBound(value.Radius, minRadius);
		int num2 = UpperBound(value.Radius, maxRadius);
		return Mathf.Max(0, num2 - num);
	}

	private static string DescribeBuckets()
	{
		StringBuilder stringBuilder = new StringBuilder();
		foreach (KeyValuePair<Heightmap.Biome, BiomeBucket> bucket in Buckets)
		{
			if (stringBuilder.Length > 0)
			{
				stringBuilder.Append(' ');
			}
			stringBuilder.Append(BiomeDataManager.GetName(bucket.Key)).Append('=').Append(bucket.Value.Count);
			if (OpenWaterBiomes.Contains(bucket.Key))
			{
				stringBuilder.Append("(water)");
			}
		}
		if (stringBuilder.Length != 0)
		{
			return stringBuilder.ToString();
		}
		return "(no biomes indexed)";
	}

	internal static string Describe()
	{
		return $"state={_state} seed={_seed} cells={_cellCount} grid={_cellSize:0.#}m " + $"build={_buildMs:0}ms/{_buildFrames}frames";
	}

	internal static bool TryFindPoint(Heightmap.Biome biome, float minRadius, float maxRadius, bool requireBand, out Vector3 point, out int candidatesTried)
	{
		point = Vector3.zero;
		candidatesTried = 0;
		if (!Buckets.TryGetValue(biome, out var value) || value.Count == 0)
		{
			return false;
		}
		int num;
		int num2;
		if (requireBand)
		{
			num = LowerBound(value.Radius, minRadius);
			num2 = UpperBound(value.Radius, maxRadius);
			if (num2 - num <= 0)
			{
				return false;
			}
		}
		else
		{
			num = 0;
			num2 = value.Count;
		}
		Vector2 anchor = SampleAnchor(minRadius, maxRadius);
		int[] nearestScratch = NearestScratch;
		int num3 = FindNearestCells(value, num, num2, anchor, nearestScratch);
		if (num3 == 0)
		{
			return false;
		}
		OrderByPreference(value, biome, nearestScratch, num3);
		int num4 = Mathf.Min(num3, 64);
		for (int i = 0; i < 2; i++)
		{
			bool requireZoneAgreement = i == 0;
			int candidatesTried2 = 0;
			int num5 = candidatesTried;
			for (int j = 0; j < num4; j++)
			{
				int num6 = nearestScratch[j];
				Vector2 cell = new Vector2(value.X[num6], value.Z[num6]);
				bool flag = TryRefineInCell(biome, cell, minRadius, maxRadius, requireBand, requireZoneAgreement, ref candidatesTried2, out point);
				candidatesTried = num5 + candidatesTried2;
				if (flag)
				{
					LastIssued[biome] = point;
					return true;
				}
				if (candidatesTried2 >= 512)
				{
					break;
				}
			}
			int num7 = Mathf.Min(64, num2 - num);
			int num8 = UnityEngine.Random.Range(0, Mathf.Max(1, num2 - num));
			for (int k = 0; k < num7; k++)
			{
				if (candidatesTried2 >= 512)
				{
					break;
				}
				int num9 = num + (num8 + (int)((long)k * (long)(num2 - num) / num7)) % (num2 - num);
				Vector2 cell2 = new Vector2(value.X[num9], value.Z[num9]);
				bool flag2 = TryRefineInCell(biome, cell2, minRadius, maxRadius, requireBand, requireZoneAgreement, ref candidatesTried2, out point);
				candidatesTried = num5 + candidatesTried2;
				if (flag2)
				{
					LastIssued[biome] = point;
					return true;
				}
			}
		}
		return false;
	}

	private static Vector2 SampleAnchor(float minRadius, float maxRadius)
	{
		float num = Mathf.Sqrt(Mathf.Lerp(minRadius * minRadius, maxRadius * maxRadius, UnityEngine.Random.value));
		float f = UnityEngine.Random.Range(0f, UnityEngine.Mathf.PI * 2f);
		return new Vector2(Mathf.Cos(f) * num, Mathf.Sin(f) * num);
	}

	private static int FindNearestCells(BiomeBucket bucket, int lo, int hi, Vector2 anchor, int[] nearest)
	{
		float[] nearestDistanceScratch = NearestDistanceScratch;
		int num = 0;
		for (int i = lo; i < hi; i++)
		{
			float num2 = bucket.X[i] - anchor.x;
			float num3 = bucket.Z[i] - anchor.y;
			float num4 = num2 * num2 + num3 * num3;
			if (num != 64 || !(num4 >= nearestDistanceScratch[num - 1]))
			{
				int num5 = ((num < 64) ? num : 63);
				while (num5 > 0 && nearestDistanceScratch[num5 - 1] > num4)
				{
					nearestDistanceScratch[num5] = nearestDistanceScratch[num5 - 1];
					nearest[num5] = nearest[num5 - 1];
					num5--;
				}
				nearestDistanceScratch[num5] = num4;
				nearest[num5] = i;
				if (num < 64)
				{
					num++;
				}
			}
		}
		return num;
	}

	private static void OrderByPreference(BiomeBucket bucket, Heightmap.Biome biome, int[] nearest, int count)
	{
		int num = Mathf.Min(count, 8);
		for (int num2 = num - 1; num2 > 0; num2--)
		{
			int num3 = UnityEngine.Random.Range(0, num2 + 1);
			ref int reference = ref nearest[num2];
			ref int reference2 = ref nearest[num3];
			int num4 = nearest[num3];
			int num5 = nearest[num2];
			reference = num4;
			reference2 = num5;
		}
		if (!LastIssued.TryGetValue(biome, out var value))
		{
			return;
		}
		float num6 = 40000f;
		for (int i = 0; i < num; i++)
		{
			float num7 = bucket.X[nearest[i]] - value.x;
			float num8 = bucket.Z[nearest[i]] - value.z;
			if (num7 * num7 + num8 * num8 >= num6)
			{
				ref int reference = ref nearest[0];
				ref int reference3 = ref nearest[i];
				int num5 = nearest[i];
				int num4 = nearest[0];
				reference = num5;
				reference3 = num4;
				break;
			}
		}
	}

	private static bool TryRefineInCell(Heightmap.Biome biome, Vector2 cell, float minRadius, float maxRadius, bool requireBand, bool requireZoneAgreement, ref int candidatesTried, out Vector3 point)
	{
		if (!TryCandidate(biome, cell, minRadius, maxRadius, requireBand, requireZoneAgreement, ref candidatesTried, out point))
		{
			return false;
		}
		float num = _cellSize * 0.5f;
		for (int i = 0; i < 6; i++)
		{
			if (candidatesTried >= 512)
			{
				break;
			}
			Vector2 candidate = cell + UnityEngine.Random.insideUnitCircle * num;
			if (TryCandidate(biome, candidate, minRadius, maxRadius, requireBand, requireZoneAgreement, ref candidatesTried, out var point2))
			{
				point = point2;
				return true;
			}
		}
		return true;
	}

	private static bool TryCandidate(Heightmap.Biome biome, Vector2 candidate, float minRadius, float maxRadius, bool requireBand, bool requireZoneAgreement, ref int candidatesTried, out Vector3 point)
	{
		point = Vector3.zero;
		candidatesTried++;
		float magnitude = candidate.magnitude;
		if (magnitude > WorldExtent.TotalRadius - _cellSize)
		{
			return false;
		}
		if (requireBand && (magnitude < minRadius || magnitude > maxRadius))
		{
			return false;
		}
		WorldGenerator instance = WorldGenerator.instance;
		if (instance == null)
		{
			return false;
		}
		if (instance.GetBiome(candidate.x, candidate.y) != biome)
		{
			return false;
		}
		float biomeHeight = instance.GetBiomeHeight(biome, candidate.x, candidate.y, out var mask);
		if (!IsOpenWater(biome) && biomeHeight < ZoneSystem.instance.m_waterLevel - 2f)
		{
			return false;
		}
		if (biome == Heightmap.Biome.AshLands && mask.a > 0.6f)
		{
			return false;
		}
		if (requireZoneAgreement && !ZoneAgreesOnBiome(instance, candidate, biome))
		{
			return false;
		}
		point = new Vector3(candidate.x, biomeHeight + 100f, candidate.y);
		return true;
	}

	private static bool ZoneAgreesOnBiome(WorldGenerator worldGenerator, Vector2 point, Heightmap.Biome biome)
	{
		Vector3 zonePos = ZoneSystem.GetZonePos(ZoneSystem.GetZone(new Vector3(point.x, 0f, point.y)));
		if (worldGenerator.GetBiome(zonePos.x - 32f, zonePos.z - 32f) == biome && worldGenerator.GetBiome(zonePos.x + 32f, zonePos.z - 32f) == biome && worldGenerator.GetBiome(zonePos.x - 32f, zonePos.z + 32f) == biome)
		{
			return worldGenerator.GetBiome(zonePos.x + 32f, zonePos.z + 32f) == biome;
		}
		return false;
	}

	internal static string DescribeRejections(Heightmap.Biome biome, float minRadius, float maxRadius, int sampleLimit = 512)
	{
		if (!Buckets.TryGetValue(biome, out var value) || value.Count == 0)
		{
			return "no cells indexed";
		}
		WorldGenerator instance = WorldGenerator.instance;
		if (instance == null)
		{
			return "world generator unavailable";
		}
		float waterLevel = ZoneSystem.instance.m_waterLevel;
		bool flag = IsOpenWater(biome);
		int num = Mathf.Min(sampleLimit, value.Count);
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		int num5 = 0;
		int num6 = 0;
		int num7 = 0;
		for (int i = 0; i < num; i++)
		{
			int num8 = (int)((long)i * (long)value.Count / num);
			Vector2 point = new Vector2(value.X[num8], value.Z[num8]);
			float magnitude = point.magnitude;
			if (magnitude > WorldExtent.TotalRadius - _cellSize)
			{
				num2++;
				continue;
			}
			if (magnitude < minRadius || magnitude > maxRadius)
			{
				num3++;
				continue;
			}
			float biomeHeight = instance.GetBiomeHeight(biome, point.x, point.y, out var mask);
			if (!flag && biomeHeight < waterLevel - 2f)
			{
				num4++;
			}
			else if (biome == Heightmap.Biome.AshLands && mask.a > 0.6f)
			{
				num5++;
			}
			else if (!ZoneAgreesOnBiome(instance, point, biome))
			{
				num6++;
			}
			else
			{
				num7++;
			}
		}
		return $"of {num} sampled cells: {num7} usable, {num3} outside band, " + $"{num4} submerged, {num5} lava, {num6} on a mixed-biome zone, " + $"{num2} past the world edge";
	}

	private static int LowerBound(float[] sorted, float value)
	{
		int num = 0;
		int num2 = sorted.Length;
		while (num < num2)
		{
			int num3 = num + (num2 - num) / 2;
			if (sorted[num3] < value)
			{
				num = num3 + 1;
			}
			else
			{
				num2 = num3;
			}
		}
		return num;
	}

	private static int UpperBound(float[] sorted, float value)
	{
		int num = 0;
		int num2 = sorted.Length;
		while (num < num2)
		{
			int num3 = num + (num2 - num) / 2;
			if (sorted[num3] <= value)
			{
				num = num3 + 1;
			}
			else
			{
				num2 = num3;
			}
		}
		return num;
	}
}
