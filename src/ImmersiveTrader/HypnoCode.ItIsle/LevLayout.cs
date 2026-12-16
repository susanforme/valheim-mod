using HypnoCode.Sea;
using UnityEngine;

namespace HypnoCode.ItIsle;

internal sealed class LevLayout
{
	internal int Id;

	internal string Name;

	internal float Grow;

	internal int Half;

	internal float BoxX;

	internal float BoxZ;

	internal float ClearX;

	internal float ClearBack;

	internal float ClearFront;

	internal float Plateau;

	internal float Swell;

	internal float MountainApron;

	internal string File;

	internal static readonly LevLayout Castle = new LevLayout
	{
		Id = 0,
		Name = "castle",
		Grow = 0f,
		Half = 112,
		BoxX = 12.5f,
		BoxZ = 13.5f,
		ClearX = 15.5f,
		ClearBack = 15.5f,
		ClearFront = 16f,
		Plateau = 19f,
		Swell = 12f,
		MountainApron = 38f,
		File = "island-castle.sea"
	};

	internal static readonly LevLayout Belmont = new LevLayout
	{
		Id = 1,
		Name = "belmont",
		Grow = 20f,
		Half = 127,
		BoxX = 33f,
		BoxZ = 33.5f,
		ClearX = 35.5f,
		ClearBack = 35.5f,
		ClearFront = 36f,
		Plateau = 40f,
		Swell = 14f,
		MountainApron = 26f,
		File = "island-castle-belmont.sea"
	};

	internal string Blueprint;

	internal Vector3 BlueprintOrigin;

	internal Vector3 Treasure;

	internal float BlueprintYaw;

	internal bool Worn;

	internal float DirtX;

	internal float DirtZ;

	internal float Disc;

	internal float Apron;

	internal bool Flat;

	internal bool NoGround;

	internal float Sunk;

	internal float DryLevel;

	internal bool TwoIslands;

	internal float CutZ;

	internal float IsletRadius;

	internal float Low;

	internal float ShoreRun;

	internal Vector2 Islet;

	internal Vector2 Field;

	internal float FieldHalf;

	internal float ShoreBand;

	internal float BandClear;

	internal float YardZ;

	internal float[] PierZ;

	internal float PierX;

	internal float PierHalfX;

	internal float PierHalfZ;

	internal Vector3 BridgeAt;

	internal Vector3 LeverAt;

	internal Quaternion BridgeTurn;

	internal int ShapeVersion;

	internal bool Scattered;

	internal Vector3 Keeper;

	internal Vector2[] Plots;

	internal static readonly LevLayout Mistvale = new LevLayout
	{
		Id = 2,
		Name = "Mistvale Keep",
		Blueprint = "jaik-mistvale-keep.blueprint",
		BlueprintOrigin = new Vector3(14f, 3.5f, 13.5f),
		Treasure = new Vector3(12.4f, 38.8f, 9.4f),
		Grow = 22f,
		Half = 127,
		BoxX = 16f,
		BoxZ = 16f,
		ClearX = 19f,
		ClearBack = 19f,
		ClearFront = 19f,
		File = "island-mistvale.sea"
	};

	internal static readonly LevLayout Shadow = new LevLayout
	{
		Id = 3,
		Name = "The Shadow Keep",
		Blueprint = "bauglir-theshadowkeep.blueprint",
		BlueprintOrigin = new Vector3(11.5f, 1.5f, 14.5f),
		BlueprintYaw = 135f,
		Treasure = new Vector3(13f, 18.1f, 10f),
		Grow = 22f,
		Half = 127,
		BoxX = 17f,
		BoxZ = 18f,
		ClearX = 20f,
		ClearBack = 21f,
		ClearFront = 21f,
		File = "island-shadowkeep.sea"
	};

	internal static readonly LevLayout Execution = new LevLayout
	{
		Id = 4,
		Name = "The Execution",
		Blueprint = "brokkr-the-execution.blueprint",
		BlueprintOrigin = new Vector3(-31f, 0.14f, -37.5f),
		Grow = 34f,
		Half = 127,
		BoxX = 40f,
		BoxZ = 40f,
		ClearX = 43f,
		ClearBack = 43f,
		ClearFront = 43f,
		File = "island-execution.sea"
	};

	internal static readonly LevLayout FortTorment = new LevLayout
	{
		Id = 5,
		Name = "Fort Torment",
		Blueprint = "sea_fort.blueprint",
		BlueprintOrigin = new Vector3(2.5f, 0f, -4.6f),
		BlueprintYaw = 22.5f,
		Grow = 55f,
		Half = 127,
		BoxX = 46f,
		BoxZ = 46f,
		ClearX = 49f,
		ClearBack = 49f,
		ClearFront = 49f,
		DirtX = 49f,
		DirtZ = 49f,
		Disc = 112f,
		Apron = 12f,
		Scattered = true,
		Worn = true,
		Flat = true,
		NoGround = true,
		Sunk = 11f,
		DryLevel = 14.3f,
		Treasure = new Vector3(12.8f, 41.4f, 10.32f),
		Keeper = new Vector3(11.6f, 39.25f, 11.62f),
		File = "island-fort-torment.sea"
	};

