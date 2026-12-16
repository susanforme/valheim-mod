using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ImmersiveTrader.Components;

internal static class BoardPlants
{
	private sealed class Kind
	{
		internal readonly string Prefab;

		internal readonly float Tall;

		internal readonly float Low;

		internal readonly float Crown;

		internal readonly float From;

		internal Kind(string prefab, float tall, float low, float crown, float from)
		{
			Prefab = prefab;
			Tall = tall;
			Low = low;
			Crown = crown;
			From = from;
		}
	}

	private static readonly Kind Bush = new Kind("Bush01", 1.8f, 1.6f, 1.6f, 0f);

	private static readonly Kind HeathBush = new Kind("Bush01_heath", 1.8f, 1.6f, 1.6f, 0f);

	private static readonly Kind Shrub = new Kind("shrub_2", 2.6f, 1.8f, 1.8f, 0f);

	private static readonly Kind HeathShrub = new Kind("shrub_2_heath", 2.6f, 1.8f, 1.8f, 0f);

	private static readonly Kind Juniper = new Kind("Bush02_en", 4.6f, 2f, 2f, 0f);

	private static readonly Kind AshBush = new Kind("AshlandsBush1", 2.1f, 1.7f, 2f, 0f);

	private static readonly Kind Beech = new Kind("Beech1", 29.5f, 3f, 11.4f, 0.3f);

	private static readonly Kind Birch = new Kind("Birch1", 24.5f, 4.1f, 10f, 0.3f);

	private static readonly Kind AutumnBirch = new Kind("Birch1_aut", 24.5f, 4.1f, 10f, 0.3f);

	private static readonly Kind Pine = new Kind("Pinetree_01", 23.8f, 1f, 3.9f, 0.3f);

	private static readonly Kind Fir = new Kind("FirTree", 10.6f, 3.7f, 3.7f, 0f);

	private static readonly Kind SmallFir = new Kind("FirTree_small", 5.3f, 1.8f, 1.8f, 0f);

	private static readonly Kind DeadFir = new Kind("FirTree_small_dead", 10.6f, 3.7f, 3.7f, 0f);

	private static readonly Kind Yggdrasil = new Kind("YggaShoot_small1", 3.2f, 1.2f, 1.2f, 0f);

	private static readonly Kind BurntTree = new Kind("AshlandsTree4", 15.7f, 1.2f, 4.5f, 0.4f);

	private static readonly Vector2[] BushSpots = new Vector2[8]
	{
		new Vector2(-3.55f, 0.15f),
		new Vector2(-3.4f, 0.9f),
		new Vector2(3.45f, 0.8f),
		new Vector2(3.6f, -0.35f),
		new Vector2(-2.9f, -1.2f),
		new Vector2(-0.8f, -1.8f),
		new Vector2(0.9f, -1.75f),
		new Vector2(2.8f, -1.2f)
	};

	private static readonly Vector2[] TallSpots = new Vector2[3]
	{
		new Vector2(-0.9f, -1.85f),
		new Vector2(2.9f, -1.4f),
		new Vector2(-2.9f, -1.2f)
	};

	private const int TreeCount = 5;

	private const float Half = 1.75f;

	private const float Way = 1.85f;

	private const float BushReach = 2f;

	private const float TreeNear = 1f;

	private const float TreeFar = 2f;

	private const float TreeOff = 0.4f;

	private const float TreeLow = 6f;

	private const float TreeHigh = 9f;

	private const float TreeApart = 1f;

	internal static readonly Vector3[] Room = new Vector3[5]
	{
		new Vector3(-2.6f, 0f, -0.9f),
		new Vector3(2.6f, 0f, -0.9f),
		new Vector3(0f, 0f, -1.3f),
		new Vector3(-2.7f, 0f, 0.8f),
		new Vector3(2.7f, 0f, 0.8f)
	};

