using System;
using System.Collections.Generic;
using System.IO;
using HypnoCode.Dungeons;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class IslandPlans
{
	internal const int Version = 21;

	private static readonly string[] MeadowTrees = new string[6] { "Beech1", "Beech_small1", "Beech_small2", "Birch1", "Birch2", "Oak1" };

	private static readonly string[] MeadowBushes = new string[5] { "Bush01", "Bush02_en", "shrub_2", "RaspberryBush", "BlueberryBush" };

	private static readonly string[] MeadowRocks = new string[3] { "Rock_7_meadows", "rock4_forest", "Rock_4" };

	private static readonly string[] ForestTrees = new string[5] { "FirTree", "FirTree_big", "FirTree_small", "Pinetree_01", "FirTree_small_dead" };

	private static readonly string[] ForestBushes = new string[2] { "Bush01", "shrub_2" };

	private static readonly string[] ForestRocks = new string[3] { "rock4_forest", "rock3_silver", "Rock_7" };

	private static readonly string[] SwampTrees = new string[4] { "SwampTree1", "SwampTree2", "SwampTree1", "SwampTree2" };

	private static readonly string[] SwampBushes = new string[2] { "Bush02_en", "shrub_2" };

	private static readonly string[] SwampRocks = new string[2] { "Rock_4", "rock4_forest" };

	private static readonly string[] MountainTrees = new string[4] { "Pinetree_Snow", "Pinetree_Snow", "Pinetree_Snow_dead", "FirTree_small" };

	private static readonly string[] MountainBushes = new string[1] { "shrub_2_heath" };

	private static readonly string[] MountainRocks = new string[4] { "rock3_mountain", "rock1_mountain", "rock2_mountain", "rock3_mountain_1" };

	private static readonly string[] PlainsTrees = new string[2] { "Birch1_aut", "Birch2_aut" };

	private static readonly string[] PlainsBushes = new string[2] { "Bush01_heath", "shrub_2_heath" };

	private static readonly string[] PlainsRocks = new string[4] { "Rock_4_plains", "rock4_heath", "rock2_heath", "HeathRockPillar" };

	private static readonly string[] MistTrees = new string[4] { "YggaShoot1", "YggaShoot2", "YggaShoot3", "YggaShoot_small1" };

	private static readonly string[] MistBushes = new string[2] { "Pickable_Mushroom_JotunPuffs", "Pickable_Mushroom_Magecap" };

	private static readonly string[] MistRocks = new string[2] { "rock_mistlands1", "rock_mistlands2" };

	private static readonly string[] Wrecked = new string[7] { "ShipWreck01_DN", "ShipWreck02_DN", "FrozenShip01_DN", "FrozenShip02_DN", "FrozenShip03_DN", "ShipWreck01", "ShipWreck02" };

	private static readonly string[] WreckedDeepNorth = new string[5] { "ShipWreck01_DN", "ShipWreck02_DN", "FrozenShip01_DN", "FrozenShip02_DN", "FrozenShip03_DN" };

	internal const float MeadowTop = 6f;

	internal const float MeadowRelief = 0.6f;

	private static readonly string[] ForestDress = new string[5] { "FirTree_log", "FirTree_log_half", "FirTree_Stub", "Pinetree_01_Stub", "Pickable_Mushroom" };

	private static readonly string[] SwampDress = new string[4] { "SwampTree1_log", "SwampTree2_log", "SwampTree1_Stub", "Pickable_Thistle" };

	private static readonly string[] MountainDress = new string[3] { "rock3_silver", "MineRock_Obsidian", "Pickable_Obsidian" };

	private static readonly string[] PlainsDress = new string[3] { "stone_pile", "Pickable_Flint", "HeathRockPillar" };

	private static readonly string[] MistDress = new string[3] { "yggashoot_log", "yggashoot_log_half", "Pickable_Mushroom_Magecap" };

	private static readonly string[] YardCrates = new string[5] { "piece_chest_barrel", "dvergrprops_barrel", "dvergrprops_crate", "CastleKit_braided_box01", "barrell" };

	internal const string MeadowKind = "stronghold_meadows";

	private static readonly string[] ShoreWrecked = new string[6] { "ShipWreck01", "ShipWreck02", "ShipWreck03", "ShipWreck04", "ShipWreck01_DN", "ShipWreck02_DN" };

	internal const float BelmontTop = 4f;

	internal const float FortFloor = 3f;

	private static string FireName => SeaNames.Fire;

	internal static YardShape NewYard()
	{
		YardShape yardShape = new YardShape
		{
			BareX = 13f,
			BareZ0 = -13f,
			BareZ1 = 14f
		};
		float inland = yardShape.Inland;
		yardShape.Plots.Add(new YardShape.Plot
		{
			X = -30f,
			Z = 6f,
			R = 9f,
			H = inland,
			Kind = 0
		});
		yardShape.Plots.Add(new YardShape.Plot
		{
			X = 30f,
			Z = 10f,
			R = 9f,
			H = inland,
			Kind = 0
		});
		yardShape.Plots.Add(new YardShape.Plot
		{
			X = -12f,
			Z = -30f,
			R = 9f,
			H = inland,
			Kind = 0
		});
		yardShape.Plots.Add(new YardShape.Plot
		{
			X = 14f,
			Z = -31f,
			R = 9f,
			H = inland,
			Kind = 0
		});
		yardShape.Plots.Add(new YardShape.Plot
		{
			X = 26f,
			Z = -14f,
			R = 6f,
			H = inland,
			Kind = 1
		});
		return yardShape;
	}

	internal static IslandPlan Build(string kind, Transform root, int seed, int site = -1)
	{
		IslandBuilder islandBuilder = new IslandBuilder(root, seed)
		{
			Site = site
		};
		islandBuilder.Plan.Name = kind;
		try
		{
			switch (kind)
			{
			case "corsair1":
				Cove(islandBuilder);
				break;
			case "corsair2":
				Fort(islandBuilder);
				break;
			case "corsair3":
				Harbour(islandBuilder);
				break;
			case "wild1":
				BoneIsle(islandBuilder);
				break;
			case "wild2":
				TrollRock(islandBuilder);
				break;
			case "wild3":
				DrownedIsle(islandBuilder);
				break;
			case "stronghold_meadows":
				MeadowYard(islandBuilder);
				break;
			case "stronghold_mountains":
				Stronghold(islandBuilder, StyleFor(kind, site));
				break;
			case "belmont":
				Belmont(islandBuilder);
				break;
			case "fort_torment":
				FortTorment(islandBuilder);
				break;
			default:
				if (!BiomeCamp(islandBuilder, kind))
				{
					SeaLog.Warn("no island plan named " + kind);
				}
				break;
			}
		}
		catch (Exception ex)
		{
			SeaLog.Error("island " + kind + " could not be built: " + ex);
		}
		if (islandBuilder.Plan.Chests.Count > 0)
		{
			IslandPlan.ObjectSpot objectSpot = islandBuilder.Plan.Chests[0];
			objectSpot.Prefab = SeaNames.Reward;
			islandBuilder.Plan.Chests.Clear();
			islandBuilder.Plan.Chests.Add(objectSpot);
		}
		if (islandBuilder.Plan.Rite != null)
		{
			islandBuilder.Plan.Rite.Prefab = SeaNames.Reward;
		}
		switch (kind)
		{
		case "stronghold_meadows":
			islandBuilder.Plan.Tier = 2;
			islandBuilder.Plan.Boss = true;
			islandBuilder.Plan.Protect = 58f;
			break;
		case "stronghold_mountains":
			islandBuilder.Plan.Tier = TierOfStyle(StyleFor(kind, site));
			islandBuilder.Plan.Boss = true;
			islandBuilder.Plan.Protect = 30f;
			break;
		case "belmont":
			islandBuilder.Plan.Tier = TierOfStyle(StyleFor(kind, site));
			islandBuilder.Plan.Boss = true;
			islandBuilder.Plan.Protect = 60f;
			break;
		case "fort_torment":
			islandBuilder.Plan.Tier = TierOfStyle(StyleFor(kind, site));
			islandBuilder.Plan.Boss = true;
			islandBuilder.Plan.Protect = 132f;
			break;
		}
		islandBuilder.Report(kind);
		return islandBuilder.Plan;
	}

	private static bool BiomeCamp(IslandBuilder b, string kind)
	{
		int num = kind.IndexOf('_');
		if (num < 0)
		{
			return false;
		}
		string text = kind.Substring(0, num);
		LandStyle style;
		switch (kind.Substring(num + 1))
		{
		case "blackforest":
			style = LandStyle.BlackForest;
			break;
		case "swamp":
			style = LandStyle.Swamp;
			break;
		case "mountain":
			style = LandStyle.Mountain;
			break;
		case "plains":
			style = LandStyle.Plains;
			break;
		case "mistlands":
			style = LandStyle.Mistlands;
			break;
		default:
			return false;
		}
		int tier = TierOfStyle(style);
		switch (text)
		{
		case "cove":
			Cove(b, style, tier);
			break;
		case "fort":
			Fort(b, style, tier);
			break;
		case "harbour":
			Harbour(b, style, tier);
			break;
		default:
			return false;
		}
		b.Plan.Tier = tier;
		return true;
	}

	private static void Biome(IslandBuilder b, LandStyle style, int trees, int bushes, int rocks, int shallows)
	{
		string[] kinds;
		string[] kinds2;
		string[] kinds3;
		switch (style)
		{
		case LandStyle.BlackForest:
			kinds = ForestTrees;
			kinds2 = ForestBushes;
			kinds3 = ForestRocks;
			break;
		case LandStyle.Swamp:
			kinds = SwampTrees;
			kinds2 = SwampBushes;
			kinds3 = SwampRocks;
			break;
		case LandStyle.Mountain:
			kinds = MountainTrees;
			kinds2 = MountainBushes;
			kinds3 = MountainRocks;
			break;
		case LandStyle.Plains:
			kinds = PlainsTrees;
			kinds2 = PlainsBushes;
			kinds3 = PlainsRocks;
			break;
		case LandStyle.Mistlands:
			kinds = MistTrees;
			kinds2 = MistBushes;
			kinds3 = MistRocks;
			break;
		default:
			kinds = MeadowTrees;
			kinds2 = MeadowBushes;
			kinds3 = MeadowRocks;
			break;
		}
		float top = b.Plan.Top;
		b.Plant(kinds, trees, 0.55f, 0.92f, 0.8f, 1.2f);
		b.Plant(kinds2, bushes, 0.35f, 0.95f, 0.8f, 1.3f);
		b.Stones(kinds3, rocks, 0.5f, 0.98f, 0.9f, 1.8f, top + 2.5f, 0.6f);
		b.Stones(kinds3, shallows, 1.02f, 1.3f, 1.2f, 2.4f, 2.8f, 2.5f);
	}

	internal static int TierOfStyle(LandStyle style)
	{
		return style switch
		{
			LandStyle.BlackForest => 2,
			LandStyle.Swamp => 3,
			LandStyle.Mountain => 4,
			LandStyle.Plains => 5,
			LandStyle.Mistlands => 6,
			_ => 1,
		};
	}

	internal static LandStyle StyleFor(string kind, int index)
	{
		if (kind != "stronghold_mountains" && kind != "belmont" && kind != "fort_torment")
		{
			return LandStyle.Meadows;
		}
		System.Random random = new System.Random((int)(((long)((WorldGenerator.instance != null && WorldGenerator.instance.m_world != null) ? WorldGenerator.instance.m_world.m_seed : 1) * 31L + (long)index * 7919L + 17) & 0x7FFFFFFF));
		LandStyle[] array = new LandStyle[5]
		{
			LandStyle.BlackForest,
			LandStyle.Swamp,
			LandStyle.Mountain,
			LandStyle.Plains,
			LandStyle.Mistlands
		};
		return array[random.Next(array.Length)];
	}

	internal static Heightmap.Biome HeightBiome(LandStyle style)
	{
		return style switch
		{
			LandStyle.BlackForest => Heightmap.Biome.BlackForest,
			LandStyle.Swamp => Heightmap.Biome.Swamp,
			LandStyle.Mountain => Heightmap.Biome.Mountain,
			LandStyle.Plains => Heightmap.Biome.Plains,
			LandStyle.Mistlands => Heightmap.Biome.Mistlands,
			_ => Heightmap.Biome.Meadows,
		};
	}

	internal static int RequiredTier(string kind, int index)
	{
		switch (kind)
		{
		case "stronghold_meadows":
			return 2;
		case "stronghold_mountains":
		case "belmont":
		case "fort_torment":
			return Math.Max(3, TierOfStyle(StyleFor(kind, index)));
		default:
			return 0;
		}
	}

	private static int RequiredTierOld(string kind)
	{
		if (kind.EndsWith("_blackforest"))
		{
			return 2;
		}
		if (kind.EndsWith("_swamp"))
		{
			return 3;
		}
		if (kind.EndsWith("_mountain"))
		{
			return 4;
		}
		if (kind.EndsWith("_plains"))
		{
			return 5;
		}
		if (kind.EndsWith("_mistlands"))
		{
			return 6;
		}
		return 0;
	}

	private static void Dress(IslandBuilder b, LandStyle style, int count)
	{
		string[] kinds;
		switch (style)
		{
		default:
			return;
		case LandStyle.BlackForest:
			kinds = ForestDress;
			break;
		case LandStyle.Swamp:
			kinds = SwampDress;
			break;
		case LandStyle.Mountain:
			kinds = MountainDress;
			break;
		case LandStyle.Plains:
			kinds = PlainsDress;
			break;
		case LandStyle.Mistlands:
			kinds = MistDress;
			break;
		}
		b.Plant(kinds, count, 0.3f, 0.9f, 0.8f, 1.2f);
	}

	private static void Pole(IslandBuilder b, float x, float z, float top, float height = 1f)
	{
		GameObject go = b.Prop("wood_pole_log_4", new Vector3(x, 0f, z), b.Between(0f, 360f), new Vector3(1f, height, 1f));
		b.Fit(go, x, z, top - 0.2f);
	}

	private static void Stockade(IslandBuilder b, float radius, float baseTop, int count, float gapDegrees)
	{
		for (int i = 0; i < count; i++)
		{
			float num = 360f * (float)i / (float)count;
			if (!(Mathf.Abs(Mathf.DeltaAngle(num, 0f)) < gapDegrees))
			{
				Pole(b, Mathf.Sin(num * (MathF.PI / 180f)) * radius, Mathf.Cos(num * (MathF.PI / 180f)) * radius, baseTop, b.Between(0.8f, 1.1f));
			}
		}
	}

	private static void Hearth(IslandBuilder b, float x, float z, float top, string prefab = null)
	{
		b.Plan.Fixed.Add(new IslandPlan.ObjectSpot
		{
			Prefab = (prefab ?? FireName),
			Local = new Vector3(x, top, z)
		});
	}

	private static void Furnish(IslandBuilder b, float cx, float cz, float top, int barrels, int crates, bool table)
	{
		for (int i = 0; i < barrels; i++)
		{
			float f = b.Between(0f, 6.28f);
			float num = b.Between(1.5f, 4.5f);
			float x = cx + Mathf.Sin(f) * num;
			float z = cz + Mathf.Cos(f) * num;
			b.Fit(b.Prop("barrell", x, 0f, z, b.Between(0f, 360f)), x, z, top);
		}
		for (int j = 0; j < crates; j++)
		{
			float f2 = b.Between(0f, 6.28f);
			float num2 = b.Between(2.5f, 5.5f);
			float x2 = cx + Mathf.Sin(f2) * num2;
			float z2 = cz + Mathf.Cos(f2) * num2;
			b.Fit(b.Prop("piece_chest_wood", x2, 0f, z2, b.Between(0f, 360f)), x2, z2, top);
		}
		if (table)
		{
			b.Fit(b.Prop("piece_table", cx + 2f, 0f, cz - 1f, 20f), cx + 2f, cz - 1f, top);
			b.Fit(b.Prop("piece_chair", cx + 2.9f, 0f, cz - 1f, 90f), cx + 2.9f, cz - 1f, top);
			b.Fit(b.Prop("piece_chair", cx + 1.1f, 0f, cz - 1f, -90f), cx + 1.1f, cz - 1f, top);
		}
	}

	private static void Garrison(IslandBuilder b, int tier, int raiders, int archers, float cx, float cz, float radius)
	{
		b.Plan.Creatures.Add(new IslandPlan.SpawnSpot
		{
			Prefab = SeaCorsairs.Pick(tier, CorsairRole.Captain),
			Local = new Vector3(cx, 0f, cz + 1.5f),
			Yaw = 180f
		});
		for (int i = 0; i < raiders; i++)
		{
			Around(b, SeaCorsairs.Pick(tier, CorsairRole.Raider), cx, cz, radius, i, raiders);
		}
		for (int j = 0; j < archers; j++)
		{
			Around(b, SeaCorsairs.Pick(tier, (tier < 4 || j % 3 != 2) ? CorsairRole.Archer : CorsairRole.Mage), cx, cz, radius * 1.3f, (float)j + 0.5f, archers);
		}
	}

	private static void Around(IslandBuilder b, string prefab, float cx, float cz, float radius, float i, int of)
	{
		float num = i / (float)of * 6.28f + b.Between(-0.3f, 0.3f);
		b.Plan.Creatures.Add(new IslandPlan.SpawnSpot
		{
			Prefab = prefab,
			Local = new Vector3(cx + Mathf.Sin(num) * radius, 0f, cz + Mathf.Cos(num) * radius),
			Yaw = num * 57.29578f + 180f
		});
	}

	private static void Wreck(IslandBuilder b, string prefab, float x, float z, float top, float yaw, float tiltX, float tiltZ)
	{
		GameObject gameObject = b.Prop(prefab, new Vector3(x, 0f, z), yaw, Vector3.one);
		if (!(gameObject == null))
		{
			gameObject.transform.localRotation = Quaternion.Euler(tiltX, yaw, tiltZ);
			b.Fit(gameObject, x, z, top - 0.8f);
		}
	}

	private static void Cove(IslandBuilder b, LandStyle style = LandStyle.Meadows, int tier = 1)
	{
		b.MakeLand(style, 24f, 12f, 2f, 0.8f, road: false, 7f);
		float top = b.Plan.Top;
		b.Keep(0f, 0f, 13f);
		Biome(b, style, 22, 16, 9, 6);
		Dress(b, style, 10);
		Stockade(b, 11f, top, 22, 28f);
		Hearth(b, 0f, 0f, top);
		Furnish(b, 0f, 0f, top, 5, 3, table: true);
		Wreck(b, "shipwreck_karve_bow", -9f, -3f, top, 70f, 8f, 6f);
		Wreck(b, "shipwreck_karve_stern", -8f, 6f, top, 110f, -6f, 4f);
		b.Plan.Chests.Add(new IslandPlan.ObjectSpot
		{
			Prefab = "TreasureChest_meadows",
			Local = new Vector3(-3.5f, top, -4.5f),
			Yaw = 30f
		});
		Garrison(b, tier, 3, 2, 0f, 0f, 4.5f);
	}

	private static void Fort(IslandBuilder b, LandStyle style = LandStyle.BlackForest, int tier = 2)
	{
		b.MakeLand(style, 30f, 17f, 2.6f, 1.4f, road: false, 9f);
		float top = b.Plan.Top;
		b.Keep(0f, 0f, 17.5f);
		Biome(b, style, 30, 14, 12, 8);
		Dress(b, style, 12);
		for (int i = 0; i < 12; i++)
		{
			float num = 360f * (float)i / 12f;
			if (!(Mathf.Abs(Mathf.DeltaAngle(num, 0f)) < 25f))
			{
				float x = Mathf.Sin(num * (MathF.PI / 180f)) * 15f;
				float z = Mathf.Cos(num * (MathF.PI / 180f)) * 15f;
				b.Fit(b.Prop("stone_pillar", x, 0f, z, num), x, z, top);
				if (i % 2 == 0)
				{
					float num2 = num + 15f;
					float x2 = Mathf.Sin(num2 * (MathF.PI / 180f)) * 15f;
					float z2 = Mathf.Cos(num2 * (MathF.PI / 180f)) * 15f;
					b.Fit(b.Prop("stone_arch", x2, 0f, z2, num2 + 90f), x2, z2, top);
				}
			}
		}
		for (int j = 0; j < 4; j++)
		{
			float num3 = 45f + (float)j * 90f;
			float num4 = Mathf.Sin(num3 * (MathF.PI / 180f)) * 9f;
			float z3 = Mathf.Cos(num3 * (MathF.PI / 180f)) * 9f;
			Pole(b, num4, z3, top, 1.15f);
			b.Fit(b.Prop("piece_banner0" + (3 + j % 3), num4 + 0.5f, 0f, z3, num3 + 90f, 1.6f), num4 + 0.5f, z3, top + 3.59f);
			Hearth(b, Mathf.Sin((num3 + 45f) * (MathF.PI / 180f)) * 10f, Mathf.Cos((num3 + 45f) * (MathF.PI / 180f)) * 10f, top, SeaNames.Brazier);
		}
		Hearth(b, 0f, -2f, top);
		Furnish(b, 0f, -2f, top, 6, 4, table: true);
		Wreck(b, "shipwreck_vikingship_front", 11f, -8f, top, 20f, 5f, -5f);
		b.Plan.Chests.Add(new IslandPlan.ObjectSpot
		{
			Prefab = "TreasureChest_swamp",
			Local = new Vector3(-4f, top, -6f),
			Yaw = 200f
		});
		b.Plan.Chests.Add(new IslandPlan.ObjectSpot
		{
			Prefab = "TreasureChest_mountains",
			Local = new Vector3(4.5f, top, -7f),
			Yaw = 160f
		});
		Garrison(b, tier, 4, 3, 0f, -1f, 5f);
	}

	private static void Harbour(IslandBuilder b, LandStyle style = LandStyle.Plains, int tier = 3)
	{
		b.MakeLand(style, 34f, 21f, 3f, 1f, road: false, 11f);
		float top = b.Plan.Top;
		b.Keep(0f, 0f, 21.5f);
		Biome(b, style, 8, 20, 14, 8);
		Dress(b, style, 14);
		Stockade(b, 18f, top, 34, 20f);
		for (int i = 0; i < 4; i++)
		{
			float x = ((i % 2 == 0) ? (-1f) : 1f) * 2f + 12f;
			float z = ((i < 2) ? (-1f) : 1f) * 2f - 8f;
			b.Fit(b.Prop("wood_pole_log_4", x, 0f, z), x, z, float.NaN, top + 8.2f);
			b.Fit(b.Prop("wood_pole_log_4", new Vector3(x, 0f, z), 0f, new Vector3(1f, 1.15f, 1f)), x, z, top - 0.3f);
		}
		for (int j = 0; j < 2; j++)
		{
			for (int k = 0; k < 2; k++)
			{
				b.Fit(b.Prop("wood_floor", 11f + (float)j * 2f, 0f, -9f + (float)k * 2f), 11f + (float)j * 2f, -9f + (float)k * 2f, float.NaN, top + 8.5f);
			}
		}
		for (int l = 0; l < 7; l++)
		{
			float num = 40f + (float)l * 40f;
			float x2 = Mathf.Sin(num * (MathF.PI / 180f)) * 7f;
			float z2 = Mathf.Cos(num * (MathF.PI / 180f)) * 7f - 4f;
			b.Fit(b.Prop((l % 3 == 0) ? "stone_wall_4x2" : "stone_wall_2x1", x2, 0f, z2, num + 90f), x2, z2, top);
		}
		Hearth(b, 0f, -4f, top);
		Hearth(b, 6f, 6f, top, SeaNames.Brazier);
		Hearth(b, -6f, 6f, top, SeaNames.Brazier);
		Furnish(b, 0f, -4f, top, 7, 5, table: true);
		Wreck(b, "shipwreck_vikingship_rear", -14f, -10f, top, 40f, 10f, 8f);
		Wreck(b, "shipwreck_karve_bow", 16f, 6f, top, 250f, -9f, 5f);
		b.Plan.Chests.Add(new IslandPlan.ObjectSpot
		{
			Prefab = "TreasureChest_plains_stone",
			Local = new Vector3(-2.5f, top, -9f),
			Yaw = 180f
		});
		b.Plan.Chests.Add(new IslandPlan.ObjectSpot
		{
			Prefab = "TreasureChest_plains_stone",
			Local = new Vector3(3f, top, -9.5f),
			Yaw = 175f
		});
		Garrison(b, tier, 5, 4, 0f, -3f, 5.5f);
	}

	private static void Stronghold(IslandBuilder b, LandStyle style)
	{
		bool flag = style == LandStyle.Mountain;
		if (flag)
		{
			b.MakeLand(style, 58f, 19f, 16f, 2.5f, road: true);
		}
		else
		{
			b.MakeLand(style, 38f, 19f, 3f, 1.6f);
		}
		float top = b.Plan.Top;
		b.Keep(0f, 0f, 19.5f);
		if (flag)
		{
			Biome(b, style, 24, 6, 26, 10);
		}
		else
		{
			Biome(b, style, 34, 26, 14, 8);
		}
		if (flag)
		{
			b.Wrecks(WreckedDeepNorth, 5, 82f, 125f, 2.2f);
		}
		else
		{
			b.Wrecks(Wrecked, 5, 55f, 100f, 2.2f);
		}
		List<StampPiece> list = new List<StampPiece>();
		foreach (StampPiece item in IslandBlueprint.Load("sea_stronghold.blueprint"))
		{
			if (item.Prefab == "wood_door" || item.Prefab == "wood_gate")
			{
				b.Plan.Fixed.Add(new IslandPlan.ObjectSpot
				{
					Prefab = ((item.Prefab == "wood_door") ? SeaNames.Door : SeaNames.Gate),
					Local = new Vector3(item.Position.x, top + item.Position.y, item.Position.z),
					Exact = true,
					Rot = item.Rotation
				});
			}
			else
			{
				list.Add(item);
			}
		}
		b.Plan.Stamp = list;
		b.Plan.StampTop = top;
		int num = TierOfStyle(style);
		Hearth(b, -3f, 2f, top);
		Hearth(b, 3f, -2f, top);
		b.Plan.Chests.Add(new IslandPlan.ObjectSpot
		{
			Prefab = (flag ? "TreasureChest_mountains" : "TreasureChest_meadows"),
			Local = new Vector3(2f, top, 4f),
			Low = top - 0.8f,
			High = top + 1.5f
		});
		b.Plan.Chests.Add(new IslandPlan.ObjectSpot
		{
			Prefab = (flag ? "TreasureChest_swamp" : "TreasureChest_meadows_01"),
			Local = new Vector3(-3.5f, top, -3f),
			Low = top - 0.8f,
			High = top + 1.5f
		});
		int num2 = (flag ? 6 : 5);
		int num3 = (flag ? 5 : 4);
		Spot(b, SeaCorsairs.IdOf(num, CorsairRole.Captain), 0f, 3f, top - 0.8f, top + 1.5f);
		for (int i = 0; i < num2; i++)
		{
			Candidate(b, SeaCorsairs.Pick(num, CorsairRole.Raider), 4f, 15f, top - 0.8f, top + 1.5f);
		}
		for (int j = 0; j < num3; j++)
		{
			Candidate(b, SeaCorsairs.Pick(num, (num < 4 || j % 3 != 2) ? CorsairRole.Archer : CorsairRole.Mage), 3f, 11f, top + 2.2f, top + 11f);
		}
		Candidate(b, SeaCorsairs.Pick(num, CorsairRole.Archer), 3f, 11f, top - 0.8f, top + 1.5f);
	}

	private static void Spot(IslandBuilder b, string prefab, float x, float z, float low, float high)
	{
		b.Plan.Creatures.Add(new IslandPlan.SpawnSpot
		{
			Prefab = prefab,
			Local = new Vector3(x, 0f, z),
			Yaw = b.Between(0f, 360f),
			Low = low,
			High = high
		});
	}

	private static void Candidate(IslandBuilder b, string prefab, float from, float to, float low, float high)
	{
		float f = b.Between(0f, 6.2832f);
		float num = b.Between(from, to);
		Spot(b, prefab, Mathf.Sin(f) * num, Mathf.Cos(f) * num, low, high);
	}

	private static void Torch(IslandBuilder b, float x, float z)
	{
		float num = b.Ground.Height(x, z);
		b.Plan.Fixed.Add(new IslandPlan.ObjectSpot
		{
			Prefab = SeaNames.Torch,
			Local = new Vector3(x, num, z),
			Yaw = b.Between(0f, 360f),
			Low = num - 0.8f,
			High = num + 1.2f
		});
	}

	private static void Crates(IslandBuilder b, float cx, float cz, int count, float spread)
	{
		for (int i = 0; i < count; i++)
		{
			float x = cx + b.Between(0f - spread, spread);
			float z = cz + b.Between(0f - spread, spread);
			float num = b.Ground.Height(x, z);
			GameObject gameObject = b.Prop(b.Pick(YardCrates), x, num, z, b.Between(0f, 360f));
			if (!(gameObject == null))
			{
				b.Fit(gameObject, x, z, num - 0.02f);
				if (b.Next() < 0.35f)
				{
					float bottom = IslandBuilder.Box(gameObject).max.y - b.Root.position.y;
					b.Fit(b.Prop(b.Pick(YardCrates), x, num, z, b.Between(0f, 360f)), x, z, bottom);
				}
			}
		}
	}

	private static void Cart(IslandBuilder b, float x, float z, float yaw)
	{
		float num = b.Ground.Height(x, z);
		bool removeJoints = Scenery.RemoveJoints;
		Scenery.RemoveJoints = true;
		GameObject go;
		try
		{
			go = b.Prop("Cart", new Vector3(x, num, z), yaw, Vector3.one);
		}
		finally
		{
			Scenery.RemoveJoints = removeJoints;
		}
		b.Fit(go, x, z, num - 0.02f);
	}

	internal static Land TerrainLand(string kind, int site)
	{
		Land land = null;
		switch (kind)
		{
		case "stronghold_meadows":
			land = new Land(site, NewYard(), 6f, 0.6f);
			break;
		case "belmont":
			land = new Land(site, NewBelmont(), 4f, 4f);
			break;
		case "fort_torment":
			land = new Land(site, NewFort(), 3f, 0f);
			break;
		}
		if (land != null)
		{
			land.Snap = SeaPieces.LoadTerrain(kind);
			land.Frozen = land.Snap != null && File.Exists(SeaPieces.ThingsFile(kind));
		}
		return land;
	}

	internal static string BiomeName(string kind)
	{
		if (!(kind == "belmont"))
		{
			if (!(kind == "fort_torment"))
			{
				return "Corsair Cove";
			}
			return "Fort Torment";
		}
		return "The Belmont";
	}

	internal static float Radius(string kind)
	{
		if (!(kind == "fort_torment"))
		{
			return 105f;
		}
		return 230f;
	}

	internal static YardShape NewBelmont()
	{
		return new YardShape
		{
			Disc = 82f,
			Box = false,
			UsePad = false,
			Inland = 4f,
			BeachWidth = 8f,
			HillFrom = 46f,
			HillSlope = 14f,
			PlantFree = 46f
		};
	}

	internal static YardShape NewFort()
	{
		return new YardShape
		{
			Disc = 125f,
			Box = false,
			UsePad = false,
			Inland = 3f,
			BeachWidth = 1f,
			HillFrom = 125f,
			HillSlope = 1f,
			ShelfBase = -12f
		};
	}

	private static void CampFire(IslandBuilder b, float x, float z)
	{
		float num = b.Ground.Height(x, z);
		if (!(num < 1.5f))
		{
			b.Plan.Fixed.Add(new IslandPlan.ObjectSpot
			{
				Prefab = SeaNames.Fire,
				Local = new Vector3(x, num, z),
				Low = num - 0.8f,
				High = num + 1.2f
			});
		}
	}

	private static StampPiece Real(string prefab, Vector3 pos, Quaternion rot, bool damaged = false, bool location = false)
	{
		return new StampPiece
		{
			Prefab = prefab,
			Position = pos,
			Rotation = rot,
			Scale = Vector3.one,
			Damaged = damaged,
			Location = location
		};
	}

	private static bool FreeLand(IslandBuilder b, YardShape yard, float x, float z, float margin)
	{
		Land ground = b.Ground;
		if (ground.ShoreDistance(x, z) > -5f || ground.Height(x, z) < 2.4f)
		{
			return false;
		}
		if (Mathf.Abs(x) < 14f && z > -14f && z < 15f)
		{
			return false;
		}
		if (Mathf.Abs(x) < yard.PadHalfX + 4f && z > yard.PadZ - yard.PadHalfZ - 4f && z < yard.PadZ + yard.PadHalfZ + 4f)
		{
			return false;
		}
		foreach (YardShape.Plot plot in yard.Plots)
		{
			float num = x - plot.X;
			float num2 = z - plot.Z;
			if (num * num + num2 * num2 < (plot.R + margin) * (plot.R + margin))
			{
				return false;
			}
		}
		return true;
	}

	private static bool AnyLand(IslandBuilder b, YardShape yard, float margin, out float x, out float z)
	{
		for (int i = 0; i < 60; i++)
		{
			float f = b.Between(0f, 6.2832f);
			float num = b.Between(17f, 40f);
			x = Mathf.Cos(f) * num;
			z = Mathf.Sin(f) * num;
			if (FreeLand(b, yard, x, z, margin))
			{
				return true;
			}
		}
		x = 0f;
		z = 0f;
		return false;
	}

	private static void Scatter(IslandBuilder b, YardShape yard)
	{
		_ = new string[2] { "rock4_coast", "Rock_7_meadows" };
		string[] list = new string[3] { "Bush01", "shrub_2", "Bush02_en" };
		string[] list2 = new string[3] { "stone_wall_1x1", "stone_wall_2x1", "stone_floor_2x2" };
		for (int i = 0; i < 8; i++)
		{
			if (AnyLand(b, yard, 3f, out var x, out var z))
			{
				float num = b.Ground.Height(x, z);
				b.Plan.Real.Add(Real(b.Pick(list2), new Vector3(x, num + 0.2f, z), Quaternion.Euler(b.Between(-25f, 25f), b.Between(0f, 360f), b.Between(-25f, 25f))));
			}
		}
		for (int j = 0; j < 7; j++)
		{
			if (AnyLand(b, yard, 3f, out var x2, out var z2))
			{
				int num2 = 1 + (int)(b.Next() * 3f);
				for (int k = 0; k < num2; k++)
				{
					float x3 = x2 + b.Between(-1.2f, 1.2f);
					float z3 = z2 + b.Between(-1.2f, 1.2f);
					float num3 = b.Ground.Height(x3, z3);
					b.Plan.Real.Add(Real("stake_wall", new Vector3(x3, num3 + 0.1f, z3), Quaternion.Euler(b.Between(5f, 60f), b.Between(0f, 360f), 0f)));
				}
			}
		}
		for (int l = 0; l < 12; l++)
		{
			if (AnyLand(b, yard, 2f, out var x4, out var z4))
			{
				b.Plan.Real.Add(Real(b.Pick(list), new Vector3(x4, b.Ground.Height(x4, z4) - 0.1f, z4), Quaternion.Euler(0f, b.Between(0f, 360f), 0f)));
			}
		}
	}

	private static void Farm(IslandBuilder b, YardShape.Plot plot)
	{
		float h = plot.H;
		for (int i = 0; i < 3; i++)
		{
			float f = (float)i * 2.094f + 0.4f;
			b.Plan.Real.Add(Real("RaspberryBush", new Vector3(plot.X + Mathf.Cos(f) * 1.4f, h, plot.Z + Mathf.Sin(f) * 1.4f), Quaternion.Euler(0f, b.Between(0f, 360f), 0f)));
		}
		for (int j = 0; j < 4; j++)
		{
			for (int k = -1; k <= 1; k++)
			{
				Quaternion quaternion = Quaternion.Euler(0f, (float)j * 90f, 0f);
				Vector3 vector = quaternion * new Vector3((float)k * 2f, 0f, 3.2f);
				b.Plan.Real.Add(Real("wood_fence", new Vector3(plot.X + vector.x, h, plot.Z + vector.z), quaternion));
			}
		}
	}

	private static void MeadowYard(IslandBuilder b)
	{
		YardShape yard = NewYard();
		b.MakeYardLand(yard, 16f, 6f, 0.6f);
		yard = b.Ground.Yard;
		float top = b.Plan.Top;
		float padHeight = yard.PadHeight;
		b.Keep(0f, 0f, 16.5f);
		b.Keep(0f, yard.PadZ, 18f);
		foreach (YardShape.Plot plot in yard.Plots)
		{
			b.Keep(plot.X, plot.Z, plot.R + 2f);
		}
		if (!b.Plan.RealTerrain)
		{
			Biome(b, LandStyle.Meadows, 6, 7, 4, 3);
		}
		b.ShoreWrecks(ShoreWrecked, 4, (float x, float z) => z > 5f && Mathf.Abs(x) < 30f);
		Quaternion quaternion = Quaternion.Euler(0f, 180f, 0f);
		Quaternion quaternion2 = Quaternion.Euler(0f, -90f, 0f);
		List<StampPiece> list = IslandBlueprint.Load("sea_shipyard.blueprint");
		StampPiece stampPiece = default;
		bool flag = false;
		foreach (StampPiece item in list)
		{
			if (item.Prefab == "Karve")
			{
				stampPiece = item;
				flag = true;
				break;
			}
		}
		List<StampPiece> list2 = new List<StampPiece>();
		if (flag)
		{
			Vector3 vector = stampPiece.Rotation * Vector3.forward;
			vector.y = 0f;
			vector.Normalize();
			Vector3 vector2 = new Vector3(vector.z, 0f, 0f - vector.x);
			foreach (StampPiece item2 in list)
			{
				Vector3 vector3 = item2.Position - stampPiece.Position;
				if (Mathf.Abs(vector3.x * vector.x + vector3.z * vector.z) <= 8f && Mathf.Abs(vector3.x * vector2.x + vector3.z * vector2.z) <= 5f)
				{
					list2.Add(item2);
				}
			}
		}
		else
		{
			SeaLog.Warn("island stronghold_meadows: the shipyard blueprint has no Karve.");
		}
		Vector3 zero = Vector3.zero;
		foreach (StampPiece item3 in list2)
		{
			zero += new Vector3(item3.Position.x, 0f, item3.Position.z);
		}
		if (list2.Count > 0)
		{
			zero /= (float)list2.Count;
		}
		Vector3 vector4 = quaternion2 * zero;
		Vector3 vector5 = new Vector3(0f - vector4.x, padHeight - 3.45f, yard.PadZ - 2f - vector4.z);
		List<StampPiece> list3 = new List<StampPiece>();
		if (flag)
		{
			list3.Add(new StampPiece
			{
				Prefab = "Karve",
				Position = quaternion2 * stampPiece.Position + vector5,
				Rotation = quaternion2 * stampPiece.Rotation,
				Scale = stampPiece.Scale
			});
		}
		b.Plan.Stamp = list3;
		b.Plan.StampTop = 0f;
		List<StampPiece> list4 = SeaPieces.LoadFile("stronghold_meadows");
		List<StampPiece> list5 = SeaPieces.LoadThings("stronghold_meadows");
		if (list5.Count > 0)
		{
			b.Plan.Real.AddRange(list5);
			b.Plan.Frozen = true;
		}
		if (list4.Count > 0)
		{
			b.Plan.Real.AddRange(list4);
		}
		else
		{
			foreach (StampPiece item4 in IslandBlueprint.Load("sea_stronghold.blueprint"))
			{
				Vector3 vector6 = quaternion * item4.Position;
				b.Plan.Real.Add(Real(item4.Prefab, new Vector3(vector6.x, top + vector6.y, vector6.z), quaternion * item4.Rotation, damaged: true));
			}
			foreach (StampPiece item5 in list2)
			{
				if (item5.Prefab != "Karve")
				{
					b.Plan.Real.Add(Real(item5.Prefab, quaternion2 * item5.Position + vector5, quaternion2 * item5.Rotation));
				}
			}
			string[] array = new string[4] { "WoodHouse2", "WoodHouse5", "WoodHouse7", "WoodHouse12" };
			int num = 0;
			foreach (YardShape.Plot plot2 in yard.Plots)
			{
				if (plot2.Kind == 0 && num < array.Length)
				{
					b.Plan.Real.Add(Real(array[num++], new Vector3(plot2.X, plot2.H, plot2.Z), Quaternion.Euler(0f, b.Between(0f, 360f), 0f), damaged: true, location: true));
				}
				else if (plot2.Kind == 1)
				{
					Farm(b, plot2);
				}
			}
			Scatter(b, yard);
			CampFire(b, -8f, 18f);
			CampFire(b, 8f, 18f);
			CampFire(b, 0f, -21f);
			CampFire(b, -23f, -14f);
			CampFire(b, 20f, -2f);
			CampFire(b, 0f, 47f);
			Torch(b, -4f, 15f);
			Torch(b, 4f, 15f);
			Torch(b, -10f, 35f);
			Torch(b, 10f, 35f);
			Torch(b, -10f, 44f);
			Torch(b, 10f, 44f);
		}
		b.Plan.Chests.Add(new IslandPlan.ObjectSpot
		{
			Prefab = "TreasureChest_meadows",
			Local = new Vector3(-2f, top, -4f),
			Low = top - 0.8f,
			High = top + 1.5f
		});
		Spot(b, SeaCorsairs.IdOf(1, CorsairRole.Captain), 0f, -3f, top - 0.8f, top + 1.5f);
		for (int num2 = 0; num2 < 3; num2++)
		{
			Candidate(b, SeaCorsairs.IdOf(1, CorsairRole.Raider), 4f, 13f, top - 0.8f, top + 1.5f);
		}
		for (int num3 = 0; num3 < 2; num3++)
		{
			Candidate(b, SeaCorsairs.IdOf(1, CorsairRole.Axeman), 4f, 13f, top - 0.8f, top + 1.5f);
		}
		Candidate(b, SeaCorsairs.IdOf(1, CorsairRole.Brute), 4f, 11f, top - 0.8f, top + 1.5f);
		for (int num4 = 0; num4 < 4; num4++)
		{
			Candidate(b, SeaCorsairs.IdOf(1, CorsairRole.Archer), 3f, 11f, top + 2.2f, top + 11f);
		}
		Candidate(b, SeaCorsairs.IdOf(1, CorsairRole.Archer), 3f, 11f, top - 0.8f, top + 1.5f);
		Spot(b, SeaCorsairs.IdOf(1, CorsairRole.Axeman), -6f, yard.PadZ - 8f, padHeight - 1f, padHeight + 1.8f);
		Spot(b, SeaCorsairs.IdOf(1, CorsairRole.Brute), 7f, yard.PadZ - 7f, padHeight - 1f, padHeight + 1.8f);
		Spot(b, SeaCorsairs.IdOf(1, CorsairRole.Archer), 0f, yard.PadZ - 10f, padHeight - 1f, padHeight + 1.8f);
	}

	private static void BlueprintIsland(IslandBuilder b, string kind, string file, float groundY, Vector3 shift)
	{
		if (!b.UseTerrain(groundY))
		{
			SeaLog.Warn("island " + kind + ": it needs real terrain (the setting RealTerrain) and has none: left empty.");
			return;
		}
		List<StampPiece> list = SeaPieces.LoadFile(kind);
		List<StampPiece> list2 = SeaPieces.LoadThings(kind);
		if (list2.Count > 0)
		{
			b.Plan.Real.AddRange(list2);
			b.Plan.Frozen = true;
		}
		if (list.Count > 0)
		{
			b.Plan.Real.AddRange(list);
		}
		else
		{
			foreach (StampPiece item in IslandBlueprint.Load(file))
			{
				b.Plan.Real.Add(new StampPiece
				{
					Prefab = item.Prefab,
					Position = new Vector3(item.Position.x + shift.x, groundY + item.Position.y, item.Position.z + shift.z),
					Rotation = item.Rotation,
					Scale = item.Scale
				});
			}
			if (kind == "belmont")
			{
				BelmontDress(b);
			}
		}
		b.Plan.Chests.Add(new IslandPlan.ObjectSpot
		{
			Prefab = "TreasureChest_meadows",
			Local = new Vector3(0f, groundY, 0f),
			Low = groundY - 1f,
			High = groundY + 4f
		});
		int num = TierOfStyle(StyleFor(kind, b.Site));
		bool flag = kind == "fort_torment";
		float to = (flag ? 100f : 40f);
		int num2 = (flag ? 14 : 9);
		int num3 = (flag ? 9 : 6);
		Spot(b, SeaCorsairs.IdOf(num, CorsairRole.Captain), 0f, 3f, groundY - 1.5f, groundY + 4f);
		for (int i = 0; i < num2; i++)
		{
			Candidate(b, SeaCorsairs.Pick(num, CorsairRole.Raider), 6f, to, groundY - 1.5f, groundY + 4f);
		}
		for (int j = 0; j < num3; j++)
		{
			Candidate(b, SeaCorsairs.Pick(num, (num < 4 || j % 3 != 2) ? CorsairRole.Archer : CorsairRole.Mage), 6f, to, groundY - 1.5f, groundY + 6f);
		}
	}

	private static void Belmont(IslandBuilder b)
	{
		BlueprintIsland(b, "belmont", "sea_belmont.blueprint", 4f, new Vector3(-1.3f, 0f, 13.4f));
	}

	private static bool RingPoint(IslandBuilder b, float from, float to, out float x, out float z)
	{
		for (int i = 0; i < 60; i++)
		{
			float f = b.Between(0f, 6.2832f);
			float num = b.Between(from, to);
			x = Mathf.Cos(f) * num;
			z = Mathf.Sin(f) * num;
			if (b.Ground.ShoreDistance(x, z) < -6f && b.Ground.Height(x, z) > 2.5f)
			{
				return true;
			}
		}
		x = 0f;
		z = 0f;
		return false;
	}

	private static void BelmontDress(IslandBuilder b)
	{
		string[] list = new string[6] { "Beech_small1", "Beech_small2", "Birch1", "Birch2", "Oak1", "Beech1" };
		string[] list2 = new string[5] { "Bush01", "Bush02_en", "shrub_2", "RaspberryBush", "BlueberryBush" };
		for (int i = 0; i < 12; i++)
		{
			if (RingPoint(b, 50f, 76f, out var x, out var z))
			{
				b.Plan.Real.Add(Real(b.Pick(list), new Vector3(x, b.Ground.Height(x, z) - 0.05f, z), Quaternion.Euler(0f, b.Between(0f, 360f), 0f)));
			}
		}
		for (int j = 0; j < 26; j++)
		{
			if (RingPoint(b, 42f, 78f, out var x2, out var z2))
			{
				b.Plan.Real.Add(Real(b.Pick(list2), new Vector3(x2, b.Ground.Height(x2, z2) - 0.05f, z2), Quaternion.Euler(0f, b.Between(0f, 360f), 0f)));
			}
		}
		for (int k = 0; k < 9; k++)
		{
			if (RingPoint(b, 38f, 70f, out var x3, out var z3))
			{
				CampFire(b, x3, z3);
			}
		}
	}

	private static void FortTorment(IslandBuilder b)
	{
		BlueprintIsland(b, "fort_torment", "sea_fort.blueprint", 3.1f, new Vector3(-2.5f, 0f, 4.6f));
	}

	private static void BoneIsle(IslandBuilder b)
	{
		b.MakeLand(LandStyle.Meadows, 22f, 11f, 2f, 0.9f, road: false, 6f);
		float top = b.Plan.Top;
		b.Keep(0f, 0f, 12f);
		Biome(b, LandStyle.Meadows, 12, 14, 9, 5);
		Ruin(b, "StoneTowerRuins07", 0f, 0f, top, 0f, 1f);
		for (int i = 0; i < 7; i++)
		{
			float f = b.Between(0f, 6.28f);
			float num = b.Between(4f, 10f);
			float x = Mathf.Sin(f) * num;
			float z = Mathf.Cos(f) * num;
			b.Fit(b.Prop((i % 2 == 0) ? "skull_pile" : "bone_stack", x, 0f, z, b.Between(0f, 360f)), x, z, top);
		}
		for (int j = 0; j < 4; j++)
		{
			float f2 = b.Between(0f, 6.28f);
			float num2 = b.Between(5f, 10f);
			float x2 = Mathf.Sin(f2) * num2;
			float z2 = Mathf.Cos(f2) * num2;
			b.Fit(b.Prop("LargeBone", x2, 0f, z2, b.Between(0f, 360f)), x2, z2, top);
		}
		Hearth(b, 0f, 5f, top, SeaNames.Brazier);
		b.Plan.Chests.Add(new IslandPlan.ObjectSpot
		{
			Prefab = "TreasureChest_meadows_combat",
			Local = new Vector3(0f, top, -3f),
			Yaw = 0f
		});
		for (int k = 0; k < 4; k++)
		{
			Around(b, "Skeleton", 0f, 0f, 7f, k, 4);
		}
		Around(b, "Skeleton_Poison", 0f, 0f, 3f, 0.3f, 2);
		Around(b, "Skeleton_Poison", 0f, 0f, 3f, 1.3f, 2);
		Pickables(b, top, 6, "Pickable_Flint", 3, "Pickable_Stone");
	}

	private static void TrollRock(IslandBuilder b)
	{
		b.MakeLand(LandStyle.Mountain, 28f, 14f, 3f, 3f, road: false, 8f);
		float top = b.Plan.Top;
		b.Keep(0f, 0f, 15f);
		Biome(b, LandStyle.Mountain, 14, 4, 16, 8);
		Ruin(b, "StoneCircle", 0f, 0f, top, 0f, 1.3f);
		Ruin(b, "Dolmen01", 9f, -7f, top, 30f, 1.4f);
		Hearth(b, 0f, 0f, top, SeaNames.Brazier);
		b.Plan.Chests.Add(new IslandPlan.ObjectSpot
		{
			Prefab = "TreasureChest_trollcave",
			Local = new Vector3(-6f, top, -8f),
			Yaw = 40f
		});
		Around(b, "Troll", 0f, 0f, 6f, 0f, 2);
		Around(b, "Troll", 0f, 0f, 6f, 1f, 2);
		Around(b, "Greydwarf_Elite", 0f, 0f, 10f, 0.2f, 3);
		Around(b, "Greydwarf_Elite", 0f, 0f, 10f, 1.2f, 3);
		Around(b, "Greydwarf_Shaman", 0f, 0f, 9f, 2.1f, 3);
		Pickables(b, top, 5, "Pickable_Stone", 4, "Pickable_Branch");
	}

	private static void DrownedIsle(IslandBuilder b)
	{
		b.MakeLand(LandStyle.Swamp, 26f, 13f, 2f, 0.9f, road: false, 8f);
		float top = b.Plan.Top;
		b.Keep(0f, 0f, 14f);
		Biome(b, LandStyle.Swamp, 18, 10, 8, 6);
		Ruin(b, "SwampRuin2", 0f, -1f, top, 0f, 1f);
		Ruin(b, "Grave1", -9f, 5f, top, 20f, 1f);
		Ruin(b, "Grave1", 9f, 4f, top, -30f, 1f);
		for (int i = 0; i < 6; i++)
		{
			float f = b.Between(0f, 6.28f);
			float num = b.Between(10f, 13f);
			float x = Mathf.Sin(f) * num;
			float z = Mathf.Cos(f) * num;
			b.Fit(b.Prop((i % 2 == 0) ? "stone_pillar" : "stone_arch", x, 0f, z, b.Between(0f, 360f)), x, z, top);
		}
		for (int j = 0; j < 3; j++)
		{
			float f2 = 120f * (float)j * (MathF.PI / 180f) + 0.4f;
			b.Plan.Fixed.Add(new IslandPlan.ObjectSpot
			{
				Prefab = SeaNames.RiteBrazier,
				Local = new Vector3(Mathf.Sin(f2) * 9f, top, Mathf.Cos(f2) * 9f - 1f)
			});
		}
		b.Plan.Rite = new IslandPlan.ObjectSpot
		{
			Prefab = "TreasureChest_blackforest",
			Local = new Vector3(0f, top, -1f),
			Yaw = 0f
		};
		for (int k = 0; k < 4; k++)
		{
			Around(b, "Draugr", 0f, -1f, 7f, k, 4);
		}
		Around(b, "Draugr_Elite", 0f, -1f, 3f, 0.2f, 2);
		Around(b, "Draugr_Ranged", 0f, -1f, 9f, 0.5f, 2);
		Around(b, "Draugr_Ranged", 0f, -1f, 9f, 1.5f, 2);
		Pickables(b, top, 5, "Pickable_Mushroom", 3, "Pickable_Thistle");
	}

	private static void Pickables(IslandBuilder b, float top, int a, string first, int c, string second)
	{
		for (int i = 0; i < a + c; i++)
		{
			float f = b.Between(0f, 6.28f);
			float num = b.Between(5f, 11f);
			b.Plan.Fixed.Add(new IslandPlan.ObjectSpot
			{
				Prefab = ((i < a) ? first : second),
				Local = new Vector3(Mathf.Sin(f) * num, top, Mathf.Cos(f) * num),
				Yaw = b.Between(0f, 360f)
			});
		}
	}

	private static void Ruin(IslandBuilder b, string location, float x, float z, float top, float yaw, float scale)
	{
		GameObject gameObject = b.Prop(location, new Vector3(x, top, z), yaw, Vector3.one * scale);
		if (!(gameObject == null))
		{
			b.Fit(gameObject, x, z, top - 0.15f);
		}
	}
}