	internal static readonly LevLayout Churn = new LevLayout
	{
		Id = 6,
		Name = "The Churn",
		Blueprint = "brokkr-the-churn.blueprint",
		BlueprintOrigin = new Vector3(20.4f, 0f, -19f),
		Grow = 38f,
		Half = 127,
		BoxX = 19f,
		BoxZ = 54.5f,
		ClearX = 22f,
		ClearBack = 57.5f,
		ClearFront = 57.5f,
		DirtX = 22f,
		DirtZ = 57.5f,
		Worn = true,
		Flat = true,
		TwoIslands = true,
		ShapeVersion = 2,
		Low = 1.5f,
		ShoreRun = 8f,
		CutZ = -16f,
		Islet = new Vector2(5.4f, 45.5f),
		IsletRadius = 16f,
		Field = new Vector2(5.4f, 53f),
		FieldHalf = 2.5f,
		ShoreBand = 8f,
		BandClear = 15f,
		YardZ = -38f,
		PierZ = new float[4] { -17.2f, -3.2f, 11f, 24.8f },
		PierX = 5.35f,
		PierHalfX = 5.7f,
		PierHalfZ = 2.6f,
		BridgeAt = new Vector3(27.09f, 7.9664f, 11.5945f),
		BridgeTurn = new Quaternion(0f, -0.7532f, 0f, 0.6578f),
		LeverAt = new Vector3(5.35f, 7f, 36.8f),
		Plots = new Vector2[4]
		{
			new Vector2(-44f, -30f),
			new Vector2(-10f, -69f),
			new Vector2(11f, -69f),
			new Vector2(34f, -55f)
		},
		File = "island-churn.sea"
	};

	private const int Map = 127;

	private const int MapSide = 255;

	private float[] fromBuilding;

	internal bool MistKeep
	{
		get
		{
			if (this != Mistvale)
			{
				return this == Shadow;
			}
			return true;
		}
	}

	internal static LevLayout Of(ZDO zdo)
	{
		return (zdo?.GetInt("it_lev_layout") ?? 0) switch
		{
			1 => Belmont,
			2 => Mistvale,
			3 => Shadow,
			4 => Execution,
			5 => FortTorment,
			6 => Churn,
			_ => Castle,
		};
	}

	internal Vector2 Out(float x, float z)
	{
		if (Grow <= 0f)
		{
			return new Vector2(x, z);
		}
		if (Mathf.Abs(x) < 14f && z > 10f)
		{
			return new Vector2(x, z + Grow);
		}
		Vector2 vector = new Vector2(x, z);
		return vector + vector.normalized * Grow;
	}

	internal bool InCore(Vector3 local)
	{
		if (Mathf.Abs(local.x) <= BoxX)
		{
			return Mathf.Abs(local.z) <= BoxZ;
		}
		return false;
	}

	internal bool InBuilding(Vector3 local)
	{
		if (!InCore(local))
		{
			if (Scattered)
			{
				return FromBuilding(local.x, local.z) <= 1f;
			}
			return false;
		}
		return true;
	}

	internal float FromBuilding(float x, float z)
	{
		if (fromBuilding == null)
		{
			MapBuilding();
		}
		int num = Mathf.RoundToInt(x) + 127;
		int num2 = Mathf.RoundToInt(z) + 127;
		if (num >= 0 && num2 >= 0 && num < 255 && num2 < 255)
		{
			return fromBuilding[num2 * 255 + num];
		}
		return 1000f;
	}

	private void MapBuilding()
	{
		float[] array = new float[65025];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = 1000f;
		}
		Quaternion quaternion = Quaternion.Euler(0f, BlueprintYaw, 0f);
		foreach (StampPiece item in IslandBlueprint.Load(Blueprint))
		{
			Vector3 vector = quaternion * (item.Position - BlueprintOrigin);
			int num = Mathf.RoundToInt(vector.x) + 127;
			int num2 = Mathf.RoundToInt(vector.z) + 127;
			for (int j = Mathf.Max(0, num2 - 2); j <= Mathf.Min(254, num2 + 2); j++)
			{
				for (int k = Mathf.Max(0, num - 2); k <= Mathf.Min(254, num + 2); k++)
				{
					array[j * 255 + k] = 0f;
				}
			}
		}
		for (int l = 0; l < 2; l++)
		{
			int num3 = ((l == 0) ? 1 : (-1));
			int num4 = ((l != 0) ? 254 : 0);
			for (int m = num4; m >= 0 && m < 255; m += num3)
			{
				for (int n = num4; n >= 0 && n < 255; n += num3)
				{
					int num5 = m * 255 + n;
					int num6 = n - num3;
					int num7 = m - num3;
					int num8 = n + num3;
					bool num9 = num6 >= 0 && num6 < 255;
					bool flag = num7 >= 0 && num7 < 255;
					if (num9)
					{
						array[num5] = Mathf.Min(array[num5], array[num5 - num3] + 1f);
					}
					if (flag)
					{
						array[num5] = Mathf.Min(array[num5], array[num7 * 255 + n] + 1f);
					}
					if (num9 & flag)
					{
						array[num5] = Mathf.Min(array[num5], array[num7 * 255 + num6] + 1.414f);
					}
					if (flag && num8 >= 0 && num8 < 255)
					{
						array[num5] = Mathf.Min(array[num5], array[num7 * 255 + num8] + 1.414f);
					}
				}
			}
		}
		fromBuilding = array;
	}
}