	internal static void Build(Transform board, Transform visual, string traderId, string traderBiome)
	{
		(Kind[] Bushes, Kind[] Trees, Kind[] Tall) tuple = For(board.position, traderBiome);
		Kind[] item = tuple.Bushes;
		Kind[] item2 = tuple.Trees;
		Kind[] item3 = tuple.Tall;
		Transform root = new GameObject("ImmersiveTrader_BoardPlants").transform;
		root.SetParent(visual, worldPositionStays: false);
		List<Bounds> camp = CampThings(board, visual);
		Physics.SyncTransforms();
		int grown = 0;
		int left = 0;
		List<Vector2> trunks = new List<Vector2>();
		int num = 0;
		while (item2.Length != 0 && num < 5)
		{
			Count(Tree(board, root, item2[num % item2.Length], num, (traderId + "tree" + num).GetStableHashCode(), camp, trunks));
			num++;
		}
		Bushes(item3, TallSpots, "tall");
		Bushes(item, BushSpots, "bush");
		Plugin.Log.LogDebug($"Board plants {traderId}: {grown} grown, {left} left out (no free ground clear of the camp).");
		void Bushes(Kind[] kinds, Vector2[] spots, string row)
		{
			if (kinds.Length != 0)
			{
				for (int i = 0; i < spots.Length; i++)
				{
					Count(Shrubbery(board, root, kinds[i % kinds.Length], spots[i], (traderId + row + i).GetStableHashCode(), camp));
				}
			}
		}
		void Count(bool one)
		{
			if (one)
			{
				grown++;
			}
			else
			{
				left++;
			}
		}
	}

	private static (Kind[] Bushes, Kind[] Trees, Kind[] Tall) For(Vector3 at, string traderBiome)
	{
		string text = ((WorldGenerator.instance != null) ? WorldGenerator.instance.GetBiome(at) : Heightmap.Biome.None) switch
		{
			Heightmap.Biome.Meadows => "meadows",
			Heightmap.Biome.BlackForest => "blackforest",
			Heightmap.Biome.Swamp => "swamp",
			Heightmap.Biome.Mountain => "mountains",
			Heightmap.Biome.Plains => "plains",
			Heightmap.Biome.Mistlands => "mistlands",
			Heightmap.Biome.AshLands => "ashlands",
			_ => traderBiome.Replace(" ", string.Empty).ToLowerInvariant(),
		};
		Kind[] array = Array.Empty<Kind>();
		return text switch
		{
			"meadows" => (Bushes: new Kind[1] { Bush }, Trees: new Kind[5] { Beech, Birch, Beech, Birch, Birch }, Tall: array),
			"blackforest" => (Bushes: new Kind[1] { Shrub }, Trees: new Kind[5] { SmallFir, Pine, SmallFir, Pine, Pine }, Tall: array),
			"swamp" => (Bushes: new Kind[1] { HeathShrub }, Trees: new Kind[1] { DeadFir }, Tall: array),
			"mountains" => (Bushes: array, Trees: new Kind[2] { SmallFir, Fir }, Tall: array),
			"plains" => (Bushes: new Kind[2] { HeathBush, HeathShrub }, Trees: new Kind[1] { AutumnBirch }, Tall: new Kind[1] { Juniper }),
			"mistlands" => (Bushes: array, Trees: new Kind[1] { Yggdrasil }, Tall: array),
			"ashlands" => (Bushes: new Kind[1] { AshBush }, Trees: new Kind[1] { BurntTree }, Tall: array),
			_ => (Bushes: array, Trees: array, Tall: array),
		};
	}

	private static List<Bounds> CampThings(Transform board, Transform visual)
	{
		Transform transform = visual.Find("ImmersiveTrader_MokraBoardTorch");
		List<Bounds> list = new List<Bounds>();
		Transform parent = board.parent;
		if (parent == null)
		{
			return list;
		}
		Renderer[] componentsInChildren = parent.GetComponentsInChildren<Renderer>();
		foreach (Renderer renderer in componentsInChildren)
		{
			if (renderer.enabled && (renderer is MeshRenderer || renderer is SkinnedMeshRenderer) && (!renderer.transform.IsChildOf(board) || (!(transform == null) && renderer.transform.IsChildOf(transform))))
			{
				Bounds bounds = renderer.bounds;
				if (!(bounds.size.x > 18f) && !(bounds.size.z > 18f))
				{
					list.Add(bounds);
				}
			}
		}
		return list;
	}

