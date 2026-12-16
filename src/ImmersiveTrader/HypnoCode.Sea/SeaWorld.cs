using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaWorld
{
	internal static readonly string[] IslandKinds = new string[10] { "corsair1", "corsair2", "corsair3", "wild1", "wild2", "wild3", "stronghold_meadows", "stronghold_mountains", "belmont", "fort_torment" };

	private static readonly float[][] IslandRings = new float[10][]
	{
		new float[2] { 2600f, 4300f },
		new float[2] { 4300f, 6200f },
		new float[2] { 6200f, 8600f },
		new float[2] { 2800f, 4600f },
		new float[2] { 4600f, 6600f },
		new float[2] { 6600f, 8800f },
		new float[2] { 3200f, 5600f },
		new float[2] { 5600f, 8400f },
		new float[2] { 3000f, 6200f },
		new float[2] { 4000f, 7800f }
	};

	private const float IslandClear = 150f;

	private const float IslandDepth = 20f;

	private const float SiteGap = 1400f;

	private const float BandClear = 500f;

	private static List<SeaSite> islands;

	private static long builtFor = long.MinValue;

	internal static List<SeaSite> Islands
	{
		get
		{
			Build();
			return islands;
		}
	}

	internal static void Reset()
	{
		islands = null;
		builtFor = long.MinValue;
	}

	private static long WorldNumber()
	{
		WorldGenerator instance = WorldGenerator.instance;
		if (instance != null && instance.m_world != null)
		{
			return instance.m_world.m_seed;
		}
		return ZNet.World?.m_uid ?? 0;
	}

	private static void Build()
	{
		SeaTerrain.Bypass = true;
		try
		{
			BuildSites();
		}
		finally
		{
			SeaTerrain.Bypass = false;
		}
	}

	private static void BuildSites()
	{
		if (!SeaWater.Ready)
		{
			return;
		}
		long num = WorldNumber();
		if (islands != null && builtFor == num)
		{
			return;
		}
		builtFor = num;
		Stopwatch stopwatch = Stopwatch.StartNew();
		islands = new List<SeaSite>();
		List<Vector3> list = new List<Vector3>();
		for (int i = 0; i < IslandKinds.Length; i++)
		{
			System.Random random = new System.Random(Mix(num, 101 + i));
			SeaSite seaSite = new SeaSite
			{
				Index = i,
				Kind = IslandKinds[i],
				Radius = 150f
			};
			for (int j = 0; j < 700; j++)
			{
				if (seaSite.Found)
				{
					break;
				}
				float num2 = Mathf.Lerp(IslandRings[i][0], IslandRings[i][1], (float)random.NextDouble());
				float f = (float)random.NextDouble() * MathF.PI * 2f;
				Vector3 vector = new Vector3(Mathf.Cos(f) * num2, SeaWater.Level, Mathf.Sin(f) * num2);
				if (SeaWater.InTheTemperateSea(vector.x, vector.z) && Free(vector, list, 1400f) && SeaWater.OpenWater(vector, i switch
				{
					8 => 190f,
					9 => 270f,
					_ => 150f,
				}, 20f))
				{
					seaSite.Pos = vector;
					seaSite.Yaw = (float)random.NextDouble() * 360f;
					seaSite.Found = true;
				}
			}
			islands.Add(seaSite);
			if (seaSite.Found)
			{
				list.Add(seaSite.Pos);
			}
		}
		stopwatch.Stop();
		foreach (SeaSite island in islands)
		{
			SeaLog.Info("site " + island);
		}
		SeaLog.Info("the sites of world " + num + " were worked out in " + stopwatch.ElapsedMilliseconds + " ms.");
	}

	private static bool Free(Vector3 p, List<Vector3> taken, float gap)
	{
		if (Distance2D(p, Vector3.zero) < 1500f)
		{
			return false;
		}
		foreach (Vector3 item in taken)
		{
			if (Distance2D(p, item) < gap)
			{
				return false;
			}
		}
		return true;
	}

	internal static float Distance2D(Vector3 a, Vector3 b)
	{
		float num = a.x - b.x;
		float num2 = a.z - b.z;
		return Mathf.Sqrt(num * num + num2 * num2);
	}

	private static int Mix(long uid, int salt)
	{
		long num = uid * 6364136223846793005L + salt * 1442695040888963407L;
		long num2 = num ^ (num >> 29);
		return (int)(num2 ^ (num2 >> 32));
	}

	internal static SeaSite IslandByKind(string kind)
	{
		foreach (SeaSite island in Islands)
		{
			if (string.Equals(island.Kind, kind, StringComparison.OrdinalIgnoreCase))
			{
				return island;
			}
		}
		return null;
	}
}