	private static bool Tree(Transform board, Transform root, Kind kind, int index, int seed, List<Bounds> camp, List<Vector2> trunks)
	{
		System.Random random = new System.Random(seed);
		float num = Between(6f, 9f) / kind.Tall;
		for (int i = 0; i < 30; i++)
		{
			int num2 = ((index < 3 && i < 14) ? index : random.Next(3));
			float num3 = ((random.Next(2) == 0) ? 1f : 2f);
			Vector2 local = num2 switch
			{
				1 => new Vector2(1.75f + num3, 0f),
				0 => new Vector2(-1.75f - num3, 0f),
				_ => new Vector2(Between(-1.75f, 1.75f), 0f - num3),
			};
			float num4 = Between(0f, 0.4f);
			float f = Between(0f, MathF.PI * 2f);
			local += new Vector2(Mathf.Cos(f), Mathf.Sin(f)) * num4;
			if (!trunks.Any((Vector2 t) => (t - local).magnitude < 1f))
			{
				float num5 = Mathf.Min(num, FreeTo(local) / kind.Low);
				if (!(num5 < num * 0.55f) && Place(board, root, kind, local, num, num5, Between(0f, 360f), camp))
				{
					trunks.Add(local);
					return true;
				}
			}
		}
		return false;
		float Between(float a, float b)
		{
			return a + (float)random.NextDouble() * (b - a);
		}
	}

	private static bool Shrubbery(Transform board, Transform root, Kind kind, Vector2 spot, int seed, List<Bounds> camp)
	{
		System.Random random = new System.Random(seed);
		float num = Between(0.8f, 1.1f);
		for (int i = 0; i < 30; i++)
		{
			Vector2 vector = spot + new Vector2(Between(-1f, 1f) * (0.2f + (float)i * 0.07f), Between(-1f, 1f) * (0.15f + (float)i * 0.05f));
			Vector2 vector2 = new Vector2(Mathf.Clamp(vector.x, -1.75f, 1.75f), 0f);
			Vector2 vector3 = vector - vector2;
			if (vector3.magnitude > 2f)
			{
				vector = vector2 + vector3.normalized * 2f;
			}
			if (!(FreeTo(vector) < kind.Low * num) && Place(board, root, kind, vector, num, num, Between(0f, 360f), camp))
			{
				return true;
			}
		}
		return false;
		float Between(float a, float b)
		{
			return a + (float)random.NextDouble() * (b - a);
		}
	}

	private static float FreeTo(Vector2 local)
	{
		return new Vector2(Mathf.Max(Mathf.Abs(local.x) - 1.85f, 0f), Mathf.Max(0.15f - local.y, 0f)).magnitude;
	}

	private static bool Place(Transform board, Transform root, Kind kind, Vector2 local, float tall, float wide, float yaw, List<Bounds> camp)
	{
		Vector3 p = board.TransformPoint(new Vector3(local.x, 0f, local.y));
		if (!CampGroundPad.TryGround(p, out var height) || (ZoneSystem.instance != null && height < ZoneSystem.instance.m_waterLevel))
		{
			return false;
		}
		if (TraderNoticeBoard.SurfaceBelow(new Vector3(p.x, height, p.z), height + 3f, board) - height > 0.15f)
		{
			return false;
		}
		if (Into(camp, p.x, p.z, height, height + kind.Tall * tall, (kind.From > 0f) ? (height + kind.Tall * tall * kind.From) : float.MaxValue, kind.Low * wide, kind.Crown * wide))
		{
			return false;
		}
		GameObject gameObject = TraderNoticeBoard.SpawnVisual(kind.Prefab, root);
		if (gameObject == null)
		{
			Plugin.Log.LogWarning("Board plant prefab unavailable: " + kind.Prefab);
			return false;
		}
		gameObject.name = "ImmersiveTrader_BoardPlant_" + kind.Prefab;
		gameObject.transform.SetPositionAndRotation(new Vector3(p.x, height - 0.05f, p.z), Quaternion.Euler(0f, yaw, 0f));
		gameObject.transform.localScale = Vector3.Scale(gameObject.transform.localScale, new Vector3(wide, tall, wide));
		Collider[] componentsInChildren = gameObject.GetComponentsInChildren<Collider>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].enabled = false;
		}
		return true;
	}

	private static bool Into(List<Bounds> camp, float x, float z, float ground, float top, float crownBase, float low, float crown)
	{
		return camp.Any((Bounds b) =>
		{
			if (b.max.y < ground + 0.1f || b.min.y > top)
			{
				return false;
			}
			float num = ((b.max.y > crownBase) ? Mathf.Max(low, crown) : low);
			float num2 = Mathf.Max(b.min.x - x, 0f, x - b.max.x);
			float num3 = Mathf.Max(b.min.z - z, 0f, z - b.max.z);
			return num2 * num2 + num3 * num3 < num * num;
		});
	}
}
