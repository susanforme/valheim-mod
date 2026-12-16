using System;
using System.Collections;
using System.Collections.Generic;
using HypnoCode.Dungeons;
using HypnoCode.Sea;
using ImmersiveTrader;
using UnityEngine;

namespace HypnoCode.ItIsle;

public sealed class LevCastle : MonoBehaviour
{
	private struct Thing
	{
		internal string Prefab;

		internal Vector3 Local;

		internal float Yaw;
	}

	private struct Man
	{
		internal CorsairRole Role;

		internal Vector3 Local;

		internal float Yaw;

		internal int Room;

		internal bool Post;

		internal bool Roam;

		internal bool Seek;

		internal bool High;

		internal bool Guard;
	}

	private sealed class Places3
	{
		private readonly Dictionary<Vector3Int, List<Vector3>> cells = new Dictionary<Vector3Int, List<Vector3>>();

		internal int Count;

		internal void Add(Vector3 p)
		{
			Vector3Int key = Vector3Int.FloorToInt(p);
			if (!cells.TryGetValue(key, out var value))
			{
				value = (cells[key] = new List<Vector3>());
			}
			value.Add(p);
			Count++;
		}

		internal bool Has(Vector3 p)
		{
			Vector3Int vector3Int = Vector3Int.FloorToInt(p);
			for (int i = -1; i <= 1; i++)
			{
				for (int j = -1; j <= 1; j++)
				{
					for (int k = -1; k <= 1; k++)
					{
						if (!cells.TryGetValue(vector3Int + new Vector3Int(i, j, k), out var value))
						{
							continue;
						}
						foreach (Vector3 item in value)
						{
							if ((item - p).sqrMagnitude < 0.01f)
							{
								return true;
							}
						}
					}
				}
			}
			return false;
		}
	}

	private struct Part
	{
		internal string Prefab;

		internal Vector3 At;

		internal Quaternion Turn;
	}

	private struct Spot
	{
		internal int X;

		internal int Z;

		internal Vector3 At;
	}

	private const string ArchRoom = "CharredRuins_new03";

	private const string FloorStone = "Ashlands_Floor";

	private const string FloorSlabName = "Ashlands_floor_large";

	private const string SeaRock = "cliff_ashlands4";

	private static readonly Vector3 SeaRockPoint = new Vector3(-0.2f, 0f, 4.5f);

	private const float SeaRockHeight = 41.9f;

	internal const int FortBasketLever = 7;

	private const int FortDeepVersion = 541;

	private const float OldSunk = 9.4f;

	private static readonly Vector3 BasketFoot = new Vector3(-0.08f, 30.28f, 35.16f);

	private static readonly Vector3 BasketChain = new Vector3(-10.5f, 0f, 48f);

	private static readonly Vector3 BasketLeverAt = new Vector3(9.6f, 18.4f, 32.6f);

	private const float BasketFloor = 24.5f;

	internal static readonly Vector3 HighCentre = new Vector3(-19.5f, 28.4f, 17f);

	internal const float HighRadius = 8.5f;

	private static readonly Vector3 HighChest = new Vector3(-17.2f, 28.4f, 20f);

	private static readonly Vector3 HighKeeper = new Vector3(-18.6f, 28.4f, 18.2f);

	private static readonly Vector3 LiftExit = new Vector3(-19.25f, 28.4f, 23.8f);

	private bool mechanisms;

	private const string PuzzleId = "levcb";

	private const string LiftTorchId = "belmont_lift_torches_9";

	private static readonly Vector3 BridgeLever = new Vector3(-11.4f, 13.4f, -20.75f);

	internal const string PrefabName = "it_lev_castle";

	private const float BossDelay = 12f;

	internal const float Radius = 150f;

	private static readonly string[] Shards = new string[7] { "IT_MeadowsShard", "IT_BlackForestShard", "IT_SwampShard", "IT_MountainsShard", "IT_PlainsShard", "IT_MistlandsShard", "IT_AshlandsShard" };

	internal const int Slots = 40;

	private static readonly int TagKey = "itdung_sea_isl".GetStableHashCode();

	private static readonly string[] Offering = new string[2] { "sfx_offering", "vfx_offering" };

	private static readonly string[] SummonStart = new string[3] { "vfx_prespawn", "sfx_prespawn", "sfx_prespawn_vibration_only" };

	private static readonly string[] SummonDone = new string[3] { "vfx_spawn", "sfx_spawn", "sfx_spawn_vibration_only" };

	private static readonly Vector3 ChestSpot = new Vector3(-2f, 0f, -4f);

	private static readonly Vector3 KeeperSpot = new Vector3(1.5f, 0f, -2.5f);

	internal static readonly List<LevCastle> All = new List<LevCastle>();

	private ZNetView view;

	private LevIsland island;

	private bool ready;

	private bool stamping;

	private float nextTick;

	private readonly List<StampPiece> real = new List<StampPiece>();

	private readonly List<Thing> things = new List<Thing>();

	private readonly List<Man> men = new List<Man>();

	private LevTemplate template;

	private bool templateRead;

	private static readonly string[] Wrecked = new string[6] { "ShipWreck01", "ShipWreck02", "ShipWreck03", "ShipWreck04", "ShipWreck01_DN", "ShipWreck02_DN" };

	private static readonly string[] Houses = new string[4] { "WoodHouse2", "WoodHouse5", "WoodHouse7", "WoodHouse12" };

	private static readonly Vector3[] HousePlots = new Vector3[4]
	{
		new Vector3(-30f, 0f, 6f),
		new Vector3(30f, 0f, 10f),
		new Vector3(-12f, 0f, -30f),
		new Vector3(14f, 0f, -31f)
	};

	private static readonly Vector3 FarmPlot = new Vector3(26f, 0f, -14f);

	private static readonly Vector2[] Fires = new Vector2[6]
	{
		new Vector2(-8f, 18f),
		new Vector2(8f, 18f),
		new Vector2(0f, -21f),
		new Vector2(-23f, -14f),
		new Vector2(20f, -2f),
		new Vector2(-20f, 30f)
	};

	private static readonly Vector2[] Torches = new Vector2[6]
	{
		new Vector2(-4f, 15f),
		new Vector2(4f, 15f),
		new Vector2(-10f, 35f),
		new Vector2(12.5f, 35f),
		new Vector2(-10f, 42f),
		new Vector2(10f, 42f)
	};

	private System.Random rng;

	private string yardShip;

	private readonly LevGrid[] grids = new LevGrid[3 + MistvaleRooms.Length];

	private bool offeringShown;

	internal const int BridgeLeverNumber = 4;

	internal const int GrateLeverNumber = 5;

	private static readonly Vector3 LeverSpot = new Vector3(5.5f, 18.1f, -25f);

	private static readonly Vector3 HiddenChest = new Vector3(3.17f, 5.04f, -37.14f);

	private static readonly Vector3 GrateSpot = new Vector3(-2.89f, 12.92f, -31.37f);

	private static readonly Vector3 TableSpot = new Vector3(14.39f, 17.11f, -37.38f);

	private static readonly Vector3 ChairSpot = new Vector3(12.81f, 17.44f, -37.26f);

	private const float GrateDepth = 2f;

	private const float GrateSeconds = 3f;

	private float yardOut = float.NaN;

	private static readonly Vector3[] GuardPlaces = new Vector3[4]
	{
		new Vector3(5.35f, 12.1f, -9f),
		new Vector3(5.35f, 12.1f, 3f),
		new Vector3(5.35f, 12.1f, 23f),
		new Vector3(7.5f, 4f, 34f)
	};

	private static readonly string[] Ruins = new string[9] { "Ruin1", "StoneHouse3", "StoneHouse4", "Ruin2", "StoneTowerRuins03", "StoneTowerRuins07", "StoneTowerRuins08", "StoneTowerRuins09", "StoneTowerRuins10" };

	private readonly List<Vector3> taken = new List<Vector3>();

	private readonly List<Vector3> plots = new List<Vector3>();

	private readonly List<Vector3> zones = new List<Vector3>();

	internal const int FortLeverNumber = 6;

	private const int FortVersion = 539;

	private const string FortPole = "woodiron_pole";

	private const string CraneFoot = "Piece_grausten_floor_2x2";

	private static readonly Vector3 WalkFrom = new Vector3(28.8f, 0f, -4.7f);

	private static readonly Vector3 WalkTo = new Vector3(9.2f, 0f, -29.2f);

	private const float DeckAtFrom = 31.346f;

	private const float DeckSlope = 0.1058f;

	private const float DeckDown = 23f;

	private const float LowerSeconds = 8f;

	private static readonly Vector3[] WalkFeet = new Vector3[2]
	{
		new Vector3(43.43f, 30.37f, 3.04f),
		new Vector3(-0.01f, 34.02f, -42.93f)
	};

	private const float Joint = 2.13f;

	private static readonly Vector2[] LeverPlaces = new Vector2[8]
	{
		new Vector2(22f, -4.3f),
		new Vector2(22f, -5f),
		new Vector2(23f, -4.5f),
		new Vector2(21f, -4.5f),
		new Vector2(22f, -6f),
		new Vector2(23.5f, -5.5f),
		new Vector2(20.5f, -5.5f),
		new Vector2(24f, -4.3f)
	};

	private const float PlatformFloor = 22.2f;

	private static readonly Vector3[] OuterTowers = new Vector3[8]
	{
		new Vector3(67.4f, 24f, 55.8f),
		new Vector3(65.4f, 28f, -67.5f),
		new Vector3(1.2f, 22f, -90.9f),
		new Vector3(-55.4f, 28f, -62.9f),
		new Vector3(-61.2f, 28f, 52.1f),
		new Vector3(1.6f, 28f, 81.7f),
		new Vector3(90f, 28f, -1.4f),
		new Vector3(-84.9f, 24f, -4.6f)
	};

	private List<StampPiece> fort;

	private List<KeyValuePair<Vector3, Vector3>> craneLines;

	private const string GrauBlock = "Piece_grausten_pillarbeam_medium";

	private const string Footing = "Piece_grausten_pillarbase_medium";

	private const string GrauArch = "Piece_grausten_wall_arch";

	private const string GrauRoof = "piece_grausten_roof_45";

	private const string Metal = "Piece_flametal_beam";

	private const string MetalPole = "Piece_flametal_pillar";

	private const string MetalGate = "flametal_gate";

	private static readonly Dictionary<string, Part[]> AshGround = new Dictionary<string, Part[]>
	{
		{
			"stake_wall",
			One("piece_stakewall_blackwood")
		},
		{
			"wood_stack",
			One("blackwood_stack", 0f, -0.25f)
		},
		{
			"wood_core_stack",
			One("blackwood_stack", 0f, 0.3f)
		},
		{
			"wood_fine_stack",
			One("blackwood_stack", 0f, 0.26f)
		},
		{
			"wood_yggdrasil_stack",
			One("blackwood_stack", 0f, -0.18f)
		}
	};

	internal const int MistVariant = 11;

	internal const int AshVariant = 22;

	private static readonly Dictionary<string, Part[]> AshWalls = new Dictionary<string, Part[]>
	{
		{
			"wood_floor_1x1",
			One("ashwood_floor_1x1")
		},
		{
			"wood_floor",
			One("ashwood_floor_2x2")
		},
		{
			"woodwall",
			One("ashwood_wall_2x2")
		},
		{
			"wood_wall_half",
			One("ashwood_halfwall_1x2", 0f, -0.5f)
		},
		{
			"wood_wall_quarter",
			One("ashwood_quarterwall_1x1")
		},
		{
			"wood_stair",
			new Part[2]
			{
				P("ashwood_stair", -0.5f),
				P("ashwood_stair", 0.5f)
			}
		},
		{
			"bed",
			One("ashwood_bed")
		},
		{
			"wood_wall_roof",
			One("ashwood_wall_roof_26")
		},
		{
			"wood_wall_roof_45",
			One("ashwood_wall_roof_45")
		}
	};

	private static readonly Dictionary<string, Part[]> DarkRoofs = new Dictionary<string, Part[]>
	{
		{
			"wood_roof",
			One("darkwood_roof")
		},
		{
			"wood_roof_45",
			One("darkwood_roof_45")
		},
		{
			"wood_roof_top",
			One("darkwood_roof_top")
		},
		{
			"wood_roof_top_45",
			One("darkwood_roof_top_45")
		},
		{
			"wood_roof_ocorner",
			One("darkwood_roof_ocorner")
		},
		{
			"wood_roof_ocorner_45",
			One("darkwood_roof_ocorner_45")
		},
		{
			"wood_roof_icorner",
			One("darkwood_roof_icorner")
		},
		{
			"wood_roof_icorner_45",
			One("darkwood_roof_icorner_45")
		}
	};

	private static readonly Dictionary<string, Part[]> Marble = With(new Dictionary<string, Part[]>
	{
		{
			"stone_wall_1x1",
			One("blackmarble_1x1")
		},
		{
			"stone_wall_2x1",
			One("blackmarble_2x1x1")
		},
		{
			"stone_wall_4x2",
			new Part[2]
			{
				P("blackmarble_2x2x1", -1f),
				P("blackmarble_2x2x1", 1f)
			}
		},
		{
			"stone_arch",
			new Part[1]
			{
				new Part
				{
					Prefab = "blackmarble_slope_inverted_1x2",
					Turn = Quaternion.LookRotation(Vector3.down, Vector3.right)
				}
			}
		},
		{
			"stone_floor_2x2",
			One("blackmarble_floor")
		},
		{
			"stone_floor",
			new Part[4]
			{
				P("blackmarble_floor", -1f, 0f, -1f),
				P("blackmarble_floor", 1f, 0f, -1f),
				P("blackmarble_floor", -1f, 0f, 1f),
				P("blackmarble_floor", 1f, 0f, 1f)
			}
		},
		{
			"stone_pillar",
			new Part[2]
			{
				P("blackmarble_column_1", 0f, -0.5f),
				P("blackmarble_column_1", 0f, 0.5f)
			}
		},
		{
			"stone_stair",
			One("blackmarble_stair")
		},
		{
			"wood_beam",
			One("darkwood_beam", 0f, -0.26f)
		},
		{
			"woodiron_beam",
			One("darkwood_beam", 0f, -0.26f)
		},
		{
			"wood_wall_log",
			One("darkwood_beam", 0f, -0.26f)
		},
		{
			"wood_wall_log_4x0.5",
			One("darkwood_beam4x4", 0f, -0.25f)
		},
		{
			"wood_pole2",
			One("darkwood_pole")
		},
		{
			"woodiron_pole",
			One("darkwood_pole")
		},
		{
			"wood_pole_log_4",
			One("darkwood_pole4")
		},
		{
			"wood_beam_26",
			One("darkwood_beam_26", 0f, 0.29f)
		},
		{
			"wood_log_26",
			One("darkwood_beam_26", 0f, 0.29f)
		},
		{
			"wood_beam_45",
			One("darkwood_beam_45")
		},
		{
			"wood_log_45",
			One("darkwood_beam_45")
		},
		{
			"wood_gate",
			One("darkwood_gate", 0f, -1.02f)
		},
		{
			"wood_door",
			One("darkwood_gate", 0f, -1.01f)
		}
	}, AshWalls, DarkRoofs);

	private static Dictionary<string, Part[]> grausten;

	private static readonly float[] ShadowFloors = new float[4] { 2f, 7f, 12f, 18f };

	private static readonly Vector3[] MistvaleRooms = new Vector3[9]
	{
		new Vector3(5.2f, 3.5f, 17.5f),
		new Vector3(6.1f, 10.5f, 17.5f),
		new Vector3(6.5f, 16.5f, 19.5f),
		new Vector3(15.6f, 16.5f, 9.5f),
		new Vector3(15.6f, 23.5f, 9.5f),
		new Vector3(15.5f, 28.7f, 9.5f),
		new Vector3(8f, 28.5f, 13.2f),
		new Vector3(8f, 32.5f, 10.5f),
		new Vector3(15.6f, 38.5f, 9.2f)
	};

	private readonly List<Vector2> mistPorts = new List<Vector2>();

	private const int MistLever = 4;

	private const string MistGateId = "mist_gate";

	private const string MistBoardId = "mist_circuit";

	private static readonly Vector3 MistGate = new Vector3(11.60156f, 39.5f, 6.996826f);

	private static readonly Vector3 BalconyPortal = new Vector3(8.02832f, 22.5f, 16.98267f);

	private static readonly Vector3 RoofPortal = new Vector3(18.1f, 47.5f, 11.8f);

	private static readonly Vector3 MistRoofChest = new Vector3(14.4f, 47.5f, 8.9f);

	private static readonly Quaternion RoofFacing = Quaternion.LookRotation(new Vector3(-1f, 0f, -1f));

	private static readonly Quaternion BalconyFacing = Turn(-45f);

	private readonly List<StampPiece> roofBars = new List<StampPiece>();

	private const float PortalClearance = 1.8f;

	private static readonly string[] PlainsBuildingsPool = new string[5] { "StoneHenge5", "StoneHenge6", "gobvill_tent1", "gobvill_tent02", "gobvill_guardtower" };

	private const string Wall1 = "stone_wall_1x1";

	private const string Wall2 = "stone_wall_2x1";

	private const float GatePlane = 7.13f;

	private const float DoorPlane = -8.87f;

	private const string Sunflower = "IT_Crop1_Mature";

	private const string Lavender = "IT_Crop6_Mature";

	private static readonly string[] Furniture = new string[3] { "bed", "piece_table", "piece_chair02" };

	internal bool FortBasket
	{
		get
		{
			ZDO record = Record;
			if (record != null && Layout == LevLayout.FortTorment)
			{
				return record.GetInt(K("layoutVersion")) >= 541;
			}
			return false;
		}
	}

	private float FortSunk
	{
		get
		{
			ZDO record = Record;
			if (record == null || record.GetInt(K("layoutVersion")) < 541)
			{
				return 9.4f;
			}
			return Layout.Sunk;
		}
	}

	internal Quaternion BlueprintTurn => Turn(Layout.BlueprintYaw);

	internal static string ChestName => Host.Id("TD_LevChest");

	private int Tier
	{
		get
		{
			if (Biome != 6)
			{
				if (Biome != 5)
				{
					if (Biome != 4)
					{
						if (Biome != 2)
						{
							if (Biome != 3)
							{
								return 2;
							}
							return 4;
						}
						return 3;
					}
					return 5;
				}
				return 6;
			}
			return 7;
		}
	}

	private ZNetView View
	{
		get
		{
			if (view == null)
			{
				view = GetComponent<ZNetView>();
			}
			return view;
		}
	}

	internal ZDO Record
	{
		get
		{
			ZNetView zNetView = View;
			if (!(zNetView != null) || !zNetView.IsValid())
			{
				return null;
			}
			return zNetView.GetZDO();
		}
	}

	internal int Seed => Record?.GetInt(K("seed"), 1) ?? 1;

	internal int Site => Record?.GetInt(K("site"), 200000) ?? 200000;

	internal LevIsland Island => island;

	internal LevLayout Layout => LevLayout.Of(Record);

	internal int Biome => Record?.GetInt(K("biome")) ?? 0;

	internal bool Mountain
	{
		get
		{
			if (Biome == 3)
			{
				return !Layout.Flat;
			}
			return false;
		}
	}

	internal float TopY
	{
		get
		{
			if (!Layout.NoGround)
			{
				if (!Layout.TwoIslands)
				{
					if (!Mountain)
					{
						if (Biome != 2)
						{
							return 4f;
						}
						return 2.5f;
					}
					return 30f;
				}
				return Layout.Low;
			}
			return 0f - FortSunk;
		}
	}

	internal float Lift => TopY - 4f;

	internal float Far => Layout.Grow + (Mountain ? Layout.Swell : 0f);

	internal LevTemplate Template
	{
		get
		{
			if (templateRead)
			{
				return template;
			}
			ZDO record = Record;
			if (record == null)
			{
				return null;
			}
			templateRead = true;
			byte[] byteArray = record.GetByteArray(K("tpl"));
			if (byteArray != null)
			{
				try
				{
					template = LevTemplate.Unpack(byteArray, Layout);
				}
				catch (Exception ex)
				{
					Host.Log.LogError("lev castle: the island's writing could not be read: " + ex.Message);
				}
			}
			return template;
		}
	}

	private LevCastleShape Shape => (LevCastleShape)island.Shape;

	private float CradleZ
	{
		get
		{
			if (!Layout.TwoIslands)
			{
				return 33f + Far;
			}
			return YardOut;
		}
	}

	private Vector3 Farm
	{
		get
		{
			Vector2 vector = Layout.Out(FarmPlot.x, FarmPlot.z);
			return new Vector3(vector.x, 0f, vector.y);
		}
	}

	private string YardShip => yardShip ?? (yardShip = ((Variant == 11 || Biome == 6 || (Record.GetInt(K("layoutVersion")) >= 509 && Biome >= 2 && new System.Random(Site).Next(2) == 1)) ? "VikingShip" : "Karve"));

	internal bool LongYard => YardShip == "VikingShip";

	internal bool Editing
	{
		get
		{
			ZDO record = Record;
			if (record != null)
			{
				return record.GetInt(K("edit")) == 1;
			}
			return false;
		}
	}

	private float Inner
	{
		get
		{
			if (!Layout.TwoIslands)
			{
				return 8f + Layout.Grow;
			}
			return 8f;
		}
	}

	private float YardOut
	{
		get
		{
			if (float.IsNaN(yardOut))
			{
				float num = (float)Shape.Half - 2f;
				while (num > 0f && Shape.Inland(num, Layout.YardZ) < 0f)
				{
					num -= 0.5f;
				}
				yardOut = num - 24.5f;
			}
			return yardOut;
		}
	}

	internal bool FortCranes
	{
		get
		{
			ZDO record = Record;
			if (record != null && Layout == LevLayout.FortTorment)
			{
				return record.GetInt(K("layoutVersion")) >= 539;
			}
			return false;
		}
	}

	private List<StampPiece> FortPieces => fort ?? (fort = new List<StampPiece>(IslandBlueprint.Load(Layout.Blueprint)));

	private List<KeyValuePair<Vector3, Vector3>> CraneLines
	{
		get
		{
			if (craneLines != null)
			{
				return craneLines;
			}
			craneLines = new List<KeyValuePair<Vector3, Vector3>>();
			List<StampPiece> list = FortPieces.FindAll((StampPiece p) => p.Prefab == "woodiron_pole");
			foreach (StampPiece fortPiece in FortPieces)
			{
				if (fortPiece.Prefab != "Piece_grausten_floor_2x2")
				{
					continue;
				}
				float num = float.MaxValue;
				Vector3 value = Vector3.zero;
				foreach (StampPiece item in list)
				{
					float num2 = Mathf.Abs(Flat(item.Position.x - fortPiece.Position.x, item.Position.z - fortPiece.Position.z) - 16.5f);
					if (num2 < num)
					{
						num = num2;
						value = item.Position;
					}
				}
				if (num < 3f)
				{
					craneLines.Add(new KeyValuePair<Vector3, Vector3>(fortPiece.Position, value));
				}
			}
			return craneLines;
		}
	}

	internal int Variant => Record?.GetInt(K("variant")) ?? 0;

	private bool MistvaleRoute
	{
		get
		{
			if (Layout == LevLayout.Mistvale)
			{
				return Record.GetInt(K("layoutVersion")) >= 517;
			}
			return false;
		}
	}

	internal Heightmap.Biome Land
	{
		get
		{
			if (Biome != 1)
			{
				if (Biome != 2)
				{
					if (Biome != 3)
					{
						if (Biome != 4)
						{
							if (Biome != 5)
							{
								if (Biome != 6)
								{
									return Heightmap.Biome.Meadows;
								}
								return Heightmap.Biome.AshLands;
							}
							return Heightmap.Biome.Mistlands;
						}
						return Heightmap.Biome.Plains;
					}
					return Heightmap.Biome.Mountain;
				}
				return Heightmap.Biome.Swamp;
			}
			return Heightmap.Biome.BlackForest;
		}
	}

	private bool LiesLower
	{
		get
		{
			if (!Layout.TwoIslands)
			{
				if (Biome == 2)
				{
					return !Layout.NoGround;
				}
				return false;
			}
			return true;
		}
	}

	private static int Stands => LayerMask.GetMask("Default", "static_solid", "Default_small", "piece");

	private void AshBuildings()
	{
		for (int i = 0; i < HousePlots.Length; i++)
		{
			Vector3 vector = HousePlot(i);
			Quaternion quaternion = Turn((float)rng.Next(4) * 90f);
			AshArch(new Vector3(vector.x, 0f, vector.z), quaternion);
			LayStones(vector.x, vector.z, quaternion * Turn(Between(-8f, 8f)), 3 + rng.Next(4));
		}
		for (int j = 0; j < 2; j++)
		{
			FloorSlab();
		}
		for (int k = 0; k < 2; k++)
		{
			FloorPatch(3 + rng.Next(4));
		}
	}

	private void AshArch(Vector3 plot, Quaternion rotation)
	{
		DungeonDB.RoomData room = DungeonDB.instance.GetRoom("CharredRuins_new03".GetStableHashCode());
		if (room == null)
		{
			Host.Log.LogWarning("lev castle: the game has no room CharredRuins_new03.");
			return;
		}
		room.m_prefab.Load();
		try
		{
			Transform transform = room.m_prefab.Asset.transform;
			float num = float.MaxValue;
			for (int i = 0; i < 4; i++)
			{
				Vector3 vector = plot + rotation * new Vector3((i % 2 == 0) ? (-4f) : 4f, 0f, (i < 2) ? (-4f) : 4f);
				num = Mathf.Min(num, GroundAt(vector.x, vector.z));
			}
			Vector3 vector2 = new Vector3(plot.x, num - 0.35f, plot.z);
			Dictionary<RandomSpawn, bool> dictionary = new Dictionary<RandomSpawn, bool>();
			ZNetView[] componentsInChildren = transform.GetComponentsInChildren<ZNetView>(includeInactive: true);
			foreach (ZNetView zNetView in componentsInChildren)
			{
				string text = zNetView.name.Split(' ', '(')[0];
				if (!text.StartsWith("Ashlands_", StringComparison.Ordinal) || text == "Ashlands_Floor" || text == "Ashlands_floor_large")
				{
					continue;
				}
				bool flag = true;
				Transform parent = zNetView.transform;
				while (parent != null && parent != transform)
				{
					RandomSpawn component = parent.GetComponent<RandomSpawn>();
					if (!(component == null))
					{
						if (!dictionary.TryGetValue(component, out var value))
						{
							value = (dictionary[component] = Between(0f, 100f) <= component.m_chanceToSpawn);
						}
						flag &= value;
					}
					parent = parent.parent;
				}
				if (flag)
				{
					Vector3 vector3 = transform.InverseTransformPoint(zNetView.transform.position);
					real.Add(new StampPiece
					{
						Prefab = text,
						Position = vector2 + rotation * vector3,
						Rotation = rotation * Quaternion.Inverse(transform.rotation) * zNetView.transform.rotation,
						Scale = zNetView.transform.lossyScale
					});
				}
			}
			Vector3 item = new Vector3(plot.x, plot.z, 8f);
			plots.Add(item);
			zones.Add(item);
		}
		finally
		{
			room.m_prefab.Release();
		}
	}

	private void FloorSlab()
	{
		if (!Find(Inner, 66f + Far, 7f, 6f, 1000f, out var x, out var z) && !Find(Inner, 70f + Far, 5.5f, 4f, 1000f, out x, out z))
		{
			Host.Log.LogInfo("lev castle: no room for a floor slab.");
			return;
		}
		taken.Add(new Vector3(x, z, 6f));
		Real("Ashlands_floor_large", new Vector3(x, GroundAt(x, z) - 0.88f, z), Turn(Between(0f, 360f)));
	}

	private void FloorPatch(int stones)
	{
		if (!Find(Inner, 70f + Far, 3.5f, 4f, 1000f, out var x, out var z))
		{
			Host.Log.LogInfo("lev castle: no room for a patch of floor.");
			return;
		}
		taken.Add(new Vector3(x, z, 3.5f));
		LayStones(x, z, Turn(Between(0f, 360f)), stones);
	}

	private void LayStones(float x, float z, Quaternion turn, int stones)
	{
		List<Vector2> list = new List<Vector2>
		{
			new Vector2(-2f, -1f),
			new Vector2(0f, -1f),
			new Vector2(2f, -1f),
			new Vector2(-2f, 1f),
			new Vector2(0f, 1f),
			new Vector2(2f, 1f)
		};
		for (int i = 0; i < stones; i++)
		{
			if (list.Count <= 0)
			{
				break;
			}
			int index = rng.Next(list.Count);
			Vector2 vector = list[index];
			list.RemoveAt(index);
			Vector3 vector2 = new Vector3(x, 0f, z) + turn * new Vector3(vector.x + Between(-0.15f, 0.15f), 0f, vector.y + Between(-0.15f, 0.15f));
			Real("Ashlands_Floor", new Vector3(vector2.x, GroundAt(vector2.x, vector2.z) - 0.38f, vector2.z), turn * Turn(Between(-6f, 6f)));
		}
	}

	private void AshGrowth()
	{
		Strew(new string[1] { "AshlandsTree6" }, 2, 6f);
		Strew(new string[1] { "AshlandsTree1" }, 4, 3f);
		Strew(new string[1] { "AshlandsTree3" }, 3, 3f);
		Strew(new string[1] { "AshlandsTree4" }, 4, 3f);
		Strew(new string[1] { "AshlandsTree5" }, 3, 3f);
		Strew(new string[1] { "AshlandsBush1" }, 6, 1.8f);
		Strew(new string[1] { "AshlandsBush2" }, 6, 0.6f);
		Strew(new string[1] { "FernAshlands" }, 12, 1.2f);
		Strew(new string[1] { "Pickable_Charredskull" }, 5, 0.6f);
	}

	private void AshRocks()
	{
		Strew(new string[1] { "cliff_ashlands6" }, 15, 1f, 0f, 0.2f, 0.35f);
		Strew(new string[1] { "Ashlands_rock1" }, 6, 2f, 0.2f, 0.04f, 0.06f);
		Strew(new string[1] { "Ashlands_rock2" }, 6, 2f, 0.2f, 0.07f, 0.1f);
	}

	private void AshSeaRocks()
	{
		int num = 6 + rng.Next(3);
		float num2 = Between(0f, 360f);
		for (int i = 0; i < num; i++)
		{
			float num3 = Between(0.8f, 1f);
			float num4 = Between(10f, 25f);
			float num5 = Between(5f, 10f);
			Vector3 vector = Turn(num2 + (float)i * 360f / (float)num + Between(-8f, 8f)) * Vector3.forward;
			Vector3 vector2 = Shape.CoastPoint(vector);
			float num6 = Flat(vector2.x, vector2.z);
			float num7 = 3f * num3;
			float num8;
			for (num8 = num6 + num4 + num7; num8 < num6 + 70f && !OpenSea(vector * num8, num4 + num7); num8++)
			{
			}
			Quaternion quaternion = Turn(Between(0f, 360f));
			Vector3 position = vector * num8 - quaternion * (SeaRockPoint * num3);
			position.y = num5 - 41.9f * num3;
			real.Add(new StampPiece
			{
				Prefab = "cliff_ashlands4",
				Position = position,
				Rotation = quaternion,
				Scale = Vector3.one * num3
			});
		}
	}

	private bool OpenSea(Vector3 at, float clear)
	{
		for (int i = 0; i < 360; i += 20)
		{
			Vector3 vector = at + Turn(i) * Vector3.forward * clear;
			if (Shape.Inland(vector.x, vector.z) >= 0f)
			{
				return false;
			}
		}
		return true;
	}

	private static void KeepStill(GameObject go)
	{
		ZNetView component = go.GetComponent<ZNetView>();
		((component != null) ? component.GetZDO() : null)?.Set(K("still"), value: true);
	}

	internal static bool OnAshIsland(Vector3 point)
	{
		foreach (LevCastle item in All)
		{
			if (!(item == null) && item.Biome == 6)
			{
				Vector3 vector = item.transform.position - point;
				vector.y = 0f;
				if (vector.sqrMagnitude < 40000f)
				{
					return true;
				}
			}
		}
		return false;
	}

	private static bool UnderBasketChain(Vector3 p)
	{
		return Flat(p.x - BasketChain.x, p.z - BasketChain.z) < 3.6f;
	}

	private static bool InBasket(StampPiece p)
	{
		if (p.Prefab != "woodiron_pole" && UnderBasketChain(p.Position) && p.Position.y > 20f)
		{
			return p.Position.y < 29.4f;
		}
		return false;
	}

	private void MakeBasket(Transform holder)
	{
		float num = float.MaxValue;
		float num2 = float.MinValue;
		foreach (StampPiece fortPiece in FortPieces)
		{
			if (!(fortPiece.Prefab != "woodiron_pole") && !(Flat(fortPiece.Position.x - BasketChain.x, fortPiece.Position.z - BasketChain.z) > 0.6f))
			{
				num = Mathf.Min(num, fortPiece.Position.y - 1f);
				num2 = Mathf.Max(num2, fortPiece.Position.y + 1f);
			}
		}
		if (num > num2)
		{
			Host.Log.LogWarning("lev castle: the basket's crane has no chain in the blueprint.");
			return;
		}
		Places3 places = new Places3();
		Places3 places2 = new Places3();
		Vector3 vector = new Vector3(BasketChain.x, 0f, BasketChain.z);
		foreach (StampPiece fortPiece2 in FortPieces)
		{
			if (InBasket(fortPiece2))
			{
				places2.Add(Writing(fortPiece2.Position));
			}
			else if (Leans(fortPiece2, BasketFoot, vector))
			{
				places.Add(Writing(fortPiece2.Position));
			}
		}
		Vector3 vector2 = FloorUnder(KeepLocal(BasketLeverAt) + Vector3.up * 1.2f);
		if (Mathf.Abs(vector2.y - KeepLocal(BasketLeverAt).y) > 1.2f)
		{
			vector2 = KeepLocal(BasketLeverAt);
		}
		LevBasket basket = holder.gameObject.AddComponent<LevBasket>();
		basket.Init(this, 7, BasketFoot, vector, 24.5f, num, num2, places.Has, places2.Has);
		Vector3 vector3 = vector2 - basket.LoadPlace;
		vector3.y = 0f;
		Lever.Make(holder, "floor", vector2, vector3.normalized, null, "lev" + 7, "Lever", () => (!basket.Busy) ? "Pull" : "", (Humanoid user) =>
		{
			if (basket.Busy)
			{
				return false;
			}
			View.InvokeRPC("it_lev_lever", 7);
			return true;
		}).Drive = () => (!basket.Busy) ? 0f : 1f;
		Host.Log.LogInfo("lev castle: the basket's lever at " + vector2.ToString("0.0") + ", the cage " + places2.Count + " piece(s), its arm " + places.Count + ", it comes to " + basket.LoadPlace.ToString("0.0") + ".");
	}

	internal Vector3 Kept(Vector3 blueprint)
	{
		return KeepLocal(blueprint);
	}

	private bool HangingSkull(StampPiece piece)
	{
		if (piece.Prefab == "Skull1" && piece.Position.y > 29.3f + Lift)
		{
			return Flat(piece.Position.x - HighChest.x, piece.Position.z - HighChest.z) < 3.5f;
		}
		return false;
	}

	private Vector3 FloorUnder(Vector3 from)
	{
		RaycastHit[] array = Physics.RaycastAll(transform.TransformPoint(from), Vector3.down, 6f, Stands, QueryTriggerInteraction.Ignore);
		Array.Sort(array, (RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance));
		RaycastHit[] array2 = array;
		for (int num = 0; num < array2.Length; num++)
		{
			RaycastHit raycastHit = array2[num];
			ZNetView componentInParent = raycastHit.collider.GetComponentInParent<ZNetView>();
			if (!(componentInParent == null) && !(raycastHit.normal.y < 0.7f))
			{
				string prefabName = Utils.GetPrefabName(componentInParent.gameObject);
				if (prefabName.IndexOf("floor", StringComparison.OrdinalIgnoreCase) >= 0 || prefabName.IndexOf("stair", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return new Vector3(from.x, transform.InverseTransformPoint(raycastHit.point).y, from.z);
				}
			}
		}
		return from;
	}

	internal long PulledAt(int lever)
	{
		switch (lever)
		{
		case 1:
		{
			RoomState roomState2 = new RoomState(View);
			if (!roomState2.Valid)
			{
				return 0L;
			}
			return roomState2.GetLong(roomState2.K("levcb", "d"), 0L);
		}
		case 3:
		{
			RoomState roomState = new RoomState(View);
			long num = roomState.GetLong(roomState.K("belmont_lift_torches_9", "dt"), 0L);
			if (num != 0L)
			{
				return num;
			}
			break;
		}
		}
		return Record?.GetLong(K("lever" + lever), 0L) ?? 0;
	}

	private void RPC_Lever(long sender, int lever)
	{
		ZDO record = Record;
		bool flag;
		if (Layout == LevLayout.Belmont)
		{
			flag = lever == 2;
		}
		else if (FortCranes)
		{
			flag = lever switch
			{
				7 => FortBasket,
				6 => true,
				_ => false,
			};
		}
		else
		{
			flag = ((!Layout.TwoIslands) ? (MistvaleRoute && lever == 4) : (lever == 4 || lever == 5));
		}
		if (record == null || !view.IsOwner() || !flag)
		{
			return;
		}
		long num = record.GetLong(K("lever" + lever), 0L);
		if (num == 0L || (lever == 7 && Elapsed(num) >= 40f))
		{
			record.Set(K("lever" + lever), ZNet.instance.GetTime().Ticks);
			if (lever == 4)
			{
				RoomState roomState = new RoomState(View);
				roomState.Set(roomState.K("mist_gate", "o"), 1);
			}
			if (Layout.TwoIslands && lever == 4)
			{
				LowerBridge();
			}
			if (Layout.TwoIslands && lever == 5)
			{
				ShowChest();
			}
			Host.Log.LogInfo("lev castle: lever " + lever + " pulled.");
		}
	}

	private void Mechanisms(ZDO zdo)
	{
		if (mechanisms || (Layout != LevLayout.Belmont && !MistvaleRoute && !Layout.TwoIslands && !FortCranes) || zdo.GetInt(K("real")) != 1 || !Loaded())
		{
			return;
		}
		if (FortCranes)
		{
			MakeFort();
			mechanisms = true;
			return;
		}
		if (Layout.TwoIslands)
		{
			MakeChurnLevers();
			mechanisms = true;
			return;
		}
		if (MistvaleRoute)
		{
			MakeMistvaleRoute();
			mechanisms = true;
			return;
		}
		mechanisms = true;
		Vector3 vector = Vector3.up * Lift;
		Transform transform = new GameObject("mechanisms").transform;
		transform.SetParent(base.transform, worldPositionStays: false);
		Vector3 vector2 = AddPuzzle(transform);
		AddLever(transform, 2, BridgeLever + vector, new Vector3(0.96f, 0f, -0.28f));
		AddLiftTorches(transform, zdo);
		transform.gameObject.AddComponent<LevMoving>().Init(this, vector2 - vector, BridgeLever);
		GameObject gameObject = new GameObject("lift");
		gameObject.transform.SetParent(transform, worldPositionStays: false);
		float num = FloorUnder(new Vector3(-21.6f, 21.6f + Lift, 26.3f)).y;
		if (num > 21f + Lift || num < 19f + Lift)
		{
			num = 20.15f + Lift;
		}
		gameObject.AddComponent<LevLift>().Init(this, num, 28.1f + Lift, 28.4f + Lift);
		Host.Log.LogInfo("lev castle: circuit, bridge lever and three roof torches ready; lift from " + num.ToString("0.0") + " to " + (28.1f + Lift).ToString("0.0") + ".");
	}

	private void AddLiftTorches(Transform holder, ZDO zdo)
	{
		TorchPuzzle torchPuzzle = holder.gameObject.AddComponent<TorchPuzzle>();
		torchPuzzle.State = new RoomState(View);
		torchPuzzle.Id = "belmont_lift_torches_9";
		torchPuzzle.Sequence = "132312321";
		torchPuzzle.SparksOnlyWhenUntouched = true;
		long num = zdo.GetLong(K("lever3"), 0L);
		if (num == 0L)
		{
			num = torchPuzzle.State.GetLong(torchPuzzle.State.K("belmont_lift_torches", "dt"), 0L);
		}
		if (num != 0L && View.IsOwner() && !torchPuzzle.Solved)
		{
			torchPuzzle.State.Set(torchPuzzle.State.K("belmont_lift_torches_9", "p"), torchPuzzle.Sequence.Length);
			torchPuzzle.State.Set(torchPuzzle.State.K("belmont_lift_torches_9", "dt"), num);
			torchPuzzle.State.Set(torchPuzzle.State.K("belmont_lift_torches_9", "done"), 1);
		}
		for (int i = 0; i < 3; i++)
		{
			Vector3 vector = new Vector3(-14.5f - (float)(i - 1) * 2.55f, 22f + Lift, -27.8f + (float)(i - 1) * 0.35f);
			Vector3 vector2 = FloorUnder(vector);
			if (vector2 == vector)
			{
				vector2.y = 20.15f + Lift;
			}
			Vector3 vector3 = vector2 + Vector3.up * 0.15f;
			GameObject gameObject = Scenery.Decor("stone_wall_1x1", holder, vector2, Quaternion.identity, Vector3.one);
			if (gameObject != null)
			{
				Bounds bounds = LevLift.Bounds(gameObject, gameObject.transform);
				if (bounds.size.x > 0f && bounds.size.z > 0f)
				{
					Vector3 vector4 = new Vector3(1f / bounds.size.x, 1f, 1f / bounds.size.z);
					gameObject.transform.localScale = vector4;
					gameObject.transform.localPosition = vector3 - Vector3.Scale(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z), vector4);
				}
			}
			Scenery.Body("Torch plinth", holder, vector2 + Vector3.up * 0.075f, new Vector3(1f, 0.15f, 1f), "piece");
			torchPuzzle.Add(i + 1, holder, vector3, Quaternion.identity);
		}
	}

	private Vector3 AddPuzzle(Transform holder)
	{
		Vector3 normalized = new Vector3(0.84f, 0f, -0.54f).normalized;
		Vector3 vector = new Vector3(22.1f, 4f + Lift, -13.9f);
		float num = 9f;
		RaycastHit[] array = Physics.RaycastAll(transform.TransformPoint(vector + Vector3.up * 2.6f), transform.TransformDirection(normalized), 14f, Stands, QueryTriggerInteraction.Ignore);
		Array.Sort(array, (RaycastHit x, RaycastHit y) => x.distance.CompareTo(y.distance));
		bool flag = false;
		RaycastHit[] array2 = array;
		for (int num2 = 0; num2 < array2.Length; num2++)
		{
			RaycastHit raycastHit = array2[num2];
			ZNetView componentInParent = raycastHit.collider.GetComponentInParent<ZNetView>();
			if (!(componentInParent == null) && Utils.GetPrefabName(componentInParent.gameObject).IndexOf("wall", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				num = raycastHit.distance;
				flag = true;
				break;
			}
		}
		if (!flag)
		{
			Host.Log.LogWarning("lev castle: no wall found for the puzzle, it stands " + num.ToString("0.0") + " m out.");
		}
		Vector3 vector2 = vector + normalized * (num - 0.95f);
		Vector3 vector3 = vector2 + Vector3.up * 2.6f;
		Vector3 vector4 = FloorUnder(vector3);
		vector2.y = ((vector4 == vector3) ? vector.y : vector4.y) + 2.6f;
		GameObject gameObject = new GameObject("circuit");
		gameObject.transform.SetParent(holder, worldPositionStays: false);
		CircuitPuzzle circuitPuzzle = gameObject.AddComponent<CircuitPuzzle>();
		circuitPuzzle.State = new RoomState(View);
		circuitPuzzle.Id = "levcb";
		circuitPuzzle.Spot = new RuneBoardSpot
		{
			Position = vector2,
			Rotation = Quaternion.LookRotation(-normalized),
			Colour = "red"
		};
		return vector2;
	}

	private void AddLever(Transform holder, int number, Vector3 from, Vector3 outward)
	{
		Vector3 vector = FloorUnder(from);
		if (vector == from)
		{
			vector = from + Vector3.down * 1.5f;
			Host.Log.LogWarning("lev castle: no floor found under lever " + number + ".");
		}
		Lever.Make(holder, "floor", vector, outward, null, "lev" + number, "Lever", () => (PulledAt(number) == 0L) ? "Pull" : "", (Humanoid user) =>
		{
			if (PulledAt(number) != 0L)
			{
				return false;
			}
			View.InvokeRPC("it_lev_lever", number);
			return true;
		}).Drive = () => (PulledAt(number) == 0L) ? 0f : 1f;
	}

	internal static string K(string name)
	{
		return "it_lev_" + name;
	}

	internal static void Register(ZNetScene scene, GameObject storage, Dictionary<int, GameObject> named)
	{
		All.Clear();
		GameObject gameObject = new GameObject("it_lev_castle");
		gameObject.transform.SetParent(storage.transform, worldPositionStays: false);
		ZNetView zNetView = gameObject.AddComponent<ZNetView>();
		zNetView.m_persistent = true;
		zNetView.m_distant = true;
		zNetView.m_type = ZDO.ObjectType.Terrain;
		zNetView.m_syncInitialScale = false;
		gameObject.AddComponent<LevIsland>();
		gameObject.AddComponent<LevCastle>();
		Add(scene, named, "it_lev_castle", gameObject);
		Chest(scene, storage, named);
	}

	private static void Add(ZNetScene scene, Dictionary<int, GameObject> named, string name, GameObject go)
	{
		named[name.GetStableHashCode()] = go;
		if (!scene.m_prefabs.Contains(go))
		{
			scene.m_prefabs.Add(go);
		}
	}

	private static void Chest(ZNetScene scene, GameObject storage, Dictionary<int, GameObject> named)
	{
		GameObject gameObject = scene.GetPrefab(Items.CryptChest) ?? scene.GetPrefab("TreasureChest_forestcrypt");
		GameObject prefab = scene.GetPrefab("Coins");
		if (gameObject == null || gameObject.GetComponent<Container>() == null || prefab == null)
		{
			Host.Log.LogError("lev castle: no chest of the dungeons to copy.");
			return;
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, storage.transform, worldPositionStays: false);
		gameObject2.name = ChestName;
		WearNTear[] components = gameObject2.GetComponents<WearNTear>();
		for (int i = 0; i < components.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(components[i]);
		}
		Piece[] components2 = gameObject2.GetComponents<Piece>();
		for (int i = 0; i < components2.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(components2[i]);
		}
		Container component = gameObject2.GetComponent<Container>();
		component.m_name = "Island treasure";
		component.m_autoDestroyEmpty = false;
		component.m_destroyedLootPrefab = null;
		component.m_defaultItems = new DropTable
		{
			m_drops = new List<DropTable.DropData>
			{
				new DropTable.DropData
				{
					m_item = prefab,
					m_stackMin = 10,
					m_stackMax = 10,
					m_weight = 1f,
					m_dontScale = true
				}
			},
			m_dropMin = 1,
			m_dropMax = 1,
			m_dropChance = 1f,
			m_oneOfEach = false
		};
		ZNetView component2 = gameObject2.GetComponent<ZNetView>();
		if (component2 != null)
		{
			component2.m_persistent = true;
		}
		Add(scene, named, ChestName, gameObject2);
	}

	internal static ZDO Create(Vector3 at, Vector3 forward, int biome, LevLayout layout, int variant = 0)
	{
		GameObject prefab = ZNetScene.instance.GetPrefab("it_lev_castle");
		if (prefab == null || ZDOMan.instance == null)
		{
			Host.Log.LogError("lev castle: the island's prefab was not made.");
			return null;
		}
		forward.y = 0f;
		forward = ((forward.sqrMagnitude < 0.001f) ? Vector3.forward : forward.normalized);
		float y = ((ZoneSystem.instance != null) ? ZoneSystem.instance.m_waterLevel : 30f);
		Vector3 position = new Vector3(Mathf.Floor(at.x) + 0.25f, y, Mathf.Floor(at.z) + 0.25f);
		int stableHashCode = "it_lev_castle".GetStableHashCode();
		ZDO zDO = ZDOMan.instance.CreateNewZDO(position, stableHashCode);
		zDO.Persistent = true;
		ZNetView component = prefab.GetComponent<ZNetView>();
		zDO.Type = component.m_type;
		zDO.Distant = component.m_distant;
		zDO.SetPrefab(stableHashCode);
		zDO.SetRotation(Quaternion.LookRotation(-forward, Vector3.up));
		LevTemplate levTemplate = LevTemplate.Read(layout);
		zDO.Set("it_lev_layout", layout.Id);
		zDO.Set(K("biome"), biome);
		if (variant != 0)
		{
			zDO.Set(K("variant"), variant);
		}
		zDO.Set(K("seed"), levTemplate?.Seed ?? UnityEngine.Random.Range(1, 1000000));
		if (levTemplate != null)
		{
			zDO.Set(K("tpl"), levTemplate.Packed);
		}
		zDO.Set(K("layoutVersion"), (layout == LevLayout.Mistvale) ? 517 : 515);
		zDO.Set(K("site"), 200000 + UnityEngine.Random.Range(0, 100000));
		zDO.Set(K("born"), ZNet.instance.GetTime().Ticks);
		Host.Log.LogInfo("lev castle: " + layout.Name + " (biome " + biome + ") asked for at " + position.ToString("0.00") + ((levTemplate != null) ? (", from the writing (" + levTemplate.Pieces.Count + " pieces)") : "") + ".");
		return zDO;
	}

	private void Awake()
	{
		All.Add(this);
		ZNetView zNetView = View;
		if (!(zNetView == null) && zNetView.IsValid())
		{
			zNetView.Register<ZDOID>("it_lev_summon", RPC_Summon);
			zNetView.Register<int>("it_lev_lever", RPC_Lever);
		}
	}

	private void OnDestroy()
	{
		All.Remove(this);
		try
		{
			LevSea.IslandsChanged();
		}
		catch (Exception ex)
		{
			Host.Log.LogWarning("lev castle: the sea round the island that went: " + ex.Message);
		}
	}

	private void Start()
	{
		if (Record == null)
		{
			enabled = false;
			return;
		}
		island = GetComponent<LevIsland>();
		if (island == null || !island.Ensure())
		{
			enabled = false;
			return;
		}
		try
		{
			LevSea.IslandsChanged();
		}
		catch (Exception ex)
		{
			Host.Log.LogError("lev castle: the sea round the island: " + ex);
		}
		try
		{
			Plan();
			Scenery_();
			ready = true;
		}
		catch (Exception ex2)
		{
			Host.Log.LogError("lev castle: the plan failed: " + ex2);
		}
	}

	private float Ground(float x, float z)
	{
		float num = Shape.Height(x, z);
		if (!float.IsNaN(num))
		{
			return num;
		}
		return -6f;
	}

	private Vector3 HousePlot(int i)
	{
		Vector2 vector = ((Layout.Plots != null) ? Layout.Plots[i] : Layout.Out(HousePlots[i].x, HousePlots[i].z));
		return new Vector3(vector.x, 0f, vector.y);
	}

	private float Between(float a, float b)
	{
		return a + (b - a) * (float)rng.NextDouble();
	}

	private string Pick(string[] list)
	{
		return list[rng.Next(list.Length)];
	}

	private static Quaternion Turn(float yaw)
	{
		return Quaternion.Euler(0f, yaw, 0f);
	}

	private void Real(string prefab, Vector3 local, Quaternion turn, bool damaged = false, bool location = false)
	{
		real.Add(new StampPiece
		{
			Prefab = prefab,
			Position = local,
			Rotation = turn,
			Scale = Vector3.one,
			Damaged = damaged,
			Location = location
		});
	}

	private static float Flat(float x, float z)
	{
		return Mathf.Sqrt(x * x + z * z);
	}

	private void Plan()
	{
		rng = new System.Random(Seed * 31 + 7);
		real.Clear();
		things.Clear();
		men.Clear();
		float topY = TopY;
		LevLayout layout = Layout;
		if (layout.MistKeep)
		{
			MistPlan();
			return;
		}
		if (layout.Blueprint != null)
		{
			foreach (StampPiece item2 in IslandBlueprint.Load(layout.Blueprint))
			{
				if (!Holds(item2.Prefab) && (!FortCranes || !(item2.Prefab == "woodiron_pole")))
				{
					StampPiece item = item2;
					item.Position = KeepLocal(item2.Position);
					item.Rotation = Turn(layout.BlueprintYaw) * item2.Rotation;
					item.Damaged = layout.Worn;
					real.Add(item);
				}
			}
		}
		else if (layout == LevLayout.Belmont)
		{
			foreach (StampPiece item3 in IslandBlueprint.Load("sea_belmont.blueprint"))
			{
				if (!Holds(item3.Prefab))
				{
					real.Add(new StampPiece
					{
						Prefab = item3.Prefab,
						Position = new Vector3(item3.Position.x - 1.3f, topY + item3.Position.y, item3.Position.z + 13.4f),
						Rotation = item3.Rotation,
						Scale = item3.Scale,
						Damaged = true
					});
				}
			}
		}
		else
		{
			Quaternion quaternion = Turn(180f);
			foreach (StampPiece item4 in IslandBlueprint.Load("sea_stronghold.blueprint"))
			{
				Vector3 vector = quaternion * item4.Position;
				Real(item4.Prefab, new Vector3(vector.x, topY + vector.y, vector.z), quaternion * item4.Rotation, damaged: true);
			}
		}
		if (Template == null && !layout.NoGround)
		{
			AddCradle();
		}
		if (Template == null && !layout.NoGround)
		{
			Decorate();
		}
		if (Mountain)
		{
			MountainThings();
		}
		else if (!layout.NoGround)
		{
			Vector2[] fires = Fires;
			for (int i = 0; i < fires.Length; i++)
			{
				Vector2 vector2 = fires[i];
				Vector2 vector3 = layout.Out(vector2.x, vector2.y);
				if (!layout.TwoIslands || ClearGround(vector3.x, vector3.y))
				{
					things.Add(new Thing
					{
						Prefab = SeaNames.Fire,
						Local = new Vector3(vector3.x, Ground(vector3.x, vector3.y), vector3.y)
					});
				}
			}
			fires = Torches;
			for (int i = 0; i < fires.Length; i++)
			{
				Vector2 vector4 = fires[i];
				Vector2 vector5 = layout.Out(vector4.x, vector4.y);
				if (!layout.TwoIslands || ClearGround(vector5.x, vector5.y))
				{
					things.Add(new Thing
					{
						Prefab = SeaNames.Torch,
						Local = new Vector3(vector5.x, Ground(vector5.x, vector5.y), vector5.y),
						Yaw = Between(0f, 360f)
					});
				}
			}
		}
		if (layout == LevLayout.Belmont)
		{
			BelmontGarrison();
		}
		else
		{
			CastleGarrison();
			if (layout.Blueprint != null)
			{
				for (int j = 0; j < men.Count; j++)
				{
					Man value = men[j];
					value.Seek = true;
					men[j] = value;
				}
			}
		}
		if (layout.TwoIslands)
		{
			ChurnGuards();
		}
		if (Template != null)
		{
			if (layout.NoGround)
			{
				SunkFromWriting();
			}
			else
			{
				FromWriting();
			}
		}
		Finish();
	}

	private void SunkFromWriting()
	{
		real.Clear();
		Dictionary<string, List<Vector3>> places = BlueprintPlaces();
		System.Random dice = new System.Random(Seed * 7 + 3);
		Vector3 vector = Vector3.up * (Template.Sunk + TopY);
		foreach (StampPiece piece2 in Template.Pieces)
		{
			if (Layout.InBuilding(piece2.Position) && (!FortCranes || !(piece2.Prefab == "woodiron_pole")))
			{
				StampPiece piece = piece2;
				piece.Position += vector;
				if (!FromBlueprint(places, piece))
				{
					Age(ref piece, dice);
				}
				real.Add(piece);
			}
		}
	}

	private static bool Holds(string prefab)
	{
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(prefab) : null);
		if (!prefab.StartsWith("TreasureChest", StringComparison.Ordinal))
		{
			if (gameObject != null)
			{
				return gameObject.GetComponent<Container>() != null;
			}
			return false;
		}
		return true;
	}

	private void BelmontGarrison()
	{
		CorsairRole[] array = new CorsairRole[7]
		{
			CorsairRole.Raider,
			CorsairRole.Raider,
			CorsairRole.Raider,
			CorsairRole.Axeman,
			CorsairRole.Axeman,
			CorsairRole.Axeman,
			CorsairRole.Brute
		};
		CorsairRole[] array2 = new CorsairRole[2]
		{
			CorsairRole.Axeman,
			CorsairRole.Brute
		};
		foreach (CorsairRole role in array2)
		{
			men.Add(new Man
			{
				Role = role,
				Seek = true,
				High = true,
				Yaw = Between(0f, 360f)
			});
		}
		for (int j = 0; j < 2; j++)
		{
			men.Add(new Man
			{
				Role = CorsairRole.Archer,
				Seek = true,
				High = true,
				Post = true
			});
		}
		CorsairRole[] array3 = new CorsairRole[10]
		{
			CorsairRole.Raider,
			CorsairRole.Raider,
			CorsairRole.Raider,
			CorsairRole.Raider,
			CorsairRole.Axeman,
			CorsairRole.Axeman,
			CorsairRole.Brute,
			CorsairRole.Brute,
			CorsairRole.Archer,
			CorsairRole.Archer
		};
		array2 = array;
		foreach (CorsairRole role2 in array2)
		{
			men.Add(new Man
			{
				Role = role2,
				Seek = true,
				Yaw = Between(0f, 360f)
			});
		}
		for (int k = 0; k < 8; k++)
		{
			men.Add(new Man
			{
				Role = CorsairRole.Archer,
				Seek = true,
				Post = true
			});
		}
		array2 = array3;
		foreach (CorsairRole role3 in array2)
		{
			men.Add(new Man
			{
				Role = role3,
				Seek = true,
				Roam = true,
				Yaw = Between(0f, 360f)
			});
		}
	}

	private void CastleGarrison()
	{
		float topY = TopY;
		CorsairRole[] array = new CorsairRole[3]
		{
			CorsairRole.Raider,
			CorsairRole.Axeman,
			CorsairRole.Brute
		};
		foreach (CorsairRole role in array)
		{
			float f = Between(0f, 6.2832f);
			float num = Between(3f, 7.5f);
			men.Add(new Man
			{
				Role = role,
				Local = new Vector3(Mathf.Sin(f) * num, topY, Mathf.Cos(f) * num),
				Yaw = Between(0f, 360f)
			});
		}
		men.Add(new Man
		{
			Role = CorsairRole.Archer,
			Local = new Vector3(0f, topY + 4.7f, 9.6f),
			Yaw = 0f,
			Post = true
		});
		CorsairRole[] array2 = new CorsairRole[5]
		{
			CorsairRole.Raider,
			CorsairRole.Raider,
			CorsairRole.Axeman,
			CorsairRole.Brute,
			CorsairRole.Archer
		};
		Vector2[] array3 = new Vector2[5]
		{
			new Vector2(-17f, 22f),
			new Vector2(18f, 21f),
			new Vector2(-19f, -19f),
			new Vector2(18f, -19f),
			new Vector2(0f, -24f)
		};
		for (int j = 0; j < array2.Length; j++)
		{
			men.Add(new Man
			{
				Role = array2[j],
				Local = new Vector3(array3[j].x, Ground(array3[j].x, array3[j].y), array3[j].y),
				Yaw = Between(0f, 360f),
				Roam = true,
				Seek = Mountain
			});
		}
		for (int k = 0; k < 4; k++)
		{
			float num2 = ((k % 2 == 0) ? (-1f) : 1f) * 6.6f;
			float num3 = ((k < 2) ? (-1f) : 1f) * 6.6f;
			men.Add(new Man
			{
				Role = CorsairRole.Archer,
				Local = new Vector3(num2, topY + 7.7f, num3),
				Yaw = Mathf.Atan2(num2, num3) * 57.29578f,
				Post = true
			});
		}
	}

	private void Places(Vector3 chest)
	{
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		int num5 = 0;
		foreach (Man man in men)
		{
			if (!man.Seek)
			{
				continue;
			}
			if (man.High)
			{
				if (man.Post)
				{
					num4++;
				}
				else
				{
					num5++;
				}
			}
			else if (man.Post)
			{
				num++;
			}
			else if (man.Roam)
			{
				num3++;
			}
			else
			{
				num2++;
			}
		}
		if (num + num2 + num3 + num4 + num5 == 0)
		{
			return;
		}
		bool belmont = Layout == LevLayout.Belmont;
		float summit = HighCentre.y + Lift;
		Func<Vector3, bool> onTop = (Vector3 p) => p.y > summit - 1.4f && p.y < summit + 1.2f && Flat(p.x - HighCentre.x, p.z - HighCentre.z) <= 8.5f;
		bool cranes = FortCranes;
		List<Vector3> list = RaisedPosts(num, chest, (Vector3 p) => (!belmont || !(p.y > summit - 1.4f) || !(Flat(p.x - HighCentre.x, p.z - HighCentre.z) < 11f)) && (!cranes || !OnCranes(p)));
		List<Vector3> list2 = RaisedPosts(num4, chest, (Vector3 p) => onTop(p) && Flat(p.x - LiftExit.x, p.z - LiftExit.z) > 3f);
		List<Vector3> list3 = ((num5 > 0) ? LevGrid.High(transform, HighCentre + Vector3.up * Lift, 8.5f).Spread(num5, 5f) : new List<Vector3>());
		List<Vector3> list5;
		List<Vector3> list6;
		if (Layout.NoGround)
		{
			List<Vector3> list4 = DryFloor().Spread(num2 + num3, 4f);
			list5 = list4.GetRange(0, Mathf.Min(num2, list4.Count));
			list6 = list4.GetRange(list5.Count, list4.Count - list5.Count);
		}
		else
		{
			list5 = LevGrid.Inside(transform, Layout, TopY).Spread(num2, 6f);
			list6 = LevGrid.Outside(transform, Shape, Layout).Spread(num3, 14f);
		}
		int num6 = 0;
		int num7 = 0;
		int num8 = 0;
		int num9 = 0;
		int num10 = 0;
		for (int num11 = 0; num11 < men.Count; num11++)
		{
			Man value = men[num11];
			if (!value.Seek)
			{
				continue;
			}
			if (value.High && value.Post)
			{
				if (num9 >= list2.Count)
				{
					continue;
				}
				value.Local = list2[num9++];
			}
			else if (value.High)
			{
				if (num10 >= list3.Count)
				{
					continue;
				}
				value.Local = list3[num10++];
			}
			else if (value.Post)
			{
				if (num6 >= list.Count)
				{
					continue;
				}
				value.Local = list[num6++];
			}
			else if (value.Roam)
			{
				if (num8 >= list6.Count)
				{
					continue;
				}
				value.Local = list6[num8++];
			}
			else
			{
				if (num7 >= list5.Count)
				{
					continue;
				}
				value.Local = list5[num7++];
			}
			if (value.Post)
			{
				value.Yaw = Mathf.Atan2(value.Local.x - (value.High ? HighCentre.x : 0f), value.Local.z - (value.High ? HighCentre.z : 0f)) * 57.29578f;
			}
			value.Seek = false;
			men[num11] = value;
		}
		Host.Log.LogInfo("lev castle: places for the pirates: tower 4's top " + num9 + " of " + num4 + " ranged and " + num10 + " of " + num5 + " melee; " + num6 + " of " + num + " high, " + num7 + " of " + num2 + " on the ground floor, " + num8 + " of " + num3 + " on the island.");
	}

	private LevGrid DryFloor()
	{
		return LevGrid.High(transform, new Vector3(0f, TopY + Layout.DryLevel, 0f), Layout.BoxX, requireFloor: true);
	}

	internal static bool InCradle(StampPiece p, List<StampPiece> cradle)
	{
		foreach (StampPiece item in cradle)
		{
			if (p.Prefab == item.Prefab && Mathf.Abs(p.Position.x - item.Position.x) < 0.2f && Mathf.Abs(p.Position.z - item.Position.z) < 0.2f)
			{
				return true;
			}
		}
		return false;
	}

	private void AddCradle()
	{
		foreach (StampPiece item in Cradle(YardShip))
		{
			if (item.Prefab != YardShip && item.Prefab != "piece_chest_barrel")
			{
				real.Add(item);
			}
		}
	}

	internal List<StampPiece> Cradle(string shipName, bool front = false)
	{
		bool flag = Layout.TwoIslands && !front;
		float num = (flag ? YardOut : (33f + Far));
		List<StampPiece> list = IslandBlueprint.Load("sea_shipyard.blueprint");
		List<StampPiece> list2 = new List<StampPiece>();
		StampPiece stampPiece = default;
		bool flag2 = false;
		foreach (StampPiece item in list)
		{
			if (item.Prefab == shipName)
			{
				stampPiece = item;
				flag2 = true;
				break;
			}
		}
		if (!flag2)
		{
			Host.Log.LogWarning("lev castle: the shipyard blueprint has no " + shipName + ".");
			return list2;
		}
		Vector3 vector = stampPiece.Rotation * Vector3.forward;
		vector.y = 0f;
		vector.Normalize();
		Vector3 vector2 = new Vector3(vector.z, 0f, 0f - vector.x);
		Vector3 zero = Vector3.zero;
		foreach (StampPiece item2 in list)
		{
			Vector3 vector3 = item2.Position - stampPiece.Position;
			if (!(Mathf.Abs(vector3.x * vector.x + vector3.z * vector.z) > ((shipName == "VikingShip") ? 13f : 8f)) && !(Mathf.Abs(vector3.x * vector2.x + vector3.z * vector2.z) > ((shipName == "VikingShip") ? 6f : 5f)))
			{
				list2.Add(item2);
				zero += new Vector3(item2.Position.x, 0f, item2.Position.z);
			}
		}
		zero /= (float)Mathf.Max(1, list2.Count);
		Quaternion quaternion = Turn(-90f);
		Vector3 vector4 = quaternion * zero;
		Vector3 vector5 = (flag ? YardPlace(new Vector3(0f, 0f, num)) : new Vector3(0f, 0f, num));
		Vector3 vector6 = new Vector3(0f - vector4.x, GroundAt(vector5.x, vector5.z) - 3.45f, num - vector4.z);
		for (int i = 0; i < list2.Count; i++)
		{
			StampPiece value = list2[i];
			value.Position = quaternion * value.Position + vector6;
			value.Rotation = quaternion * value.Rotation;
			if (flag)
			{
				value.Position = YardPlace(value.Position);
				value.Rotation = Turn(90f) * value.Rotation;
			}
			list2[i] = value;
		}
		return list2;
	}

	private void MistVolume()
	{
		GameObject prefab = ZNetScene.instance.GetPrefab("MistArea");
		Mister mister = ((prefab != null) ? prefab.GetComponent<Mister>() : null);
		if (mister == null)
		{
			Host.Log.LogWarning("lev castle: the game has no MistArea, no mist on this island.");
			return;
		}
		Transform transform = new GameObject("MistArea").transform;
		transform.SetParent(base.transform, worldPositionStays: false);
		transform.localPosition = Vector3.up * TopY;
		Mister mister2 = transform.gameObject.AddComponent<Mister>();
		float num = 0f;
		for (int i = 0; i < 360; i += 15)
		{
			Vector3 vector = Shape.CoastPoint(Turn(i) * Vector3.forward);
			num = Mathf.Max(num, Flat(vector.x, vector.z));
		}
		mister2.m_radius = num;
		mister2.m_height = mister.m_height;
		Host.Log.LogInfo("lev castle: mist over the island, " + num.ToString("0") + " m round, " + mister2.m_height.ToString("0") + " m high.");
	}

	private void Scenery_()
	{
		if (Layout.MistKeep)
		{
			MistVolume();
		}
		else
		{
			if (Layout.NoGround)
			{
				return;
			}
			if (Variant == 11)
			{
				MistVolume();
			}
			Transform transform = new GameObject("scenery").transform;
			transform.SetParent(base.transform, worldPositionStays: false);
			foreach (StampPiece item in Cradle(YardShip))
			{
				if (item.Prefab == YardShip)
				{
					YardVessel(transform, item);
				}
			}
			ShoreWrecks(transform);
		}
	}

	private void Update()
	{
		if (!ready)
		{
			return;
		}
		ZDO record = Record;
		if (record == null || Time.time < nextTick)
		{
			return;
		}
		nextTick = Time.time + 1f;
		try
		{
			Posts(record);
			Mechanisms(record);
			if (!view.IsOwner())
			{
				return;
			}
			if (record.GetInt(K("visited")) == 0 && AnyoneOn())
			{
				record.Set(K("visited"), 1);
			}
			if (stamping)
			{
				return;
			}
			if (record.GetInt(K("real")) == 0)
			{
				StartCoroutine(Stamp());
				return;
			}
			if (record.GetInt(K("fixed")) == 0)
			{
				MakeThings();
				record.Set(K("fixed"), 1);
				return;
			}
			if (record.GetInt(K("stocked")) == 0)
			{
				if (Loaded() && Stock(record))
				{
					record.Set(K("stocked"), 1);
				}
				return;
			}
			TowerWatch(record);
			if (record.GetInt(K("boss")) == 1 && Elapsed(record.GetLong(K("bossAt"), 0L)) >= 12f)
			{
				SpawnKeeper(record);
			}
		}
		catch (Exception ex)
		{
			Host.Log.LogError("lev castle: " + ex);
			nextTick = Time.time + 10f;
		}
	}

	private void ClearBeasts()
	{
		Fish[] array = UnityEngine.Object.FindObjectsByType<Fish>(FindObjectsSortMode.None);
		foreach (Fish fish in array)
		{
			if (fish != null && island.Covers(fish.transform.position))
			{
				Remove(fish.GetComponent<ZNetView>());
			}
		}
		foreach (Character item in new List<Character>(Character.GetAllCharacters()))
		{
			if (item != null && !item.IsPlayer() && !item.IsTamed() && item.GetComponent<SeaCorsair>() == null && island.Covers(item.transform.position))
			{
				Remove(item.GetComponent<ZNetView>());
			}
		}
		Leviathan[] array2 = UnityEngine.Object.FindObjectsByType<Leviathan>(FindObjectsSortMode.None);
		foreach (Leviathan leviathan in array2)
		{
			if (!(leviathan == null))
			{
				Vector3 vector = leviathan.transform.position - transform.position;
				vector.y = 0f;
				if (vector.magnitude < Shape.Reach + 35f)
				{
					Remove(leviathan.GetComponent<ZNetView>());
				}
			}
		}
	}

	private static void Remove(ZNetView other)
	{
		if (!(other == null) && other.IsValid())
		{
			other.ClaimOwnership();
			ZNetScene.instance.Destroy(other.gameObject);
		}
	}

	private IEnumerator Stamp()
	{
		stamping = true;
		foreach (ZDO item in Mine())
		{
			SeaIslandDirector.Remove(item);
		}
		ClearBeasts();
		List<StampPiece> list = new List<StampPiece>(real);
		if (Layout.MistKeep && Template == null)
		{
			MistRocks(list);
		}
		list.Sort((StampPiece a, StampPiece b) => a.Position.y.CompareTo(b.Position.y));
		int made = 0;
		int missing = 0;
		int n = 0;
		foreach (StampPiece item2 in list)
		{
			Vector3 pos = transform.TransformPoint(item2.Position);
			Quaternion rot = transform.rotation * item2.Rotation;
			if (item2.Location)
			{
				made += SeaPieces.SpawnLocation(item2.Prefab, pos, rot, Site, item2.Damaged, item2.Everything);
			}
			else
			{
				GameObject gameObject = SeaPieces.Spawn(item2.Prefab, pos, rot, Site, item2.Damaged, item2.Scale);
				if (gameObject == null)
				{
					missing++;
				}
				else
				{
					made++;
					if (item2.Health > 0f && item2.Health < 0.99f)
					{
						SeaPieces.SetHealth(gameObject, item2.Health);
					}
					if (item2.Prefab == "cliff_ashlands4")
					{
						KeepStill(gameObject);
					}
					if (item2.Prefab == "piece_drawbridge_log" && Layout.TwoIslands)
					{
						gameObject.GetComponent<ZNetView>().GetZDO().Set(LevBridge.Key, 1);
					}
				}
			}
			int num = n + 1;
			n = num;
			if (num % 50 == 0)
			{
				yield return null;
			}
		}
		yield return new WaitForSeconds(1f);
		if (roofBars.Count > 0)
		{
			int num2 = StampRoofBars();
			made += num2;
			missing += roofBars.Count - num2;
		}
		ClearBeasts();
		FewMushrooms();
		Record?.Set(K("real"), 1);
		stamping = false;
		Host.Log.LogInfo("lev castle: " + made + " thing(s) made" + ((missing > 0) ? (", " + missing + " of the game's missing") : "") + ".");
	}

	private bool Loaded()
	{
		LevLayout layout = Layout;
		foreach (ZDO item in Mine())
		{
			if (layout.InCore(transform.InverseTransformPoint(item.GetPosition())) && ZNetScene.instance.FindInstance(item) == null)
			{
				return false;
			}
		}
		return true;
	}

	private void MakeThings()
	{
		int num = 0;
		foreach (Thing thing in things)
		{
			GameObject gameObject = Make(thing.Prefab, thing.Local, thing.Yaw, thing.Local.y - 0.8f, thing.Local.y + 1.2f);
			if (!(gameObject == null))
			{
				SeaPieces.Tag(gameObject, Site);
				num++;
			}
		}
		Host.Log.LogInfo("lev castle: " + num + " of " + things.Count + " fire(s) and torch(es) made.");
	}

	private bool Stock(ZDO zdo)
	{
		int num = (Layout.MistKeep ? zdo.GetInt(K("mn")) : 0);
		int num2 = 0;
		for (int i = 0; i < num; i++)
		{
			if (zdo.GetVec3(K("p" + i), Vector3.zero) != Vector3.zero)
			{
				num2++;
			}
		}
		float topY = TopY;
		float chestYaw = 30f;
		Vector3 chest;
		Vector3 keeper;
		if (Layout.MistKeep)
		{
			if (!MistTreasure(out chest, out keeper))
			{
				return false;
			}
			chestYaw = Quaternion.LookRotation(keeper - chest).eulerAngles.y;
		}
		else if (Layout == LevLayout.Belmont)
		{
			Vector3 vector = HighChest + Vector3.up * Lift;
			Vector3 vector2 = HighKeeper + Vector3.up * Lift;
			chest = FloorUnder(vector + Vector3.up * 2f);
			keeper = FloorUnder(vector2 + Vector3.up * 2f);
			if (chest.y > vector.y + 1f || chest.y < vector.y - 1.5f)
			{
				chest = vector;
			}
			if (keeper.y > vector2.y + 1f || keeper.y < vector2.y - 1.5f)
			{
				keeper = vector2;
			}
			chestYaw = Mathf.Atan2(HighCentre.x - chest.x, HighCentre.z - chest.z) * 57.29578f;
		}
		else if (Layout.Keeper != Vector3.zero)
		{
			Vector3 vector3 = KeepLocal(Layout.Treasure);
			Vector3 vector4 = KeepLocal(Layout.Keeper);
			chest = FloorUnder(vector3 + Vector3.up * 2f);
			keeper = FloorUnder(vector4 + Vector3.up * 2f);
			if (chest.y > vector3.y + 1f || chest.y < vector3.y - 1.5f)
			{
				chest = vector3;
			}
			if (keeper.y > vector4.y + 1f || keeper.y < vector4.y - 1.5f)
			{
				keeper = vector4;
			}
			chestYaw = Mathf.Atan2(keeper.x - chest.x, keeper.z - chest.z) * 57.29578f;
		}
		else if (TopFloor(out chest, out keeper))
		{
			chestYaw = Mathf.Atan2(0f - chest.x, 0f - chest.z) * 57.29578f;
		}
		else
		{
			Host.Log.LogWarning("lev castle: no floor at the top of the building: the chest goes to the ground floor.");
			chest = new Vector3(ChestSpot.x, topY, ChestSpot.z);
			keeper = new Vector3(KeeperSpot.x, topY, KeeperSpot.z);
		}
		if (Layout.MistKeep)
		{
			if (!PlaceMistGarrison(chest, keeper))
			{
				return false;
			}
		}
		else
		{
			Places(chest);
		}
		bool flag = Biome >= 3;
		if (Layout.MistKeep && num2 > 0)
		{
			flag = false;
		}
		for (int j = num; j < men.Count; j++)
		{
			Man man = men[j];
			if (man.Seek)
			{
				Host.Log.LogWarning("lev castle: no place for a pirate (" + man.Role.ToString() + ").");
				continue;
			}
			if (Layout == LevLayout.Castle && man.Post && man.Local.y > topY + 6f)
			{
				man.Local = Edge(man.Local);
			}
			bool flag2 = flag && man.Role == CorsairRole.Archer;
			string prefabName = (((Biome == 5) & flag2) ? SeaNames.Corsair(Tier, CorsairRole.Mage, (rng.Next(2) == 0) ? "Raven" : "FrostRaven") : SeaCorsairs.Pick(Tier, flag2 ? CorsairRole.Mage : man.Role));
			if (man.Guard)
			{
				man.Local = GuardFloor(man.Local);
			}
			bool flag3 = man.Post && (man.Guard || Layout.MistKeep || Physics.Raycast(transform.TransformPoint(man.Local) + Vector3.up * 0.5f, Vector3.down, 2.5f, LayerMask.GetMask("Default", "static_solid", "piece"), QueryTriggerInteraction.Ignore));
			GameObject gameObject;
			if (!(Layout.MistKeep | flag3) && man.Room <= 0)
			{
				gameObject = ((!man.Roam) ? Make(prefabName, man.Local, man.Yaw, (Layout == LevLayout.Castle) ? (topY - 0.8f) : (man.Local.y - 0.6f), (Layout == LevLayout.Castle) ? (topY + 1.5f) : (man.Local.y + 1f)) : Make(prefabName, man.Local, man.Yaw, man.Local.y - 0.8f, man.Local.y + 1.5f));
			}
			else
			{
				GameObject prefab = ZNetScene.instance.GetPrefab(prefabName);
				gameObject = ((prefab != null) ? UnityEngine.Object.Instantiate(prefab, transform.TransformPoint(man.Local), transform.rotation * Turn(man.Yaw)) : null);
			}
			if (gameObject == null && Layout.NoGround && !man.Post)
			{
				foreach (Vector3 item in DryFloor().Spread(8, 3f))
				{
					gameObject = Make(prefabName, item, man.Yaw, item.y - 0.8f, item.y + 1.5f);
					if (gameObject != null)
					{
						man.Local = item;
						break;
					}
				}
			}
			ZNetView zNetView = ((gameObject != null) ? gameObject.GetComponent<ZNetView>() : null);
			if (zNetView == null || zNetView.GetZDO() == null)
			{
				Host.Log.LogWarning("lev castle: a pirate (" + man.Role.ToString() + ") was not made.");
				if (Layout.MistKeep)
				{
					return false;
				}
				continue;
			}
			if (flag2)
			{
				flag = false;
			}
			BaseAI component = gameObject.GetComponent<BaseAI>();
			if (component != null)
			{
				component.SetPatrolPoint();
			}
			zdo.Set(K("m" + num), zNetView.GetZDO().m_uid);
			if (flag3)
			{
				zdo.Set(K("p" + num), transform.TransformPoint(man.Local));
				num2++;
			}
			else if (man.Roam)
			{
				zdo.Set(K("r" + num), 1);
				zdo.Set(K("g" + num), gameObject.transform.position);
			}
			else if (man.Room > 0)
			{
				zdo.Set(K("r" + num), 2 + man.Room);
				zdo.Set(K("g" + num), gameObject.transform.position);
			}
			else if (man.High)
			{
				zdo.Set(K("r" + num), 2);
				zdo.Set(K("g" + num), gameObject.transform.position);
			}
			else
			{
				zdo.Set(K("g" + num), gameObject.transform.position);
			}
			num++;
			if (Layout.MistKeep)
			{
				zdo.Set(K("mn"), num);
			}
			if (num >= 39)
			{
				break;
			}
		}
		zdo.Set(K("mn"), num);
		zdo.Set(K("kspot"), keeper);
		string text = "the chest waits for its lever";
		if (!Layout.TwoIslands)
		{
			text = (PutChest(chest, keeper, chestYaw) ? "the chest" : "NO chest");
		}
		Host.Log.LogInfo("lev castle: " + num + " pirate(s) (" + num2 + " at posts: towers and over the door) and " + text + " put in place.");
		return true;
	}

	private bool PutChest(Vector3 chestAt, Vector3 keeperAt, float chestYaw)
	{
		GameObject gameObject = ((Layout.MistKeep || Layout.TwoIslands) ? UnityEngine.Object.Instantiate(ZNetScene.instance.GetPrefab(ChestName), transform.TransformPoint(chestAt), transform.rotation * Turn(chestYaw)) : Make(ChestName, chestAt, chestYaw, chestAt.y - 0.5f, chestAt.y + 0.7f));
		Host.Log.LogInfo("lev castle: the chest at " + chestAt.ToString("0.0") + ", the keeper's place " + keeperAt.ToString("0.0") + ".");
		ZNetView zNetView = ((gameObject != null) ? gameObject.GetComponent<ZNetView>() : null);
		if (zNetView == null || zNetView.GetZDO() == null)
		{
			Host.Log.LogWarning("lev castle: the chest was not made.");
			return false;
		}
		SeaPieces.Tag(gameObject, Site);
		SeaLootFill seaLootFill = gameObject.AddComponent<SeaLootFill>();
		seaLootFill.Tier = Tier;
		seaLootFill.Maybe = new string[3]
		{
			"IT_Kaolin:1:5:70",
			"IT_Clay:1:1:20",
			Shards[Mathf.Clamp(Biome, 0, Shards.Length - 1)] + ":1:3:100"
		};
		return true;
	}

	private void Posts(ZDO zdo)
	{
		int num = zdo.GetInt(K("mn"));
		for (int i = 0; i < num && i < 40; i++)
		{
			Vector3 vec = zdo.GetVec3(K("p" + i), Vector3.zero);
			Vector3 vec2 = zdo.GetVec3(K("g" + i), Vector3.zero);
			GameObject gameObject = ZNetScene.instance.FindInstance(zdo.GetZDOID(K("m" + i)));
			if (gameObject != null && Layout.MistKeep)
			{
				BaseAI component = gameObject.GetComponent<BaseAI>();
				if (component != null)
				{
					component.m_mistVision = true;
				}
			}
			if ((vec == Vector3.zero && vec2 == Vector3.zero) || gameObject == null)
			{
				continue;
			}
			if (vec != Vector3.zero)
			{
				if (gameObject.GetComponent<LevPost>() == null)
				{
					gameObject.AddComponent<LevPost>().At = vec;
				}
			}
			else if (gameObject.GetComponent<LevWalker>() == null)
			{
				LevWalker levWalker = gameObject.AddComponent<LevWalker>();
				levWalker.Castle = this;
				levWalker.Home = vec2;
				levWalker.Area = zdo.GetInt(K("r" + i));
			}
		}
	}

	internal LevGrid Grid(int area)
	{
		ZDO record = Record;
		if (!ready || record == null || record.GetInt(K("stocked")) != 1 || area < 0 || area >= grids.Length)
		{
			return null;
		}
		LevGrid levGrid = grids[area];
		if (levGrid != null && Time.time - levGrid.Built < 120f)
		{
			return levGrid;
		}
		if (Layout.NoGround && area < 2)
		{
			levGrid = DryFloor();
		}
		else
		{
			levGrid = ((area >= 3) ? RoomGrid(area - 3) : (area switch
			{
				1 => LevGrid.Outside(transform, Shape, Layout),
				0 => LevGrid.Inside(transform, Layout, TopY),
				_ => LevGrid.High(transform, HighCentre + Vector3.up * Lift, 8.5f),
			}));
		}
		grids[area] = levGrid;
		Host.Log.LogInfo("lev castle: the pirates' ground " + area switch
		{
			1 => "on the island",
			0 => "in the building",
			_ => "on tower 4's top",
		} + ": " + levGrid.Count + " place(s).");
		return levGrid;
	}

	private void FewMushrooms()
	{
		if (Biome != 0 || Template != null)
		{
			return;
		}
		List<ZDO> list = new List<ZDO>();
		foreach (ZDO item in Mine())
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(item.GetPrefab());
			if (prefab != null && prefab.name == "Pickable_Mushroom")
			{
				list.Add(item);
			}
		}
		if (list.Count <= 5)
		{
			return;
		}
		Func<ZDO, float> toHouse = (ZDO z) =>
		{
			Vector3 vector = transform.InverseTransformPoint(z.GetPosition());
			float num2 = 1000f;
			for (int i = 0; i < HousePlots.Length; i++)
			{
				Vector3 vector2 = HousePlot(i);
				num2 = Mathf.Min(num2, Flat(vector.x - vector2.x, vector.z - vector2.z));
			}
			return num2;
		};
		list.Sort((ZDO p, ZDO q) => toHouse(p).CompareTo(toHouse(q)));
		for (int num = 0; num < list.Count - 5; num++)
		{
			Take(list[num]);
		}
	}

	private static void Take(ZDO z)
	{
		ZNetView zNetView = ZNetScene.instance.FindInstance(z);
		if (zNetView != null)
		{
			Remove(zNetView);
		}
		else
		{
			SeaIslandDirector.Remove(z);
		}
	}

	private GameObject Make(string prefabName, Vector3 local, float yaw, float low, float high)
	{
		GameObject prefab = ZNetScene.instance.GetPrefab(prefabName);
		if (prefab == null)
		{
			Host.Log.LogWarning("lev castle: no prefab " + prefabName);
			return null;
		}
		float y = transform.position.y;
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");
		for (int i = 0; i < 8; i++)
		{
			float num = ((i == 0) ? 0f : (UnityEngine.Random.Range(-1f, 1f) * (float)i * 0.5f));
			float num2 = ((i == 0) ? 0f : (UnityEngine.Random.Range(-1f, 1f) * (float)i * 0.5f));
			Vector3 position = transform.TransformPoint(new Vector3(local.x + num, 0f, local.z + num2));
			RaycastHit[] array = Physics.RaycastAll(new Vector3(position.x, y + 90f, position.z), Vector3.down, 125f, mask, QueryTriggerInteraction.Ignore);
			Array.Sort(array, (RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance));
			RaycastHit[] array2 = array;
			for (int num3 = 0; num3 < array2.Length; num3++)
			{
				RaycastHit raycastHit = array2[num3];
				float num4 = raycastHit.point.y - y;
				if (!(num4 < low) && !(num4 > high) && !(raycastHit.normal.y < 0.5f) && (!(prefab.GetComponent<Character>() != null) || !Physics.CheckCapsule(raycastHit.point + Vector3.up * 0.6f, raycastHit.point + Vector3.up * 1.7f, 0.4f, mask, QueryTriggerInteraction.Ignore)))
				{
					position.y = ((prefabName == ChestName || prefabName == "CastleKit_groundtorch") ? raycastHit.point.y : (raycastHit.point.y + 0.15f));
					return UnityEngine.Object.Instantiate(prefab, position, transform.rotation * Turn(yaw));
				}
			}
		}
		Host.Log.LogWarning("lev castle: no ground for " + prefabName + " near " + local.ToString("0.0") + ".");
		return null;
	}

	internal int KeeperStage()
	{
		ZDO record = Record;
		if (record == null)
		{
			return 1;
		}
		int num = record.GetInt(K("boss"));
		if (num != 2)
		{
			return num;
		}
		if (Elapsed(record.GetLong(K("keeperAt"), 0L)) < 3f)
		{
			return 1;
		}
		ZDOID zDOID = record.GetZDOID(K("keeper"));
		ZDO zDO = (zDOID.IsNone() ? null : ZDOMan.instance.GetZDO(zDOID));
		if (zDO == null || !(zDO.GetFloat(ZDOVars.s_health, 1f) > 0f))
		{
			return 2;
		}
		return 1;
	}

	private static Vector3 ChestLid(GameObject chest)
	{
		Vector3 position = chest.transform.position;
		Collider[] componentsInChildren = chest.GetComponentsInChildren<Collider>();
		foreach (Collider collider in componentsInChildren)
		{
			if (collider.enabled && !collider.isTrigger)
			{
				position.y = Mathf.Max(position.y, collider.bounds.max.y);
			}
		}
		return position;
	}

	internal void AskSummon(Container chest)
	{
		ZNetView component = chest.GetComponent<ZNetView>();
		if (!(component == null) && component.IsValid())
		{
			if (!offeringShown)
			{
				offeringShown = true;
				Effects(Offering, ChestLid(chest.gameObject));
			}
			View.InvokeRPC("it_lev_summon", component.GetZDO().m_uid);
		}
	}

	private void RPC_Summon(long sender, ZDOID chestId)
	{
		ZDO record = Record;
		if (record != null && view.IsOwner() && record.GetInt(K("boss")) == 0)
		{
			ZDO zDO = ZDOMan.instance.GetZDO(chestId);
			if (IsOf(zDO, Site) && zDO.GetPrefab() == ChestName.GetStableHashCode())
			{
				GameObject gameObject = ZNetScene.instance.FindInstance(chestId);
				Vector3 at = ((gameObject != null) ? ChestLid(gameObject) : zDO.GetPosition());
				record.Set(K("boss"), 1);
				record.Set(K("bossAt"), ZNet.instance.GetTime().Ticks);
				Effects(SummonStart, at);
				Host.Log.LogInfo("lev castle: the chest was tried: the keeper is called.");
			}
		}
	}

	private Vector3 KeeperLocal()
	{
		Vector3 vector = Record?.GetVec3(K("kspot"), Vector3.zero) ?? Vector3.zero;
		if (!(vector != Vector3.zero))
		{
			return new Vector3(KeeperSpot.x, TopY, KeeperSpot.z);
		}
		return vector;
	}

	private static void Effects(string[] names, Vector3 at)
	{
		foreach (string text in names)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(text);
			if (prefab != null)
			{
				UnityEngine.Object.Instantiate(prefab, at, Quaternion.identity);
			}
			else
			{
				Host.Log.LogWarning("lev castle: no effect " + text);
			}
		}
	}

	private void SpawnKeeper(ZDO zdo)
	{
		string text = ((Biome == 0) ? SeaCorsairs.IdWithVariant(2, CorsairRole.Boss, "Meadows") : SeaNames.Corsair(Tier, CorsairRole.Boss));
		Vector3 local = KeeperLocal();
		GameObject gameObject = Make(text, local, 0f, local.y - 0.5f, local.y + 0.7f);
		ZNetView zNetView = ((gameObject != null) ? gameObject.GetComponent<ZNetView>() : null);
		zdo.Set(K("boss"), 2);
		zdo.Set(K("keeperAt"), ZNet.instance.GetTime().Ticks);
		if (zNetView == null || zNetView.GetZDO() == null)
		{
			Host.Log.LogError("lev castle: the keeper " + text + " could not be made; the chest is free.");
			return;
		}
		zdo.Set(K("keeper"), zNetView.GetZDO().m_uid);
		int num = zdo.GetInt(K("mn"));
		if (num < 40)
		{
			zdo.Set(K("m" + num), zNetView.GetZDO().m_uid);
			zdo.Set(K("mn"), num + 1);
		}
		Effects(SummonDone, gameObject.transform.position);
		BaseAI component = gameObject.GetComponent<BaseAI>();
		if (component != null)
		{
			component.SetPatrolPoint();
			component.Alert();
		}
		Host.Log.LogInfo("lev castle: the keeper " + text + " has come.");
	}

	private bool AnyoneOn()
	{
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			if (!(allPlayer == null))
			{
				Vector3 local = island.Local(allPlayer.transform.position);
				if (!(allPlayer.transform.position.y <= transform.position.y - 1f) && ((island.Covers(allPlayer.transform.position) && Shape.Inland(local.x, local.z) >= 0f) || (Layout.TwoIslands && Layout.InBuilding(local))))
				{
					return true;
				}
			}
		}
		return false;
	}

	internal static float Elapsed(long ticks)
	{
		if (ZNet.instance == null)
		{
			return 0f;
		}
		return Mathf.Max(0f, (float)(ZNet.instance.GetTime() - new DateTime(ticks)).TotalSeconds);
	}

	internal static LevCastle Nearest(Vector3 point, float range)
	{
		LevCastle result = null;
		float num = range * range;
		foreach (LevCastle item in All)
		{
			if (!(item == null) && item.ready)
			{
				Vector3 vector = item.transform.position - point;
				vector.y = 0f;
				if (vector.sqrMagnitude < num)
				{
					num = vector.sqrMagnitude;
					result = item;
				}
			}
		}
		return result;
	}

	internal static bool IsOf(ZDO z, int site)
	{
		if (z != null)
		{
			return z.GetInt(TagKey) == site + 1;
		}
		return false;
	}

	internal static bool IsPlayersBuilding(ZDO z, GameObject prefab)
	{
		if (prefab.GetComponent<Piece>() != null && prefab.GetComponent<Ship>() == null && prefab.GetComponent<Vagon>() == null)
		{
			return z.GetLong(ZDOVars.s_creator, 0L) != 0;
		}
		return false;
	}

	private List<ZDO> Mine()
	{
		List<ZDO> list = new List<ZDO>();
		ZDO record = Record;
		if (record == null)
		{
			return list;
		}
		int site = Site;
		foreach (ZDO item in SeaPieces.Gather(record.GetPosition(), 150f))
		{
			if (IsOf(item, site))
			{
				list.Add(item);
			}
		}
		return list;
	}

	private Vector3 Written(Vector3 p)
	{
		return p + Vector3.up * Lift;
	}

	private Vector3 YardPlace(Vector3 p)
	{
		return Turn(90f) * p + new Vector3(0f, 0f, Layout.YardZ);
	}

	private bool InYard(float x, float z, float radius)
	{
		Vector3 vector = Turn(-90f) * new Vector3(x, 0f, z - Layout.YardZ);
		bool flag = YardShip == "VikingShip";
		if (Mathf.Abs(vector.x) < 6f + radius && vector.z > CradleZ - (flag ? 16f : 11f) - radius)
		{
			return vector.z < CradleZ + (flag ? 16f : 12f) + radius;
		}
		return false;
	}

	private bool InField(Vector3 local, float margin)
	{
		LevLayout layout = Layout;
		if (Mathf.Abs(local.x - layout.Field.x) <= layout.FieldHalf + margin)
		{
			return Mathf.Abs(local.z - layout.Field.y) <= layout.FieldHalf + margin;
		}
		return false;
	}

	private bool ChurnOpen(float x, float z, float radius)
	{
		if (Layout.FromBuilding(x, z) >= radius + 2f && !InField(new Vector3(x, 0f, z), radius + 0.5f))
		{
			return !InYard(x, z, radius);
		}
		return false;
	}

	private bool ClearGround(float x, float z)
	{
		if (Shape.Inland(x, z) >= 1f && Layout.FromBuilding(x, z) >= 1f && !InField(new Vector3(x, 0f, z), 1.5f))
		{
			return !InYard(x, z, 0f);
		}
		return false;
	}

	private bool MayBuild(Vector3 local)
	{
		if (InField(local, 0f))
		{
			return true;
		}
		LevLayout layout = Layout;
		if (local.z >= layout.CutZ)
		{
			return false;
		}
		float num = Shape.Inland(local.x, local.z);
		if (num >= 0f && num <= layout.ShoreBand)
		{
			return layout.FromBuilding(local.x, local.z) >= layout.BandClear;
		}
		return false;
	}

	internal bool Forbids(Vector3 at)
	{
		if (island == null || island.Shape == null || Editing)
		{
			return false;
		}
		Vector3 local = island.Local(at);
		LevCastleShape levCastleShape = (LevCastleShape)island.Shape;
		LevLayout layout = Layout;
		if (layout.NoGround || layout.TwoIslands)
		{
			if (local.x * local.x + local.z * local.z > levCastleShape.Reach * levCastleShape.Reach)
			{
				return false;
			}
			if (!layout.NoGround)
			{
				return !MayBuild(local);
			}
			return levCastleShape.Inland(local.x, local.z) >= -10f;
		}
		if (island.Covers(at) && levCastleShape.Inland(local.x, local.z) >= 0f)
		{
			return !levCastleShape.OnBeach(local.x, local.z);
		}
		return false;
	}

	private void ChurnGuards()
	{
		CorsairRole[] array = new CorsairRole[4]
		{
			CorsairRole.Raider,
			CorsairRole.Axeman,
			CorsairRole.Brute,
			CorsairRole.Raider
		};
		for (int i = 0; i < GuardPlaces.Length; i++)
		{
			men.Add(new Man
			{
				Role = array[i],
				Local = GuardPlaces[i] + Vector3.up * Lift,
				Yaw = 0f,
				Post = true,
				Guard = true
			});
		}
	}

	private Vector3 GuardFloor(Vector3 at)
	{
		float num = float.MinValue;
		RaycastHit[] array = Physics.RaycastAll(transform.TransformPoint(at + Vector3.up * 3f), Vector3.down, 7f, Stands | LayerMask.GetMask("terrain"), QueryTriggerInteraction.Ignore);
		for (int i = 0; i < array.Length; i++)
		{
			RaycastHit raycastHit = array[i];
			Vector3 vector = transform.InverseTransformPoint(raycastHit.point);
			if (raycastHit.normal.y >= 0.7f && vector.y <= at.y + 1f && vector.y > num)
			{
				num = vector.y;
			}
		}
		if (num == float.MinValue)
		{
			Host.Log.LogWarning("lev castle: no floor for a guard at " + at.ToString("0.0") + ".");
			return at;
		}
		return new Vector3(at.x, num + 0.05f, at.z);
	}

	private void ChurnFinish()
	{
		LevLayout layout = Layout;
		int num = real.RemoveAll(LooseStone);
		Host.Log.LogInfo("lev castle: " + num + " stone(s) that would hang in the air left out.");
		real.RemoveAll((StampPiece p) => p.Prefab == "piece_beehive" && (p.Position - Written(HiddenChest)).sqrMagnitude < 1f);
		Restore("piece_table", TableSpot, new Quaternion(0f, -0.707f, 0f, 0.707f), 0.5f);
		Restore("piece_chair03", ChairSpot, new Quaternion(0.624f, -0.333f, -0.333f, -0.624f), 0.1f);
		Restore("iron_wall_2x2", GrateSpot, new Quaternion(0f, -1f, 0f, -0.004f), 0.5f);
		if (!real.Exists((StampPiece p) => p.Prefab == "piece_drawbridge_log"))
		{
			real.Add(new StampPiece
			{
				Prefab = "piece_drawbridge_log",
				Position = KeepLocal(layout.BridgeAt),
				Rotation = Turn(layout.BlueprintYaw) * layout.BridgeTurn,
				Scale = Vector3.one
			});
		}
		ExtendLegs();
	}

	private float Seabed(float x, float z)
	{
		Vector3 vector = transform.TransformPoint(new Vector3(x, 0f, z));
		float num = WorldGenerator.instance.GetHeight(vector.x, vector.z) - transform.position.y;
		float num2 = Shape.GroundHeight(x, z, num);
		if (!float.IsNaN(num2))
		{
			return num2;
		}
		return num;
	}

	private void Restore(string prefab, Vector3 spot, Quaternion turn, float health)
	{
		Vector3 at = Written(spot);
		if (!real.Exists((StampPiece p) => p.Prefab == prefab && (p.Position - at).sqrMagnitude < 0.25f))
		{
			real.Add(new StampPiece
			{
				Prefab = prefab,
				Position = at,
				Rotation = turn,
				Scale = Vector3.one,
				Health = health
			});
		}
	}

	private bool LooseStone(StampPiece p)
	{
		float num = p.Position.y - TopY;
		if ((p.Prefab == "stone_wall_2x1" || p.Prefab == "stone_wall_1x1" || p.Prefab == "vines") && p.Position.z > 13.5f && p.Position.z < 21.5f && p.Position.x > -1f && p.Position.x < 12f && num > -0.6f)
		{
			return num < 2.4f;
		}
		return false;
	}

	private static string Spot_(StampPiece p)
	{
		return p.Prefab + ":" + Mathf.RoundToInt(p.Position.x * 3f) + ":" + Mathf.RoundToInt(p.Position.y * 3f) + ":" + Mathf.RoundToInt(p.Position.z * 3f);
	}

	private void ExtendLegs()
	{
		LevLayout layout = Layout;
		float top = TopY;
		HashSet<string> hashSet = new HashSet<string>();
		foreach (StampPiece item in real)
		{
			hashSet.Add(Spot_(item));
		}
		int num = 0;
		float[] pierZ = layout.PierZ;
		foreach (float pier in pierZ)
		{
			List<StampPiece> list = real.FindAll((StampPiece p) =>
			{
				if (Mathf.Abs(p.Position.x - layout.PierX) > layout.PierHalfX || Mathf.Abs(p.Position.z - pier) > layout.PierHalfZ)
				{
					return false;
				}
				float num6 = p.Position.y - top;
				if (p.Prefab == "stone_wall_2x1" || p.Prefab == "stone_wall_1x1")
				{
					if (num6 > -0.6f)
					{
						return num6 < 2.6f;
					}
					return false;
				}
				return p.Prefab == "woodiron_pole" && num6 > 0f && num6 < 3f;
			});
			float num2 = float.MaxValue;
			for (int num3 = -1; num3 <= 1; num3++)
			{
				for (int num4 = -1; num4 <= 1; num4++)
				{
					num2 = Mathf.Min(num2, Seabed(layout.PierX + (float)num3 * 5f, pier + (float)num4 * 2f));
				}
			}
			for (int num5 = 1; num5 <= 14 && top - 0.6f - 4f * (float)(num5 - 1) > num2 - 0.5f; num5++)
			{
				foreach (StampPiece item2 in list)
				{
					StampPiece stampPiece = item2;
					stampPiece.Position = item2.Position + Vector3.down * (4f * (float)num5);
					if (hashSet.Add(Spot_(stampPiece)))
					{
						real.Add(stampPiece);
						num++;
					}
				}
			}
		}
		Host.Log.LogInfo("lev castle: the viaduct's legs carried down: " + num + " piece(s).");
	}

	private void MakeChurnLevers()
	{
		Transform transform = new GameObject("mechanisms").transform;
		transform.SetParent(base.transform, worldPositionStays: false);
		MakeBridgeLever(transform);
		Vector3 localPosition = FloorUnder(Written(LeverSpot) + Vector3.up);
		if (Mathf.Abs(localPosition.y - Written(LeverSpot).y) > 0.6f)
		{
			localPosition = Written(LeverSpot);
		}
		Lever.Make(transform, "floor", localPosition, Vector3.back, null, "lev" + 5, "Lever", () => (PulledAt(5) == 0L) ? "Pull" : "", (Humanoid user) =>
		{
			if (PulledAt(5) != 0L)
			{
				return false;
			}
			View.InvokeRPC("it_lev_lever", 5);
			return true;
		}).Drive = () => (PulledAt(5) == 0L) ? 0f : 1f;
		transform.gameObject.AddComponent<LevMoving>().Sinking(this, 5, LeverSpot, GrateSpot, (string name, Vector3 p) => name == "iron_wall_2x2" && (p - GrateSpot).sqrMagnitude < 0.25f, 2f, 3f);
		Host.Log.LogInfo("lev castle: the grate's lever at " + localPosition.ToString("0.0") + ".");
	}

	private void ShowChest()
	{
		foreach (ZDO item in Mine())
		{
			if (item.GetPrefab() == ChestName.GetStableHashCode())
			{
				return;
			}
		}
		Vector3 vector = Written(HiddenChest);
		Vector3 vector2 = FloorUnder(vector + Vector3.up);
		if (Mathf.Abs(vector2.y - vector.y) < 0.6f)
		{
			vector = vector2;
		}
		Vector3 vector3 = vector;
		float chestYaw = -90f;
		float[] array = new float[4] { -90f, 90f, 0f, 180f };
		foreach (float num in array)
		{
			Vector3 vector4 = vector + Turn(num) * Vector3.forward * 1.8f;
			Vector3 vector5 = FloorUnder(vector4 + Vector3.up);
			if (!(vector5 == vector4 + Vector3.up) && !(Mathf.Abs(vector5.y - vector.y) > 0.6f) && Free(vector5, 0.45f))
			{
				vector3 = vector5;
				chestYaw = num;
				break;
			}
		}
		Record?.Set(K("kspot"), vector3);
		PutChest(vector, vector3, chestYaw);
	}

	private void MakeBridgeLever(Transform holder)
	{
		Vector3 vector = Layout.LeverAt + Vector3.up * (TopY - 4f);
		if (Physics.Raycast(transform.TransformPoint(vector + Vector3.back * 2.5f), transform.TransformDirection(Vector3.forward), out var hitInfo, 5f, Stands, QueryTriggerInteraction.Ignore))
		{
			vector = transform.InverseTransformPoint(hitInfo.point);
		}
		else
		{
			Host.Log.LogWarning("lev castle: no face of the pillar found for the lever.");
		}
		Lever.Make(holder, "wall", vector, Vector3.back, null, "lev" + 4, "Lever", () => (PulledAt(4) == 0L) ? "Pull" : "", (Humanoid user) =>
		{
			if (PulledAt(4) != 0L)
			{
				return false;
			}
			View.InvokeRPC("it_lev_lever", 4);
			return true;
		}).Drive = () => (PulledAt(4) == 0L) ? 0f : 1f;
		Host.Log.LogInfo("lev castle: the drawbridge's lever at " + vector.ToString("0.0") + ".");
	}

	private void LowerBridge()
	{
		int stableHashCode = "piece_drawbridge_log".GetStableHashCode();
		int num = 0;
		foreach (ZDO item in Mine())
		{
			if (item.GetPrefab() == stableHashCode)
			{
				item.SetOwner(ZDOMan.GetSessionID());
				item.Set(ZDOVars.s_state, 1);
				num++;
			}
		}
		Host.Log.LogInfo("lev castle: " + num + " drawbridge(s) let down.");
	}

	private bool Open(float x, float z, float radius, float inland)
	{
		if (Shape.Inland(x, z) < inland)
		{
			return false;
		}
		LevLayout layout = Layout;
		float far = Far;
		if (layout.MistKeep && OnHarbourPath(x, z, 2f + radius))
		{
			return false;
		}
		if (Mountain && (Shape.Steep(x, z) || Shape.OnSummit(x, z)))
		{
			return false;
		}
		if (layout.TwoIslands)
		{
			if (!ChurnOpen(x, z, radius))
			{
				return false;
			}
			foreach (Vector3 plot in plots)
			{
				if (Flat(x - plot.x, z - plot.y) < plot.z + radius * 0.6f)
				{
					return false;
				}
			}
			foreach (Vector3 item in taken)
			{
				if (Flat(x - item.x, z - item.y) < item.z + radius)
				{
					return false;
				}
			}
			return true;
		}
		if (Mathf.Abs(x) < layout.ClearX + radius * 0.5f && z > 0f - layout.ClearBack - radius * 0.5f && z < layout.ClearFront + radius * 0.5f)
		{
			return false;
		}
		if (layout.Scattered && layout.FromBuilding(x, z) < radius + 2f)
		{
			return false;
		}
		if (!layout.MistKeep && Mathf.Abs(x) < ((Biome == 6) ? 9f : 6f) + radius && z > CradleZ - ((Biome == 6) ? 21f : ((YardShip == "VikingShip") ? 16f : 11f)) - radius && z < CradleZ + ((Biome == 6) ? 21f : ((YardShip == "VikingShip") ? 16f : 12f)) + radius)
		{
			return false;
		}
		if (Mathf.Abs(x) < 20f && z > 42f + far - 2f)
		{
			return false;
		}
		if (Shape.RoadDistance(x, z) < 1.8f + radius * 0.6f)
		{
			return false;
		}
		foreach (Vector3 plot2 in plots)
		{
			if (Flat(x - plot2.x, z - plot2.y) < plot2.z + radius * 0.6f)
			{
				return false;
			}
		}
		foreach (Vector3 item2 in taken)
		{
			if (Flat(x - item2.x, z - item2.y) < item2.z + radius)
			{
				return false;
			}
		}
		return true;
	}

	private bool Find(float from, float to, float radius, float inlandFrom, float inlandTo, out float x, out float z)
	{
		for (int i = 0; i < 250; i++)
		{
			float f = Between(0f, 6.2832f);
			float num = Between(from, to);
			x = Mathf.Cos(f) * num;
			z = Mathf.Sin(f) * num;
			if (Shape.Inland(x, z) <= inlandTo && Open(x, z, radius, inlandFrom))
			{
				return true;
			}
		}
		x = 0f;
		z = 0f;
		return false;
	}

	private void Strew(string[] kinds, int count, float radius, float sink = 0.05f, float scaleFrom = 1f, float scaleTo = 1f, float inlandFrom = 3.5f, float inlandTo = 1000f)
	{
		int num = 0;
		for (int i = 0; i < count; i++)
		{
			if (Find(Inner, 68f + Far, radius, inlandFrom, inlandTo, out var x, out var z))
			{
				taken.Add(new Vector3(x, z, radius));
				string prefab = kinds[num % kinds.Length];
				real.Add(new StampPiece
				{
					Prefab = prefab,
					Position = new Vector3(x, GroundAt(x, z) - sink, z),
					Rotation = Turn(Between(0f, 360f)),
					Scale = Vector3.one * Between(scaleFrom, scaleTo)
				});
				num++;
			}
		}
		if (num < count)
		{
			Host.Log.LogInfo("lev castle: room for " + num + " of " + count + " " + kinds[0] + ".");
		}
	}

	private void Blocks(int total)
	{
		string[] list = ((!Layout.MistKeep) ? new string[3] { "stone_wall_1x1", "stone_wall_2x1", "stone_floor_2x2" } : new string[4] { "blackmarble_1x1", "blackmarble_2x1x1", "blackmarble_2x2x2", "blackmarble_floor" });
		int num = 0;
		for (int i = 0; i < total; i++)
		{
			if (num >= total)
			{
				break;
			}
			if (Find(17f + Layout.Grow, 55f + Far, 2.2f, 4f, 1000f, out var x, out var z))
			{
				taken.Add(new Vector3(x, z, 2.2f));
				int num2 = Mathf.Min(1 + rng.Next(3), total - num);
				float num3 = Between(0f, 360f);
				float num4 = GroundAt(x, z);
				real.Add(Block(Pick(list), new Vector3(x, num4 + 0.15f, z), num3));
				if (num2 > 1)
				{
					Vector3 vector = Turn(num3) * new Vector3(Between(1.5f, 1.9f), 0f, Between(-0.3f, 0.3f));
					real.Add(Block(Pick(list), new Vector3(x + vector.x, GroundAt(x + vector.x, z + vector.z) + 0.1f, z + vector.z), num3 + 90f + Between(-12f, 12f)));
				}
				if (num2 > 2)
				{
					real.Add(Block(Layout.MistKeep ? "blackmarble_2x1x1" : "stone_wall_2x1", new Vector3(x, num4 + 1.05f, z), num3 + 90f + Between(-15f, 15f)));
				}
				num += num2;
			}
		}
	}

	private StampPiece Block(string prefab, Vector3 local, float yaw)
	{
		Quaternion rotation = (Layout.MistKeep ? Quaternion.Euler(Between(-25f, 25f), yaw, Between(-85f, 85f)) : Quaternion.Euler(Between(-4f, 4f), yaw, Between(-4f, 4f)));
		return new StampPiece
		{
			Prefab = prefab,
			Position = local,
			Rotation = rotation,
			Scale = Vector3.one
		};
	}

	private void Decorate()
	{
		taken.Clear();
		plots.Clear();
		zones.Clear();
		if (!Mountain)
		{
			Vector2[] fires = Fires;
			for (int i = 0; i < fires.Length; i++)
			{
				Vector2 vector = fires[i];
				Vector2 vector2 = Layout.Out(vector.x, vector.y);
				taken.Add(new Vector3(vector2.x, vector2.y, 1.5f));
			}
			fires = Torches;
			for (int i = 0; i < fires.Length; i++)
			{
				Vector2 vector3 = fires[i];
				Vector2 vector4 = Layout.Out(vector3.x, vector3.y);
				taken.Add(new Vector3(vector4.x, vector4.y, 0.8f));
			}
		}
		if (Biome == 0)
		{
			MeadowHouses();
			if (Layout == LevLayout.Castle)
			{
				Garden();
			}
		}
		else
		{
			BiomeBuildings();
		}
		Stakes();
		Blocks(24);
		Growth();
	}

	private void MeadowHouses()
	{
		for (int i = 0; i < Houses.Length; i++)
		{
			Vector3 vector = HousePlot(i);
			plots.Add(new Vector3(vector.x, vector.z, 8f));
			Real(Houses[i], new Vector3(vector.x, Ground(vector.x, vector.z), vector.z), Turn(Between(0f, 360f)), damaged: true, location: true);
		}
	}

	private void Garden()
	{
		Vector3 farm = Farm;
		plots.Add(new Vector3(farm.x, farm.z, 5.5f));
		float y = Ground(farm.x, farm.z);
		for (int i = 0; i < 3; i++)
		{
			float f = (float)i * 2.094f + 0.4f;
			float x = farm.x + Mathf.Cos(f) * 1.4f;
			float z = farm.z + Mathf.Sin(f) * 1.4f;
			Real("RaspberryBush", new Vector3(x, Ground(x, z), z), Turn(Between(0f, 360f)));
		}
		for (int j = 0; j < 4; j++)
		{
			for (int k = -1; k <= 1; k++)
			{
				Quaternion quaternion = Turn((float)j * 90f);
				Vector3 vector = quaternion * new Vector3((float)k * 2f, 0f, 3.2f);
				float x2 = farm.x + vector.x;
				float z2 = farm.z + vector.z;
				Real("wood_fence", new Vector3(x2, y, z2), quaternion);
			}
		}
	}

	private void BiomeBuildings()
	{
		if (Biome == 1)
		{
			List<Vector3> list = new List<Vector3>();
			for (int i = 0; i < HousePlots.Length; i++)
			{
				list.Add(HousePlot(i));
			}
			int num = 1 + rng.Next(2);
			for (int j = 0; j < num; j++)
			{
				int index = rng.Next(list.Count);
				Vector3 vector = list[index];
				list.RemoveAt(index);
				Building(Pick(Ruins), vector.x, vector.z, Between(0f, 360f), damaged: false, everything: false);
			}
		}
		else if (Biome == 2)
		{
			for (int k = 0; k < 4; k++)
			{
				Vector3 vector2 = HousePlot(k);
				Building("SwampHut" + (k + 1), vector2.x, vector2.z, Between(0f, 360f), damaged: true, everything: false);
			}
			if (Find(18f + Layout.Grow, 56f + Far, 8f, 5f, 1000f, out var x, out var z) || Find(14f + Layout.Grow, 62f + Far, 5f, 3f, 1000f, out x, out z))
			{
				Building("SwampHut5", x, z, Between(0f, 360f), damaged: true, everything: false);
			}
			else
			{
				Host.Log.LogWarning("lev castle: no room for SwampHut5.");
			}
			for (int l = 0; l < 2; l++)
			{
				if (Find(18f + Layout.Grow, 58f + Far, 6f, 5f, 1000f, out x, out z) || Find(14f + Layout.Grow, 62f + Far, 3.5f, 3f, 1000f, out x, out z))
				{
					Building("InfestedTree01", x, z, Between(0f, 360f), damaged: false, everything: true);
				}
				else
				{
					Host.Log.LogWarning("lev castle: no room for a guck tree.");
				}
			}
		}
		else if (Biome == 4)
		{
			PlainsBuildings();
		}
		else if (Biome == 6)
		{
			AshBuildings();
		}
		else if (Variant == 11)
		{
			MistBuildings();
		}
		else if (Biome == 3 && !Mountain)
		{
			for (int m = 0; m < 3; m++)
			{
				Vector3 vector3 = HousePlot(m);
				Building("AbandonedLogCabin0" + (2 + m), vector3.x, vector3.z, Mathf.Atan2(0f - vector3.x, 0f - vector3.z) * 57.29578f, damaged: true, everything: false);
			}
			for (int n = 0; n < 2; n++)
			{
				if (Find(Inner, 68f + Far, 3f, 3f, 1000f, out var x2, out var z2))
				{
					Building("Waymarker0" + (1 + n), x2, z2, Between(0f, 360f), damaged: false, everything: false);
				}
			}
		}
		else if (Biome == 3)
		{
			for (int num2 = 0; num2 < Shape.CabinPads.Count && num2 < 3; num2++)
			{
				Vector3 vector4 = Shape.CabinPads[num2];
				Building("AbandonedLogCabin0" + (2 + num2), vector4.x, vector4.z, Mathf.Atan2(0f - vector4.x, 0f - vector4.z) * 57.29578f, damaged: true, everything: false);
			}
			Vector3 vector5 = Shape.ClimbPoint(0.02f);
			Vector3 vector6 = Shape.ClimbPoint(0.98f);
			Vector2 vector7 = new Vector2(vector5.x, vector5.z).normalized * 3.5f;
			Vector2 vector8 = new Vector2(vector6.x, vector6.z).normalized * -3.5f;
			Building("Waymarker01", vector5.x + vector7.x, vector5.z + vector7.y, Between(0f, 360f), damaged: false, everything: false);
			Building("Waymarker02", vector6.x + vector8.x, vector6.z + vector8.y, Between(0f, 360f), damaged: false, everything: false);
		}
	}

	private void Building(string name, float x, float z, float yaw, bool damaged, bool everything)
	{
		real.Add(new StampPiece
		{
			Prefab = name,
			Position = new Vector3(x, GroundAt(x, z), z),
			Rotation = Turn(yaw),
			Scale = Vector3.one,
			Damaged = damaged,
			Location = true,
			Everything = everything
		});
		plots.Add(new Vector3(x, z, 9f));
		zones.Add(new Vector3(x, z, 11f));
	}

	internal bool InBuildingZone(Vector3 local)
	{
		for (int i = 0; i < HousePlots.Length; i++)
		{
			Vector3 vector = HousePlot(i);
			if (Flat(local.x - vector.x, local.z - vector.z) < 9f)
			{
				return true;
			}
		}
		foreach (Vector3 zone in zones)
		{
			if (Flat(local.x - zone.x, local.z - zone.y) < zone.z)
			{
				return true;
			}
		}
		return false;
	}

	private void Stakes()
	{
		for (int i = 0; i < 7; i++)
		{
			if (Find(17f + Layout.Grow, 45f + Far, 2f, 4f, 1000f, out var x, out var z))
			{
				taken.Add(new Vector3(x, z, 2f));
				int num = 1 + rng.Next(3);
				for (int j = 0; j < num; j++)
				{
					float x2 = x + Between(-1.2f, 1.2f);
					float z2 = z + Between(-1.2f, 1.2f);
					Real("stake_wall", new Vector3(x2, GroundAt(x2, z2) + 0.1f, z2), Quaternion.Euler(Between(5f, 60f), Between(0f, 360f), 0f));
				}
			}
		}
	}

	private void Growth()
	{
		if (Biome == 0)
		{
			Strew(new string[1] { "Oak1" }, 1, 6f);
			Strew(new string[1] { "Beech1" }, 10, 3f);
			Strew(new string[1] { "Beech_small1" }, 20, 1.8f);
			Strew(new string[1] { "Beech_small2" }, 20, 1.8f);
			Strew(new string[2] { "Birch1", "Birch2" }, 4, 2.2f);
			Strew(new string[3] { "Bush01", "Bush02_en", "shrub_2" }, 12, 1f);
			Strew(new string[1] { "stubbe" }, 4, 1.2f);
			Strew(new string[1] { "FirTree_oldLog" }, 3, 3f);
			Strew(new string[1] { "RaspberryBush" }, 2, 1f);
			Strew(new string[1] { "Pickable_Mushroom" }, 5, 0.6f);
			Strew(new string[1] { "Pickable_Dandelion" }, 5, 0.6f);
			Strew(new string[1] { "Pickable_Flint" }, 10, 0.6f, 0f, 1f, 1f, 0.5f, 4.5f);
		}
		else if (Biome == 1)
		{
			Strew(new string[1] { "FirTree" }, 15, 3f);
			Strew(new string[1] { "FirTree_small" }, 25, 1.8f);
			Strew(new string[1] { "Pinetree_01" }, 15, 2.2f);
			Strew(new string[1] { "shrub_2" }, 12, 1f);
			Strew(new string[1] { "stubbe" }, 4, 1.2f);
			Strew(new string[1] { "FirTree_oldLog" }, 3, 3f);
			Strew(new string[1] { "BlueberryBush" }, 5, 1f);
			Strew(new string[1] { "Pickable_Thistle" }, 5, 0.6f);
			Strew(new string[1] { "Pickable_Mushroom" }, 5, 0.6f);
			Strew(new string[1] { "Pickable_SeedCarrot" }, 2, 0.6f);
			RequiredPlant("Pickable_Carrot", 0.8f);
			RequiredPlant("IT_Crop4_Mature", 0.8f);
			RequiredPlant("IT_MugwortSeedPlant_Mature", 0.8f);
			Strew(new string[1] { "MineRock_Tin" }, 8, 1.2f, 0.2f, 1f, 1f, 0.5f, 4.5f);
		}
		else if (Biome == 2)
		{
			Strew(new string[1] { "SwampTree2" }, 6, 4f);
			Strew(new string[1] { "SwampTree1" }, 25, 2.5f);
			Strew(new string[1] { "SwampTree1_Stub" }, 8, 1.2f);
			Strew(new string[1] { "shrub_2" }, 14, 1f);
			Strew(new string[1] { "Pickable_Thistle" }, 5, 0.6f);
			Strew(new string[1] { "Pickable_SeedTurnip" }, 2, 0.6f);
			RequiredPlant("Pickable_Turnip", 0.8f);
			RequiredPlant("IT_MugwortSeedPlant_Mature", 0.8f);
		}
		else if (Biome == 3)
		{
			RequiredPlant("IT_RowanBush1", 3f);
			RequiredPlant("Pickable_Onion", 0.8f);
			RequiredPlant("IT_RowanBush2", 3f);
			for (int i = 0; i < 3; i++)
			{
				RequiredPlant("IT_WildMushroomBlue", 0.6f);
			}
			Strew(new string[1] { "Pinetree_Snow" }, 22, 3f);
			Strew(new string[1] { "Pinetree_Snow_dead" }, 8, 2.4f);
			Strew(new string[1] { "FirTree_small" }, 10, 1.8f);
			Strew(new string[1] { "FirTree_small_dead" }, 5, 1.8f);
			Strew(new string[1] { "shrub_2_heath" }, 8, 1f);
			Strew(new string[1] { "MineRock_Obsidian" }, 6, 1.2f);
		}
		else if (Biome == 4)
		{
			PlainsGrowth();
		}
		else if (Biome == 6)
		{
			AshGrowth();
		}
		else if (Variant == 11)
		{
			MistGrowth();
			return;
		}
		if (Biome != 6)
		{
			Strew(new string[1] { "Pickable_Stone" }, 15, 0.6f, 0f);
		}
		Strew(new string[1] { "Pickable_Branch" }, 20, 0.6f, 0f);
		if (Biome == 3)
		{
			Strew(new string[3] { "rock1_mountain", "rock2_mountain", "rock3_mountain" }, 12, 2f, 0.3f, 0.3f, 0.5f);
		}
		else if (Biome == 6)
		{
			AshRocks();
		}
		else
		{
			Strew(new string[3] { "Rock_4", "Rock_4", "Rock_3" }, 12, 1f, 0.1f, 0.8f, 1.1f);
		}
		if (Biome == 6)
		{
			AshSeaRocks();
			return;
		}
		Strew(new string[1] { "rock4_coast" }, 6, 3f, 0.6f, 0.6f, 1f, -6f, -2f);
	}

	private void YardVessel(Transform holder, StampPiece at)
	{
		GameObject prefab = ZNetScene.instance.GetPrefab((Biome == 6) ? "VikingShip_Ashlands" : at.Prefab);
		if (prefab == null)
		{
			return;
		}
		GameObject gameObject = new GameObject("pirate ship");
		gameObject.SetActive(value: false);
		gameObject.transform.SetParent(holder, worldPositionStays: false);
		GameObject gameObject2 = UnityEngine.Object.Instantiate(prefab, gameObject.transform, worldPositionStays: false);
		gameObject2.transform.localPosition = at.Position + Vector3.up * ((Biome == 6) ? 0.3f : 0f);
		gameObject2.transform.localRotation = at.Rotation;
		gameObject2.transform.localScale = at.Scale;
		List<GameObject> list = new List<GameObject>();
		Transform[] componentsInChildren = gameObject2.GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform in componentsInChildren)
		{
			if (transform != null && (transform.name == "piece_chest" || transform.name == "SurfaceEffects" || transform.name == "interactive" || transform.name == "ControlGui" || transform.name == "ashdamageeffects" || transform.name == "OnboardTrigger" || transform.name == "FloatCollider"))
			{
				list.Add(transform.gameObject);
			}
		}
		foreach (GameObject item in list)
		{
			if (item != null)
			{
				UnityEngine.Object.DestroyImmediate(item);
			}
		}
		for (int j = 0; j < 3; j++)
		{
			MonoBehaviour[] componentsInChildren2 = gameObject2.GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
			foreach (MonoBehaviour monoBehaviour in componentsInChildren2)
			{
				if (!(monoBehaviour == null) && !(monoBehaviour is ZNetView))
				{
					string text = monoBehaviour.GetType().Namespace;
					if ((text == null || !text.StartsWith("MagicaCloth", StringComparison.Ordinal)) && (j != 0 || monoBehaviour is Ship))
					{
						UnityEngine.Object.DestroyImmediate(monoBehaviour);
					}
				}
			}
		}
		ZNetView[] componentsInChildren3 = gameObject2.GetComponentsInChildren<ZNetView>(includeInactive: true);
		for (int i = 0; i < componentsInChildren3.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren3[i]);
		}
		Rigidbody[] componentsInChildren4 = gameObject2.GetComponentsInChildren<Rigidbody>(includeInactive: true);
		for (int i = 0; i < componentsInChildren4.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren4[i]);
		}
		IslandBlueprint.StripShip(gameObject2);
		gameObject2.AddComponent<PirateLook>().IslandYard = true;
		gameObject.SetActive(value: true);
	}

	private void ShoreWrecks(Transform holder)
	{
		System.Random random = new System.Random(Seed * 17 + 3);
		List<Vector2> list = new List<Vector2>();
		for (int i = 0; i < 400; i++)
		{
			if (list.Count >= 4)
			{
				break;
			}
			float num = (float)(60.0 + random.NextDouble() * 240.0) * (MathF.PI / 180f);
			Vector2 vector = new Vector2(Mathf.Sin(num), Mathf.Cos(num));
			float num2;
			for (num2 = 20f + Far; num2 < 85f + Far && Shape.Inland(vector.x * num2, vector.y * num2) > 1f; num2 += 0.5f)
			{
			}
			Vector2 vector2 = vector * num2;
			bool flag = true;
			foreach (Vector2 item in list)
			{
				if ((item - vector2).sqrMagnitude < 676f)
				{
					flag = false;
					break;
				}
			}
			if (!flag || (Layout.TwoIslands && Shape.Inland(vector2.x, vector2.y) < -3f))
			{
				continue;
			}
			string text = Wrecked[random.Next(Wrecked.Length)];
			GameObject gameObject = Scenery.Prop(text, holder, new Vector3(vector2.x, Ground(vector2.x, vector2.y), vector2.y), Turn(num * 57.29578f + 90f + (float)random.NextDouble() * 40f - 20f), Vector3.one);
			list.Add(vector2);
			if (gameObject == null)
			{
				continue;
			}
			if (text.EndsWith("_DN", StringComparison.Ordinal))
			{
				IslandBuilder.StripWinter(gameObject);
			}
			List<GameObject> list2 = new List<GameObject>();
			Transform[] componentsInChildren = gameObject.GetComponentsInChildren<Transform>(includeInactive: true);
			foreach (Transform transform in componentsInChildren)
			{
				if (transform != null && transform != gameObject.transform && transform.name.IndexOf("chest", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					list2.Add(transform.gameObject);
				}
			}
			foreach (GameObject item2 in list2)
			{
				if (item2 != null)
				{
					UnityEngine.Object.DestroyImmediate(item2);
				}
			}
			List<Transform> list3 = new List<Transform>();
			componentsInChildren = gameObject.GetComponentsInChildren<Transform>(includeInactive: false);
			foreach (Transform transform2 in componentsInChildren)
			{
				if (transform2 != gameObject.transform && transform2.name.StartsWith("shipwreck_", StringComparison.OrdinalIgnoreCase) && (transform2.parent == gameObject.transform || !transform2.parent.name.StartsWith("shipwreck_", StringComparison.OrdinalIgnoreCase)))
				{
					list3.Add(transform2);
				}
			}
			if (list3.Count == 0)
			{
				list3.Add(gameObject.transform);
			}
			foreach (Transform item3 in list3)
			{
				Lay(item3);
			}
		}
	}

	private void Lay(Transform part)
	{
		Bounds bounds = default;
		bool flag = false;
		MeshRenderer[] componentsInChildren = part.GetComponentsInChildren<MeshRenderer>(includeInactive: false);
		foreach (MeshRenderer meshRenderer in componentsInChildren)
		{
			if (meshRenderer.enabled)
			{
				if (!flag)
				{
					bounds = meshRenderer.bounds;
					flag = true;
				}
				else
				{
					bounds.Encapsulate(meshRenderer.bounds);
				}
			}
		}
		if (flag)
		{
			Vector3 vector = transform.InverseTransformPoint(bounds.center);
			float num = Mathf.Max(Ground(vector.x, vector.z), -1f);
			part.position += Vector3.up * (transform.position.y + num - 0.35f - bounds.min.y);
		}
	}

	private Vector3 Unkeep(Vector3 local)
	{
		return Turn(0f - Layout.BlueprintYaw) * (local - Vector3.up * TopY) + Layout.BlueprintOrigin;
	}

	private Vector3 Writing(Vector3 blueprint)
	{
		return KeepLocal(blueprint) - Vector3.up * Lift;
	}

	private static Vector3 Level(Vector3 v)
	{
		v.y = 0f;
		return v.normalized;
	}

	private static void Measure(Vector3 p, Vector3 from, Vector3 to, out float along, out float aside)
	{
		Vector3 vector = Level(to - from);
		float num = p.x - from.x;
		float num2 = p.z - from.z;
		along = num * vector.x + num2 * vector.z;
		aside = (0f - num) * vector.z + num2 * vector.x;
	}

	private static bool OnWalk(Vector3 p, float half)
	{
		Measure(p, WalkFrom, WalkTo, out var along, out var aside);
		Vector3 vector = WalkTo - WalkFrom;
		vector.y = 0f;
		if (Mathf.Abs(aside) <= half && along > -2.6f && along < vector.magnitude + 2.6f && p.y > 28.5f)
		{
			return p.y < 39f;
		}
		return false;
	}

	private static float DeckDrop(Vector3 p)
	{
		Measure(p, WalkFrom, WalkTo, out var along, out var _);
		return 31.346f + 0.1058f * along - 23f;
	}

	private static bool Leans(StampPiece p, Vector3 foot, Vector3 toward)
	{
		if (!p.Prefab.StartsWith("ashwood", StringComparison.Ordinal) && p.Prefab != "stone_floor_2x2")
		{
			return false;
		}
		Measure(p.Position, foot, toward, out var along, out var aside);
		float num = p.Position.y - foot.y;
		if (Mathf.Abs(aside) < 1.6f && along > -7f && along < 17.5f && num > 1.5f && (!(along > 14.5f) || !(num < 5.6f)))
		{
			if (Mathf.Abs(along) < 0.7f && Mathf.Abs(aside) < 0.35f)
			{
				return !(num < 4.7f);
			}
			return true;
		}
		return false;
	}

	private bool OnCranes(Vector3 local)
	{
		Vector3 p = Unkeep(local);
		if (OnWalk(p, 3.2f))
		{
			return true;
		}
		foreach (KeyValuePair<Vector3, Vector3> craneLine in CraneLines)
		{
			Measure(p, craneLine.Key, craneLine.Value, out var along, out var aside);
			if (along > -9f && along < 20f && Mathf.Abs(aside) < 3f && p.y > craneLine.Key.y - 1f)
			{
				return true;
			}
		}
		return false;
	}

	private void MakeFort()
	{
		Transform transform = new GameObject("mechanisms").transform;
		transform.SetParent(base.transform, worldPositionStays: false);
		Vector3 vector = Level(WalkTo - WalkFrom);
		Vector3 vector2 = new Vector3(0f - vector.z, 0f, vector.x);
		Vector3 vector3 = Vector3.zero;
		bool flag = false;
		Vector2[] leverPlaces = LeverPlaces;
		for (int i = 0; i < leverPlaces.Length; i++)
		{
			Vector2 vector4 = leverPlaces[i];
			Vector3 vector5 = KeepLocal(WalkFrom + vector * vector4.x + vector2 * vector4.y + Vector3.up * 22.2f);
			Vector3 vector6 = FloorUnder(vector5 + Vector3.up * 1.2f);
			if (!(vector6 == vector5 + Vector3.up * 1.2f) && !(Mathf.Abs(vector6.y - vector5.y) > 0.7f) && Free(vector6, 0.4f))
			{
				vector3 = vector6;
				flag = true;
				break;
			}
		}
		if (!flag)
		{
			vector3 = KeepLocal(WalkFrom + vector * LeverPlaces[0].x + vector2 * LeverPlaces[0].y + Vector3.up * 22.2f);
			Host.Log.LogWarning("lev castle: no free floor found for the walkway's lever, it stands where first meant.");
		}
		Vector3 outward = Turn(Layout.BlueprintYaw) * -vector2;
		Lever.Make(transform, "floor", vector3, outward, null, "lev" + 6, "Lever", () => (PulledAt(6) == 0L) ? "Pull" : "", (Humanoid user) =>
		{
			if (PulledAt(6) != 0L)
			{
				return false;
			}
			View.InvokeRPC("it_lev_lever", 6);
			return true;
		}).Drive = () => (PulledAt(6) == 0L) ? 0f : 1f;
		LevMoving levMoving = transform.gameObject.AddComponent<LevMoving>();
		levMoving.Steady = true;
		LevChains levChains = transform.gameObject.AddComponent<LevChains>();
		levChains.Init(this, 6, 8f);
		Places3[] array = new Places3[2];
		Vector3[] array2 = new Vector3[2] { WalkFrom, WalkTo };
		new List<int>();
		for (int num = 0; num < 2; num++)
		{
			Vector3 vector7 = WalkFeet[num];
			Vector3 vector8 = array2[num];
			float num2 = float.MaxValue;
			float num3 = float.MinValue;
			foreach (StampPiece fortPiece in FortPieces)
			{
				if (!(fortPiece.Prefab != "woodiron_pole") && !(Flat(fortPiece.Position.x - vector8.x, fortPiece.Position.z - vector8.z) > 0.6f))
				{
					num2 = Mathf.Min(num2, fortPiece.Position.y - 1f);
					num3 = Mathf.Max(num3, fortPiece.Position.y + 1f);
				}
			}
			if (num2 > num3)
			{
				Host.Log.LogWarning("lev castle: walkway crane " + (num + 1) + " has no chain in the blueprint.");
				continue;
			}
			Vector3 vector9 = vector7 + Vector3.up * 2.13f;
			Vector3 blueprintPoint = new Vector3(vector8.x, num3, vector8.z);
			Vector3 b = new Vector3(vector8.x, num2, vector8.z) - Vector3.up * DeckDrop(vector8);
			Vector3 vector10 = Level(vector8 - vector7);
			float num4 = Flat(blueprintPoint.x - vector9.x, blueprintPoint.z - vector9.z);
			float num5 = blueprintPoint.y - vector9.y;
			float num6 = Mathf.Sqrt(num4 * num4 + num5 * num5);
			float num7 = Mathf.Atan2(num5, num4);
			float num8 = num7;
			float num9 = num3 - num2;
			while (num8 > num7 - 1.2f && Vector3.Distance(vector9 + vector10 * (num6 * Mathf.Cos(num8)) + Vector3.up * (num6 * Mathf.Sin(num8)), b) > num9)
			{
				num8 -= 0.001f;
			}
			Vector3 vector11 = Turn(Layout.BlueprintYaw) * vector10;
			Quaternion lean = Quaternion.FromToRotation(vector11 * Mathf.Cos(num7) + Vector3.up * Mathf.Sin(num7), vector11 * Mathf.Cos(num8) + Vector3.up * Mathf.Sin(num8));
			Places3 set = (array[num] = new Places3());
			foreach (StampPiece fortPiece2 in FortPieces)
			{
				if (Leans(fortPiece2, vector7, vector8))
				{
					set.Add(Writing(fortPiece2.Position));
				}
			}
			Vector3 middle = Writing(vector9);
			levMoving.Part(this, 6, Writing(vector9), middle, 8f, silent: true, (string name, Vector3 p) => set.Has(p), (Vector3 p, float s) =>
			{
				Quaternion quaternion = Quaternion.Slerp(Quaternion.identity, lean, s);
				return new KeyValuePair<Vector3, Quaternion>(middle + quaternion * (p - middle), quaternion);
			});
			levChains.Hang(KeepLocal(blueprintPoint), KeepLocal(new Vector3(vector8.x, num2, vector8.z)), KeepLocal(vector9), lean, DeckDrop(vector8));
			Host.Log.LogInfo("lev castle: walkway crane " + (num + 1) + ": " + set.Count + " piece(s) lean from " + (num7 * 57.29578f).ToString("0") + " to " + (num8 * 57.29578f).ToString("0") + " degrees, its chain " + num9.ToString("0.0") + " m, the walkway comes down " + DeckDrop(vector8).ToString("0.0") + " m there.");
		}
		Places3 walk = new Places3();
		foreach (StampPiece fortPiece3 in FortPieces)
		{
			if (fortPiece3.Prefab != "woodiron_pole" && OnWalk(fortPiece3.Position, 3f) && !Leans(fortPiece3, WalkFeet[0], WalkFrom) && !Leans(fortPiece3, WalkFeet[1], WalkTo))
			{
				walk.Add(Writing(fortPiece3.Position));
			}
		}
		Vector3 vector12 = Turn(Layout.BlueprintYaw) * vector;
		Quaternion level = Quaternion.FromToRotation((vector12 + Vector3.up * 0.1058f).normalized, vector12);
		Vector3 blueprint = (WalkFrom + WalkTo) * 0.5f + Vector3.up * 23f;
		levMoving.Part(this, 6, Writing(Unkeep(vector3)), Writing(blueprint), 8f, silent: false, (string name, Vector3 p) => walk.Has(p), (Vector3 p, float s) => new KeyValuePair<Vector3, Quaternion>(p + Vector3.down * (DeckDrop(Unkeep(p + Vector3.up * Lift)) * s), Quaternion.Slerp(Quaternion.identity, level, s)));
		int num10 = HangChains(levChains);
		if (FortBasket)
		{
			MakeBasket(transform);
		}
		Host.Log.LogInfo("lev castle: the walkway's lever at " + vector3.ToString("0.0") + ", the walkway " + walk.Count + " piece(s), " + num10 + " more chain(s) where the poles hung.");
	}

	private int HangChains(LevChains chains)
	{
		bool basket = FortBasket;
		List<StampPiece> list = FortPieces.FindAll((StampPiece p) => p.Prefab == "woodiron_pole" && Flat(p.Position.x - WalkFrom.x, p.Position.z - WalkFrom.z) > 0.6f && Flat(p.Position.x - WalkTo.x, p.Position.z - WalkTo.z) > 0.6f && (!basket || !(Flat(p.Position.x - BasketChain.x, p.Position.z - BasketChain.z) < 0.6f)));
		list.Sort((StampPiece a, StampPiece b) => a.Position.y.CompareTo(b.Position.y));
		bool[] array = new bool[list.Count];
		int num = 0;
		for (int num2 = 0; num2 < list.Count; num2++)
		{
			if (array[num2])
			{
				continue;
			}
			array[num2] = true;
			Vector3 blueprintPoint = list[num2].Position - list[num2].Rotation * Vector3.up;
			StampPiece stampPiece = list[num2];
			for (int num3 = num2 + 1; num3 < list.Count; num3++)
			{
				if (!array[num3] && !(list[num3].Position.y - stampPiece.Position.y > 2.4f) && !(Flat(list[num3].Position.x - stampPiece.Position.x, list[num3].Position.z - stampPiece.Position.z) > 0.5f))
				{
					array[num3] = true;
					stampPiece = list[num3];
				}
			}
			Vector3 blueprintPoint2 = stampPiece.Position + stampPiece.Rotation * Vector3.up;
			chains.Fixed(KeepLocal(blueprintPoint), KeepLocal(blueprintPoint2));
			num++;
		}
		return num;
	}

	private void TowerWatch(ZDO zdo)
	{
		if (!FortCranes)
		{
			return;
		}
		List<ZDO> list = null;
		for (int i = 0; i < OuterTowers.Length; i++)
		{
			if (zdo.GetInt(K("tw" + i)) != 0)
			{
				continue;
			}
			Vector3 middle = KeepLocal(OuterTowers[i]);
			if (list == null)
			{
				list = Mine();
			}
			int num = 0;
			bool flag = true;
			foreach (ZDO item in list)
			{
				Vector3 vector = transform.InverseTransformPoint(item.GetPosition());
				if (!(Flat(vector.x - middle.x, vector.z - middle.z) > 8f))
				{
					if (ZNetScene.instance.FindInstance(item) == null)
					{
						flag = false;
						break;
					}
					num++;
				}
			}
			if (!flag || num < 20)
			{
				continue;
			}
			if (!TowerPost(middle, out var post))
			{
				Host.Log.LogWarning("lev castle: no place for a ranged pirate on outer tower " + (i + 1) + ".");
				zdo.Set(K("tw" + i), 1);
				continue;
			}
			int num2 = zdo.GetInt(K("mn"));
			if (num2 >= 39)
			{
				break;
			}
			GameObject prefab = ZNetScene.instance.GetPrefab(SeaCorsairs.Pick(Tier, CorsairRole.Archer));
			GameObject gameObject = ((prefab != null) ? UnityEngine.Object.Instantiate(prefab, transform.TransformPoint(post), transform.rotation * Turn(Mathf.Atan2(0f - post.x, 0f - post.z) * 57.29578f)) : null);
			ZNetView zNetView = ((gameObject != null) ? gameObject.GetComponent<ZNetView>() : null);
			if (zNetView == null || zNetView.GetZDO() == null)
			{
				Host.Log.LogWarning("lev castle: the pirate of outer tower " + (i + 1) + " was not made.");
				continue;
			}
			BaseAI component = gameObject.GetComponent<BaseAI>();
			if (component != null)
			{
				component.SetPatrolPoint();
			}
			zdo.Set(K("m" + num2), zNetView.GetZDO().m_uid);
			zdo.Set(K("p" + num2), transform.TransformPoint(post));
			zdo.Set(K("mn"), num2 + 1);
			zdo.Set(K("tw" + i), 1);
			Host.Log.LogInfo("lev castle: a ranged pirate on outer tower " + (i + 1) + " at " + post.ToString("0.0") + " (" + (num2 + 1) + " pirate(s) now).");
		}
	}

	private bool TowerPost(Vector3 middle, out Vector3 post)
	{
		post = Vector3.zero;
		Dictionary<Vector2Int, float> dictionary = new Dictionary<Vector2Int, float>();
		for (int i = -12; i <= 12; i++)
		{
			for (int j = -12; j <= 12; j++)
			{
				RaycastHit[] array = Physics.RaycastAll(transform.TransformPoint(middle + new Vector3((float)i * 0.5f, 2.5f, (float)j * 0.5f)), Vector3.down, 4f, Stands, QueryTriggerInteraction.Ignore);
				for (int k = 0; k < array.Length; k++)
				{
					RaycastHit raycastHit = array[k];
					ZNetView componentInParent = raycastHit.collider.GetComponentInParent<ZNetView>();
					if (raycastHit.normal.y < 0.9f || componentInParent == null || Utils.GetPrefabName(componentInParent.gameObject).IndexOf("floor", StringComparison.OrdinalIgnoreCase) < 0)
					{
						continue;
					}
					float y = transform.InverseTransformPoint(raycastHit.point).y;
					if (!(Mathf.Abs(y - middle.y) > 1.2f))
					{
						Vector2Int key = new Vector2Int(i, j);
						if (!dictionary.TryGetValue(key, out var value) || y > value)
						{
							dictionary[key] = y;
						}
					}
				}
			}
		}
		float num = float.MinValue;
		foreach (KeyValuePair<Vector2Int, float> item in dictionary)
		{
			int num2 = 0;
			Vector2Int[] array2 = new Vector2Int[4]
			{
				Vector2Int.up,
				Vector2Int.down,
				Vector2Int.left,
				Vector2Int.right
			};
			foreach (Vector2Int vector2Int in array2)
			{
				if (dictionary.TryGetValue(item.Key + vector2Int, out var value2) && Mathf.Abs(value2 - item.Value) < 0.3f)
				{
					num2++;
				}
			}
			Vector3 vector = new Vector3(middle.x + (float)item.Key.x * 0.5f, item.Value, middle.z + (float)item.Key.y * 0.5f);
			if (!(Flat(vector.x - middle.x, vector.z - middle.z) > 3f) && num2 >= 3 && !OnCranes(vector) && Free(vector, 0.35f))
			{
				Vector3 vector2 = -new Vector3(vector.x, 0f, vector.z).normalized;
				float num3 = ((!Physics.Raycast(transform.TransformPoint(vector + Vector3.up * 1.6f), transform.TransformDirection((vector2 + Vector3.down * 0.3f).normalized), 5f, Stands, QueryTriggerInteraction.Ignore)) ? 20f : 0f) - Flat(vector.x, vector.z);
				if (num3 > num)
				{
					num = num3;
					post = vector + Vector3.up * 0.3f;
				}
			}
		}
		return num > float.MinValue;
	}

	private static Dictionary<string, Part[]> MakeGrausten()
	{
		Dictionary<string, Part[]> dictionary = new Dictionary<string, Part[]>();
		dictionary.Add("stone_wall_1x1", One("Piece_grausten_pillarbeam_medium"));
		dictionary.Add("stone_wall_2x1", new Part[2]
		{
			P("Piece_grausten_pillarbeam_medium", -0.5f),
			P("Piece_grausten_pillarbeam_medium", 0.5f)
		});
		dictionary.Add("stone_wall_4x2", new Part[8]
		{
			P("Piece_grausten_pillarbeam_medium", -1.5f, -0.5f),
			P("Piece_grausten_pillarbeam_medium", -0.5f, -0.5f),
			P("Piece_grausten_pillarbeam_medium", 0.5f, -0.5f),
			P("Piece_grausten_pillarbeam_medium", 1.5f, -0.5f),
			P("Piece_grausten_pillarbeam_medium", -1.5f, 0.5f),
			P("Piece_grausten_pillarbeam_medium", -0.5f, 0.5f),
			P("Piece_grausten_pillarbeam_medium", 0.5f, 0.5f),
			P("Piece_grausten_pillarbeam_medium", 1.5f, 0.5f)
		});
		dictionary.Add("stone_arch", new Part[3]
		{
			P("Piece_grausten_wall_arch", 0f, -1.54f, -0.33f),
			P("Piece_grausten_wall_arch", 0f, -1.54f),
			P("Piece_grausten_wall_arch", 0f, -1.54f, 0.33f)
		});
		dictionary.Add("stone_floor_2x2", new Part[2]
		{
			P("Piece_grausten_floor_2x2", 0f, -0.25f),
			P("Piece_grausten_floor_2x2", 0f, 0.25f)
		});
		dictionary.Add("stone_floor", new Part[2]
		{
			P("Piece_grausten_floor_4x4", 0f, -0.25f),
			P("Piece_grausten_floor_4x4", 0f, 0.25f)
		});
		dictionary.Add("stone_pillar", new Part[2]
		{
			P("Piece_grausten_pillarbase_medium", 0f, -1f),
			P("Piece_grausten_pillarbase_medium")
		});
		dictionary.Add("stone_stair", One("piece_grausten_stonestair"));
		dictionary.Add("wood_beam", One("Piece_flametal_beam"));
		dictionary.Add("woodiron_beam", One("Piece_flametal_beam"));
		dictionary.Add("wood_wall_log", One("Piece_flametal_beam"));
		dictionary.Add("wood_wall_log_4x0.5", new Part[2]
		{
			P("Piece_flametal_beam", -1f),
			P("Piece_flametal_beam", 1f)
		});
		dictionary.Add("wood_pole2", One("Piece_flametal_pillar", 0f, -1f));
		dictionary.Add("woodiron_pole", One("Piece_flametal_pillar", 0f, -1f));
		dictionary.Add("darkwood_pole", One("Piece_flametal_pillar", 0f, -1f));
		dictionary.Add("darkwood_pole4", new Part[2]
		{
			P("Piece_flametal_pillar", 0f, -2f),
			P("Piece_flametal_pillar")
		});
		dictionary.Add("wood_pole_log_4", new Part[2]
		{
			P("Piece_flametal_pillar", 0f, -2f),
			P("Piece_flametal_pillar")
		});
		dictionary.Add("wood_beam_26", new Part[2]
		{
			P("Piece_flametal_beam", -0.106f, 0.447f, 0f, 0f, 26.57f),
			P("Piece_flametal_beam", 0.106f, 0.553f, 0f, 0f, 26.57f)
		});
		dictionary.Add("wood_log_26", new Part[2]
		{
			P("Piece_flametal_beam", -0.106f, 0.447f, 0f, 0f, 26.57f),
			P("Piece_flametal_beam", 0.106f, 0.553f, 0f, 0f, 26.57f)
		});
		dictionary.Add("wood_beam_45", new Part[2]
		{
			P("Piece_flametal_beam", -0.293f, -0.293f, 0f, 0f, 45f),
			P("Piece_flametal_beam", 0.293f, 0.293f, 0f, 0f, 45f)
		});
		dictionary.Add("wood_log_45", new Part[2]
		{
			P("Piece_flametal_beam", -0.293f, -0.293f, 0f, 0f, 45f),
			P("Piece_flametal_beam", 0.293f, 0.293f, 0f, 0f, 45f)
		});
		dictionary.Add("wood_roof", One("piece_grausten_roof_45", 0f, 0.27f, -0.2f));
		dictionary.Add("wood_roof_45", One("piece_grausten_roof_45", 0f, 0.22f));
		dictionary.Add("wood_gate", One("flametal_gate", -0.45f, -1.02f));
		dictionary.Add("wood_door", new Part[4]
		{
			P("flametal_gate", 0.02f, -1.01f),
			P("Piece_flametal_pillar", -0.75f, -1.01f),
			P("Piece_flametal_pillar", -0.75f, 0.99f),
			P("Piece_flametal_pillar", -0.75f, 2.49f)
		});
		return With(dictionary, AshWalls, AshGround);
	}

	private static Part P(string prefab, float x = 0f, float y = 0f, float z = 0f, float yaw = 0f, float roll = 0f)
	{
		return new Part
		{
			Prefab = prefab,
			At = new Vector3(x, y, z),
			Turn = Quaternion.Euler(0f, yaw, roll)
		};
	}

	private static Part[] One(string prefab, float x = 0f, float y = 0f, float z = 0f, float yaw = 0f, float roll = 0f)
	{
		return new Part[1] { P(prefab, x, y, z, yaw, roll) };
	}

	private static Dictionary<string, Part[]> With(Dictionary<string, Part[]> table, params Dictionary<string, Part[]>[] more)
	{
		Dictionary<string, Part[]> dictionary = new Dictionary<string, Part[]>(table);
		for (int i = 0; i < more.Length; i++)
		{
			foreach (KeyValuePair<string, Part[]> item in more[i])
			{
				dictionary[item.Key] = item.Value;
			}
		}
		return dictionary;
	}

	private static Dictionary<string, Part[]> Table(int variant)
	{
		Dictionary<string, Part[]> marble;
		switch (variant)
		{
		default:
			return null;
		case 22:
			marble = grausten;
			if (marble == null)
			{
				return grausten = MakeGrausten();
			}
			break;
		case 11:
			marble = Marble;
			break;
		}
		return marble;
	}

	private void Restyle()
	{
		Dictionary<string, Part[]> dictionary = Table(Variant);
		if (dictionary == null)
		{
			return;
		}
		if (Layout == LevLayout.Castle)
		{
			Rebuild();
		}
		List<StampPiece> list = new List<StampPiece>(real.Count);
		HashSet<string> hashSet = new HashSet<string>();
		foreach (StampPiece item2 in real)
		{
			if (item2.Location || !dictionary.TryGetValue(item2.Prefab, out var value))
			{
				list.Add(item2);
				continue;
			}
			bool flag = true;
			Part[] array = value;
			for (int i = 0; i < array.Length; i++)
			{
				Part part = array[i];
				if (ZNetScene.instance.GetPrefab(part.Prefab) == null)
				{
					hashSet.Add(part.Prefab);
					flag = false;
				}
			}
			if (!flag)
			{
				list.Add(item2);
				continue;
			}
			array = value;
			for (int i = 0; i < array.Length; i++)
			{
				Part part2 = array[i];
				StampPiece item = item2;
				item.Prefab = part2.Prefab;
				item.Position = item2.Position + item2.Rotation * part2.At;
				item.Rotation = item2.Rotation * part2.Turn;
				item.Scale = Vector3.one;
				list.Add(item);
			}
		}
		real.Clear();
		real.AddRange(list);
		if (hashSet.Count > 0)
		{
			Host.Log.LogWarning("lev castle: " + ((Variant == 11) ? "island1_mist" : "island1_ash") + ": the game has no " + string.Join(", ", hashSet) + ": the old pieces stay.");
		}
	}

	private void MistBuildings()
	{
		Excavation(new Vector2(-31f - Far, -12f), 22f);
		Vector3[] array = new Vector3[3]
		{
			HousePlot(1),
			HousePlot(3),
			new Vector3(0f, 0f, -34f - Far)
		};
		for (int i = 0; i < array.Length; i++)
		{
			Vector3 vector = array[i];
			Building("Mistlands_RoadPost1", vector.x, vector.z, Mathf.Atan2(0f - vector.x, 0f - vector.z) * 57.29578f, damaged: false, everything: true);
		}
	}

	private void MistGrowth()
	{
		Strew(new string[1] { "giant_ribs" }, 1, 8f);
		Strew(new string[1] { "giant_skull" }, 1, 7f);
		Strew(new string[1] { "giant_sword1" }, 1, 5f);
		Strew(new string[1] { "giant_helmet1" }, 1, 5f);
		Strew(new string[3] { "YggaShoot1", "YggaShoot2", "YggaShoot3" }, 9, 3f);
		Strew(new string[1] { "YggaShoot_small1" }, 12, 1.1f);
		Strew(new string[1] { "rock_mistlands1" }, 6, 3f, 0.3f, 0.5f, 0.75f);
		Strew(new string[1] { "rock_mistlands2" }, 6, 1.4f, 0.1f, 1f, 1.4f);
		Strew(new string[1] { "Pickable_Mushroom_Magecap" }, 6, 0.7f, 0f);
		Strew(new string[1] { "Pickable_Mushroom_JotunPuffs" }, 6, 0.7f, 0f);
	}

	private Vector3 KeepLocal(Vector3 blueprintPoint)
	{
		return Turn(Layout.BlueprintYaw) * (blueprintPoint - Layout.BlueprintOrigin) + Vector3.up * TopY;
	}

	private void MistPlan()
	{
		if (Template == null)
		{
			foreach (StampPiece item in IslandBlueprint.Load(Layout.Blueprint))
			{
				if (!Holds(item.Prefab) && !ProtrudingRug(item.Prefab, item.Position, item.Rotation, item.Scale))
				{
					StampPiece piece = item;
					piece.Position = KeepLocal(item.Position);
					piece.Rotation = Turn(Layout.BlueprintYaw) * item.Rotation;
					Age(ref piece, rng);
					real.Add(piece);
				}
			}
			if (Layout == LevLayout.Mistvale)
			{
				MistvaleWalls();
			}
			MistCoast();
			Excavation();
			RequiredPlant(Pick(new string[4] { "giant_sword1", "giant_sword1_destruction", "giant_sword2", "giant_sword2_destruction" }), 6f);
			RequiredPlant(Pick(new string[4] { "giant_helmet1", "giant_helmet1_destruction", "giant_helmet2", "giant_helmet2_destruction" }), 6f);
			for (int i = 0; i < 6; i++)
			{
				RequiredPlant("Pickable_Mushroom_Magecap", 0.7f);
				RequiredPlant("Pickable_Mushroom_JotunPuffs", 0.7f);
			}
			RequiredPlant(Pick(new string[2] { "giant_skull", "giant_skull_frac" }), 9f);
			RequiredPlant(Pick(new string[2] { "giant_ribs", "giant_ribs_frac" }), 9f);
			Strew(new string[3] { "YggaShoot1", "YggaShoot2", "YggaShoot3" }, 9, 3f);
			Strew(new string[1] { "YggaShoot_small1" }, 12, 1.1f);
			Blocks(24);
		}
		else
		{
			foreach (StampPiece piece3 in Template.Pieces)
			{
				StampPiece piece2 = piece3;
				Vector3 point = Quaternion.Inverse(Turn(Layout.BlueprintYaw)) * (piece2.Position - Vector3.up * TopY) + Layout.BlueprintOrigin;
				if (!ProtrudingRug(piece2.Prefab, point, Quaternion.Inverse(Turn(Layout.BlueprintYaw)) * piece2.Rotation, piece2.Scale) && (!(piece2.Prefab == "dvergrprops_crate_long") || !InSavedHarbour(piece2.Position)))
				{
					if (Layout.InBuilding(piece2.Position))
					{
						Age(ref piece2, rng);
					}
					real.Add(piece2);
				}
			}
		}
		if (MistvaleRoute)
		{
			PlanMistvaleRoute();
		}
		Finish();
	}

	private bool ProtrudingRug(string id, Vector3 point, Quaternion turn, Vector3 scale)
	{
		if (Layout != LevLayout.Mistvale || id != "jute_carpet" || point.x > 4f)
		{
			return false;
		}
		GameObject prefab = ZNetScene.instance.GetPrefab(id);
		if (prefab == null)
		{
			return false;
		}
		Rect rect = Footprint(new StampPiece
		{
			Position = point,
			Rotation = turn,
			Scale = scale
		}, MeshBounds(prefab));
		if (rect.xMin < 0f && rect.yMax > 10f)
		{
			return rect.yMin < 22.5f;
		}
		return false;
	}

	private void MistvaleWalls()
	{
		for (int i = 3; i <= 38; i++)
		{
			for (int j = 6; j <= 13; j++)
			{
				float num = (float)j * 22.5f;
				if ((i >= 7 || (j != 8 && j != 9)) && ((j != 8 && j != 12) || i < 9 || i % 6 != 2))
				{
					Vector3 at = new Vector3(4.37f + 4.53f * Mathf.Cos(num * (MathF.PI / 180f)), i, 5.89f + 4.53f * Mathf.Sin(num * (MathF.PI / 180f)));
					MistvaleStone(at, 90f - num);
				}
			}
		}
		for (int k = 3; k <= 22; k++)
		{
			for (int l = 0; l < 6; l++)
			{
				if ((l != 2 || k < 4 || k > 6) && ((l != 1 && l != 4) || (k != 13 && k != 19)))
				{
					MistvaleStone(new Vector3(0f, k, 11f + (float)l * 2f), 90f);
				}
			}
		}
	}

	private void MistvaleStone(Vector3 at, float yaw)
	{
		StampPiece wall = new StampPiece
		{
			Prefab = "stone_wall_2x1",
			Position = KeepLocal(at),
			Rotation = Turn(Layout.BlueprintYaw + yaw),
			Scale = Vector3.one
		};
		if (!real.Exists((StampPiece p) => p.Prefab.StartsWith("stone_wall_", StringComparison.Ordinal) && (p.Position - wall.Position).sqrMagnitude < 0.36f))
		{
			Age(ref wall, rng);
			real.Add(wall);
		}
	}

	private LevGrid RoomGrid(int i)
	{
		Vector3 blueprintPoint = ((Layout == LevLayout.Shadow) ? new Vector3(11.3f, ShadowFloors[i], 11.7f) : MistvaleRooms[i]);
		return LevGrid.High(transform, KeepLocal(blueprintPoint), 5f, requireFloor: true);
	}

	private bool PlaceMistGarrison(Vector3 chest, Vector3 keeper)
	{
		men.Clear();
		bool flag = Layout == LevLayout.Shadow;
		int num = (flag ? ShadowFloors.Length : MistvaleRooms.Length);
		for (int i = 0; i < num; i++)
		{
			int num2 = ((!flag && i >= 6) ? 1 : 2);
			List<Vector3> list = RoomGrid(i).Spread(num2, 2.5f, (Vector3 p) => Free(p, 0.5f) && (p - chest).sqrMagnitude >= 4f && (p - keeper).sqrMagnitude >= 4f && !men.Exists((Man m) => (m.Local - p).sqrMagnitude < 2.25f));
			if (list.Count < num2)
			{
				return false;
			}
			for (int num3 = 0; num3 < num2; num3++)
			{
				men.Add(new Man
				{
					Room = i + 1,
					Local = list[num3],
					Role = ((num3 != 0) ? CorsairRole.Axeman : CorsairRole.Raider),
					Yaw = Between(0f, 360f)
				});
			}
		}
		int num4 = (flag ? 10 : 5);
		List<Vector3> list2 = RaisedPosts(num4, chest, (Vector3 p) => Free(p, 0.5f) && !men.Exists((Man m) => (p - m.Local).sqrMagnitude < 2.25f));
		if (list2.Count < num4)
		{
			return false;
		}
		foreach (Vector3 item in list2)
		{
			men.Add(new Man
			{
				Local = item,
				Post = true,
				Role = CorsairRole.Archer,
				Yaw = Mathf.Atan2(item.x, item.z) * 57.29578f
			});
		}
		List<Vector3> list3 = LevGrid.Outside(transform, Shape, Layout).Spread(10, 14f, (Vector3 p) => Free(p, 0.5f));
		if (list3.Count < 10)
		{
			return false;
		}
		CorsairRole[] array = new CorsairRole[5]
		{
			CorsairRole.Raider,
			CorsairRole.Raider,
			CorsairRole.Axeman,
			CorsairRole.Brute,
			CorsairRole.Archer
		};
		for (int num5 = 0; num5 < list3.Count; num5++)
		{
			men.Add(new Man
			{
				Local = list3[num5],
				Roam = true,
				Role = array[num5 % array.Length],
				Yaw = Between(0f, 360f)
			});
		}
		return true;
	}

	private void Excavation()
	{
		Excavation(LevCastleShape.DigSite, 16f);
	}

	private void Excavation(Vector2 site, float plot)
	{
		string name = "Mistlands_Excavation" + rng.Next(1, 4);
		ZoneSystem.ZoneLocation zoneLocation = ZoneSystem.instance.m_locations.Find((ZoneSystem.ZoneLocation l) => l.m_name == name);
		if (zoneLocation == null)
		{
			throw new InvalidOperationException("Missing " + name);
		}
		zoneLocation.m_prefab.Load();
		try
		{
			Transform transform = zoneLocation.m_prefab.Asset.transform.Find("fort (1)");
			Transform transform2 = transform.Find("excavation");
			Transform parent = transform.Find("wall");
			Vector3 vector = new Vector3(site.x, GroundAt(site.x, site.y), site.y);
			ZNetView[] componentsInChildren = transform.GetComponentsInChildren<ZNetView>(includeInactive: true);
			foreach (ZNetView obj in componentsInChildren)
			{
				Transform transform3 = obj.transform;
				string text = obj.name.Split(' ', '(')[0];
				if (transform3.IsChildOf(transform2))
				{
					if (!text.StartsWith("blackmarble_", StringComparison.Ordinal) && !text.StartsWith("dvergrprops_wood_", StringComparison.Ordinal) && text != "dvergrtown_wood_crane" && text != "dverger_demister" && text != "dverger_demister_broken")
					{
						continue;
					}
				}
				else
				{
					if (!transform3.IsChildOf(parent))
					{
						continue;
					}
					if (text == "dvergrprops_wood_stakewall")
					{
						text = "piece_dvergr_stake_wall";
					}
					else if (text != "dvergrprops_wood_wall")
					{
						continue;
					}
				}
				Vector3 vector2 = transform2.InverseTransformPoint(transform3.position);
				if (!(Mathf.Abs(vector2.x) > 13f) && !(Mathf.Abs(vector2.z) > 21f))
				{
					Real(text, vector + vector2, Quaternion.Inverse(transform2.rotation) * transform3.rotation);
				}
			}
			float[] array = new float[3] { -4f, 0f, 4f };
			foreach (float x in array)
			{
				Real("piece_dvergr_stake_wall", vector + new Vector3(x, 0f, 9f), Turn(180f));
				Real("piece_dvergr_sharpstakes", vector + new Vector3(x, 0f, 11f), Turn(180f));
			}
			plots.Add(new Vector3(site.x, site.y, plot));
		}
		finally
		{
			zoneLocation.m_prefab.Release();
		}
	}

	private static Bounds MeshBounds(GameObject prefab)
	{
		Bounds result = default;
		bool flag = false;
		Matrix4x4 worldToLocalMatrix = prefab.transform.worldToLocalMatrix;
		MeshFilter[] componentsInChildren = prefab.GetComponentsInChildren<MeshFilter>(includeInactive: true);
		foreach (MeshFilter meshFilter in componentsInChildren)
		{
			if (meshFilter.sharedMesh == null)
			{
				continue;
			}
			Bounds bounds = meshFilter.sharedMesh.bounds;
			Matrix4x4 matrix4x = worldToLocalMatrix * meshFilter.transform.localToWorldMatrix;
			foreach (Vector3 item in Corners(bounds))
			{
				Vector3 vector = matrix4x.MultiplyPoint3x4(item);
				if (!flag)
				{
					result = new Bounds(vector, Vector3.zero);
					flag = true;
				}
				else
				{
					result.Encapsulate(vector);
				}
			}
		}
		return result;
	}

	private static IEnumerable<Vector3> Corners(Bounds box)
	{
		Vector3 a = box.min;
		Vector3 b = box.max;
		for (int i = 0; i < 8; i++)
		{
			yield return new Vector3(((i & 1) == 0) ? a.x : b.x, ((i & 2) == 0) ? a.y : b.y, ((i & 4) == 0) ? a.z : b.z);
		}
	}

	private static Rect Footprint(StampPiece piece, Bounds box)
	{
		Vector3 s = ((piece.Scale == Vector3.zero) ? Vector3.one : piece.Scale);
		Matrix4x4 matrix4x = Matrix4x4.TRS(piece.Position, piece.Rotation, s);
		Vector2 lhs = new Vector2(float.MaxValue, float.MaxValue);
		Vector2 lhs2 = new Vector2(float.MinValue, float.MinValue);
		foreach (Vector3 item in Corners(box))
		{
			Vector3 vector = matrix4x.MultiplyPoint3x4(item);
			Vector2 rhs = new Vector2(vector.x, vector.z);
			lhs = Vector2.Min(lhs, rhs);
			lhs2 = Vector2.Max(lhs2, rhs);
		}
		return Rect.MinMaxRect(lhs.x - 0.4f, lhs.y - 0.4f, lhs2.x + 0.4f, lhs2.y + 0.4f);
	}

	private void MistRocks(List<StampPiece> pieces)
	{
		Dictionary<string, Bounds> dictionary = new Dictionary<string, Bounds>();
		List<Rect> list = new List<Rect>();
		foreach (StampPiece p in pieces)
		{
			if (!dictionary.TryGetValue(p.Prefab, out var value))
			{
				if (p.Location)
				{
					ZoneSystem.ZoneLocation zoneLocation = ZoneSystem.instance.m_locations.Find((ZoneSystem.ZoneLocation l) => l.m_name == p.Prefab);
					if (zoneLocation == null)
					{
						continue;
					}
					zoneLocation.m_prefab.Load();
					try
					{
						value = MeshBounds(zoneLocation.m_prefab.Asset);
					}
					finally
					{
						zoneLocation.m_prefab.Release();
					}
				}
				else
				{
					GameObject prefab = ZNetScene.instance.GetPrefab(p.Prefab);
					if (prefab == null)
					{
						continue;
					}
					value = MeshBounds(prefab);
				}
				dictionary.Add(p.Prefab, value);
			}
			list.Add(Footprint(p, value));
		}
		int count = pieces.Count;
		string[] array = new string[4] { "cliff_mistlands1", "cliff_mistlands2", "rock_mistlands1", "rock_mistlands2" };
		foreach (string text in array)
		{
			GameObject prefab2 = ZNetScene.instance.GetPrefab(text);
			if (prefab2 == null)
			{
				continue;
			}
			Bounds box = MeshBounds(prefab2);
			float num2 = Mathf.Max(box.size.x, box.size.z);
			if (num2 < 0.1f)
			{
				continue;
			}
			bool flag = text.StartsWith("cliff", StringComparison.Ordinal);
			int num3 = 0;
			for (int num4 = 0; num4 < 360; num4++)
			{
				if (num3 >= (flag ? 3 : 10))
				{
					break;
				}
				float num5 = Between(-80f, 80f);
				float num6 = Between(-80f, 80f);
				float num7 = (flag ? Between(6f, 11f) : Between(2.2f, 5.5f));
				if (Open(num5, num6, num7 * 0.5f, num7 * 0.45f))
				{
					float num8 = num7 / num2;
					Quaternion quaternion = Turn(Between(0f, 360f));
					Vector3 vector = quaternion * (box.center * num8);
					StampPiece stampPiece = new StampPiece
					{
						Prefab = text,
						Rotation = quaternion,
						Scale = Vector3.one * num8,
						Position = new Vector3(num5 - vector.x, GroundAt(num5, num6) - (box.min.y + box.size.y * 0.23f) * num8, num6 - vector.z)
					};
					Rect footprint = Footprint(stampPiece, box);
					if (!list.Exists((Rect r) => r.Overlaps(footprint)))
					{
						pieces.Add(stampPiece);
						list.Add(footprint);
						num3++;
					}
				}
			}
		}
		Host.Log.LogInfo("lev island: " + (pieces.Count - count) + " Mistlands outcrops placed.");
	}

	private bool OnHarbourPath(float x, float z, float clearance)
	{
		Vector2 vector = new Vector2(x, z);
		foreach (Vector2 mistPort in mistPorts)
		{
			float num = Mathf.Clamp01(Vector2.Dot(vector, mistPort) / mistPort.sqrMagnitude);
			if ((vector - mistPort * num).sqrMagnitude < clearance * clearance)
			{
				return true;
			}
		}
		return false;
	}

	private void MistCoast()
	{
		int num = rng.Next(3);
		for (int i = 0; i < 3; i++)
		{
			float yaw = Shape.HarbourYaw[i];
			Vector3 vector = Turn(yaw) * Vector3.forward;
			Vector3 vector2 = Shape.HarbourCentre[i];
			Vector3 vector3 = vector2 - vector * 16f;
			vector2.y = 0f;
			MistHarbour(vector2, Turn(yaw), (num + i) % 3);
			mistPorts.Add(new Vector2(vector3.x, vector3.z));
			plots.Add(new Vector3(vector3.x, vector3.z, 13f));
			Vector3 p = vector2 - vector * 24f;
			MistTorch(p);
			Vector3 vector4 = vector2 + Turn(yaw) * new Vector3(7f, 0f, -18f);
			MistLantern(vector4.x, vector4.z);
		}
		Vector2[] array = new Vector2[4]
		{
			Vector2.left,
			Vector2.right,
			Vector2.up,
			Vector2.down
		};
		for (int j = 0; j < array.Length; j++)
		{
			Vector2 vector5 = array[j];
			MistLantern(vector5.x * (Layout.BoxX + 3f), vector5.y * (Layout.BoxZ + 3f));
		}
		Vector2 vector6 = Layout.Out(-5f, 17f);
		MistTorch(new Vector3(vector6.x, 0f, vector6.y));
		Vector3 p2 = Shape.CoastPoint(Turn(18f) * Vector3.forward) * 0.85f;
		MistTorch(p2);
		Vector2 vector7 = Layout.Out(9f, 20f);
		Building("Mistlands_RoadPost1", vector7.x, vector7.y, 180f, damaged: false, everything: true);
		if (rng.Next(2) != 0)
		{
			string text = ((rng.Next(2) == 0) ? "Mistlands_Viaduct1" : "Mistlands_Viaduct2");
			float num2 = ((rng.Next(2) == 0) ? (-1f) : 1f);
			float num3 = num2 * (Layout.ClearBack + 15f);
			float x = ((num2 > 0f) ? (-30f) : 25f);
			Building(text, x, num3, 90f, damaged: false, everything: false);
			plots.Add(new Vector3(x, num3, text.EndsWith("1") ? 24f : 8f));
		}
	}

	private void MistLantern(float x, float z)
	{
		Real("Mistlands_RoadPost1", new Vector3(x, GroundAt(x, z), z), Quaternion.identity, damaged: false, location: true);
		taken.Add(new Vector3(x, z, 1.5f));
	}

	private bool InSavedHarbour(Vector3 point)
	{
		foreach (StampPiece piece in Template.Pieces)
		{
			if (piece.Prefab == "blackmarble_floor" && !Layout.InBuilding(piece.Position) && Shape.Inland(piece.Position.x, piece.Position.z) < 25f && (piece.Position - point).sqrMagnitude < 16f)
			{
				return true;
			}
		}
		return false;
	}

	private void MistTorch(Vector3 p)
	{
		Real("piece_groundtorch_mist", new Vector3(p.x, GroundAt(p.x, p.z), p.z), Quaternion.identity);
		taken.Add(new Vector3(p.x, p.z, 1f));
	}

	private void MistHarbour(Vector3 centre, Quaternion rotation, int branch)
	{
		ZoneSystem.ZoneLocation zoneLocation = ZoneSystem.instance.m_locations.Find((ZoneSystem.ZoneLocation l) => l.m_name == "Mistlands_Harbour1");
		if (zoneLocation == null)
		{
			throw new InvalidOperationException("Missing location Mistlands_Harbour1");
		}
		zoneLocation.m_prefab.Load();
		try
		{
			Transform transform = zoneLocation.m_prefab.Asset.transform;
			Transform transform2 = transform.Find("fort (1)/pier");
			if (transform2 == null)
			{
				throw new InvalidOperationException("Missing harbour pier");
			}
			Transform transform3 = transform2.Find("random");
			Transform transform4 = transform2.Find("random (2)");
			ZNetView[] componentsInChildren = transform.GetComponentsInChildren<ZNetView>(includeInactive: true);
			foreach (ZNetView zNetView in componentsInChildren)
			{
				Transform transform5 = zNetView.transform;
				if ((!(transform3 != null) || !transform5.IsChildOf(transform3) || branch == 1) && (!(transform4 != null) || !transform5.IsChildOf(transform4) || branch == 2) && (!(zNetView.GetComponent<WearNTear>() == null) || !(zNetView.GetComponent<Piece>() == null)) && !(zNetView.GetComponent<Container>() != null) && !(zNetView.GetComponent<PrivateArea>() != null))
				{
					string text = zNetView.name.Split(' ', '(')[0];
					if (!(text == "dvergrprops_crate_long"))
					{
						real.Add(new StampPiece
						{
							Prefab = text,
							Position = centre + rotation * transform.InverseTransformPoint(transform5.position),
							Rotation = rotation * Quaternion.Inverse(transform.rotation) * transform5.rotation,
							Scale = transform5.lossyScale
						});
					}
				}
			}
		}
		finally
		{
			zoneLocation.m_prefab.Release();
		}
	}

	private bool MistTreasure(out Vector3 chest, out Vector3 keeper)
	{
		Vector3 anchor = KeepLocal(MistvaleRoute ? MistRoofChest : Layout.Treasure);
		List<Vector3> list = new List<Vector3>();
		for (int i = -10; i <= 10; i++)
		{
			for (int j = -10; j <= 10; j++)
			{
				if (!Physics.Raycast(transform.TransformPoint(anchor + new Vector3((float)i * 0.5f, 1.35f, (float)j * 0.5f)), Vector3.down, out var hitInfo, 2.7f, Stands, QueryTriggerInteraction.Ignore) || hitInfo.normal.y < 0.95f)
				{
					continue;
				}
				ZNetView componentInParent = hitInfo.collider.GetComponentInParent<ZNetView>();
				if (!(componentInParent == null) && componentInParent.name.IndexOf("floor", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					Vector3 vector = transform.InverseTransformPoint(hitInfo.point);
					if ((!MistvaleRoute || !ReservedForPortal(vector)) && Free(vector, 0.65f))
					{
						list.Add(vector);
					}
				}
			}
		}
		list.Sort((Vector3 a, Vector3 b) => (a - anchor).sqrMagnitude.CompareTo((b - anchor).sqrMagnitude));
		foreach (Vector3 at in list)
		{
			bool flag = true;
			Vector3[] array = new Vector3[4]
			{
				Vector3.left,
				Vector3.right,
				Vector3.forward,
				Vector3.back
			};
			foreach (Vector3 delta in array)
			{
				if (!list.Exists((Vector3 p) => (p - (at + delta * 0.5f)).sqrMagnitude < 0.04f))
				{
					flag = false;
					break;
				}
			}
			if (!flag)
			{
				continue;
			}
			foreach (Vector3 item in list)
			{
				Vector3 vector2 = item - at;
				if (!(Mathf.Abs(vector2.y) > 0.3f) && !(vector2.magnitude < 2.5f) && !(vector2.magnitude > 4f) && !Physics.SphereCast(transform.TransformPoint(at + Vector3.up), 0.45f, transform.TransformDirection(vector2.normalized), out var _, vector2.magnitude, Stands, QueryTriggerInteraction.Ignore))
				{
					chest = at;
					keeper = item;
					return true;
				}
			}
		}
		chest = (keeper = Vector3.zero);
		Host.Log.LogWarning("lev castle: waiting for an accessible treasure floor in " + Layout.Name);
		return false;
	}

	private void PlanMistvaleRoute()
	{
		Vector3 gate = KeepLocal(MistGate);
		Vector3 arch = KeepLocal(BalconyPortal);
		real.RemoveAll((StampPiece p) => (p.Prefab == "wood_gate" && (p.Position - gate).sqrMagnitude < 0.01f) || (p.Prefab == "portal_wood" && (p.Position - arch).sqrMagnitude < 0.01f));
		AddRoofBars();
		Vector3 b = KeepLocal(new Vector3(3.5f, 5.5f, 9.1f));
		Vector3 a = KeepLocal(new Vector3(1.45f, 0f, 7.15f));
		float a2 = GroundAt(a.x, a.z);
		for (int num = 0; num < 2; num++)
		{
			float t = (float)(num + 1) / 3f;
			Vector3 at = Vector3.Lerp(a, b, (float)num * 0.55f);
			at.y = Mathf.Lerp(a2, b.y, t) - 0.45f;
			Quaternion tilt = Quaternion.Euler((num == 0) ? 82f : 98f, (num == 0) ? 36f : 58f, 0f);
			if (!real.Exists((StampPiece p) => p.Prefab == "stone_wall_2x1" && (p.Position - at).sqrMagnitude < 0.02f && Quaternion.Angle(p.Rotation, tilt) < 2f))
			{
				Real("stone_wall_2x1", at, tilt);
			}
		}
	}

	private void AddRoofBars()
	{
		Vector3 centre = KeepLocal(new Vector3(15.7f, 48f, 9.45f));
		roofBars.Clear();
		List<StampPiece> list = real.FindAll((StampPiece p) => p.Prefab == "stone_wall_1x1" && Mathf.Abs(p.Position.y - centre.y) < 0.1f && Flat(p.Position.x - centre.x, p.Position.z - centre.z) < 7.5f);
		list.Sort((StampPiece a, StampPiece b) => Mathf.Atan2(a.Position.z - centre.z, a.Position.x - centre.x).CompareTo(Mathf.Atan2(b.Position.z - centre.z, b.Position.x - centre.x)));
		for (int num = 0; num < list.Count; num++)
		{
			Vector3 position = list[num].Position;
			Vector3 vector = list[(num + 1) % list.Count].Position - position;
			float num2 = vector.magnitude - 1f;
			if (num2 < 0.5f)
			{
				continue;
			}
			Vector3 normalized = vector.normalized;
			int num3 = Mathf.CeilToInt(num2);
			Quaternion rotation = Quaternion.LookRotation(Vector3.Cross(normalized, Vector3.up), Vector3.down);
			for (int num4 = 0; num4 < num3; num4++)
			{
				Vector3 at = position + normalized * (0.5f + ((float)num4 + 0.5f) * num2 / (float)num3);
				real.RemoveAll((StampPiece p) => p.Prefab == "iron_wall_1x1" && Mathf.Abs(p.Position.y - at.y) < 1.6f && Flat(p.Position.x - at.x, p.Position.z - at.z) < 0.08f);
				roofBars.Add(new StampPiece
				{
					Prefab = "iron_wall_1x1",
					Position = at,
					Rotation = rotation,
					Scale = Vector3.one,
					Health = 0.15f
				});
			}
		}
	}

	private int StampRoofBars()
	{
		if (roofBars.Count == 0)
		{
			return 0;
		}
		GameObject prefab = ZNetScene.instance.GetPrefab("iron_wall_1x1");
		WearNTear component = prefab.GetComponent<WearNTear>();
		GameObject gameObject = ((component.m_broken != null) ? component.m_broken : prefab);
		Vector3 vector = prefab.transform.InverseTransformPoint(gameObject.transform.TransformPoint(MeshBounds(gameObject).center));
		Physics.SyncTransforms();
		int num = 0;
		foreach (StampPiece roofBar in roofBars)
		{
			Vector3 vector2 = transform.TransformPoint(roofBar.Position);
			Quaternion quaternion = transform.rotation * roofBar.Rotation;
			RaycastHit[] array = Physics.RaycastAll(vector2 + Vector3.up, Vector3.down, 3f, Stands, QueryTriggerInteraction.Ignore);
			float num2 = float.NegativeInfinity;
			RaycastHit[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				RaycastHit raycastHit = array2[i];
				ZNetView componentInParent = raycastHit.collider.GetComponentInParent<ZNetView>();
				if (!(componentInParent == null) && componentInParent.IsValid() && IsOf(componentInParent.GetZDO(), Site) && !(raycastHit.normal.y < 0.5f))
				{
					string prefabName = Utils.GetPrefabName(componentInParent.gameObject);
					if ((prefabName.StartsWith("stone_wall_") || prefabName.StartsWith("stone_floor")) && !(componentInParent.transform.position.y >= vector2.y - 0.1f))
					{
						num2 = Mathf.Max(num2, raycastHit.point.y);
					}
				}
			}
			if (float.IsNegativeInfinity(num2))
			{
				Host.DungLog log = Host.Log;
				Vector3 position = roofBar.Position;
				log.LogWarning("lev castle: no stone base for Mistvale roof grille at " + position.ToString());
				continue;
			}
			vector2.y = num2 - (quaternion * vector).y;
			GameObject gameObject2 = SeaPieces.Spawn(roofBar.Prefab, vector2, quaternion, Site, damaged: false, roofBar.Scale);
			if (!(gameObject2 == null))
			{
				SeaPieces.SetHealth(gameObject2, roofBar.Health);
				num++;
			}
		}
		Host.Log.LogInfo("lev castle: Mistvale roof grilles seated halfway, wear stage 2: " + num + "/" + roofBars.Count);
		return num;
	}

	private bool ReservedForPortal(Vector3 local)
	{
		Vector3 vector = KeepLocal(RoofPortal);
		Vector3 vector2 = vector + RoofFacing * Vector3.forward * 1.8f;
		if (!(Flat(local.x - vector.x, local.z - vector.z) < 2f))
		{
			return Flat(local.x - vector2.x, local.z - vector2.z) < 1.25f;
		}
		return true;
	}

	private void MakeMistvaleRoute()
	{
		Transform transform = new GameObject("Mistvale tower route").transform;
		transform.SetParent(base.transform, worldPositionStays: false);
		try
		{
			RoomState state = new RoomState(View);
			Mover mover = Scenery.Prop("wood_gate", transform, KeepLocal(MistGate), Turn(-112.5f), Vector3.one).AddComponent<Mover>();
			mover.State = state;
			mover.Id = "mist_gate";
			AddLever(transform, 4, KeepLocal(new Vector3(4.15f, 5f, 21.55f)), new Vector3(-0.38f, 0f, -0.92f));
			GameObject gameObject = new GameObject("Swamp circuit");
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			CircuitPuzzle circuitPuzzle = gameObject.AddComponent<CircuitPuzzle>();
			circuitPuzzle.State = state;
			circuitPuzzle.Id = "mist_circuit";
			circuitPuzzle.Spot = new RuneBoardSpot
			{
				Position = KeepLocal(new Vector3(12.8f, 40.4f, 9.95f)),
				Rotation = Turn(112.5f),
				Colour = "green",
				Drop = 1.8f
			};
			Vector3 vector = KeepLocal(BalconyPortal);
			Vector3 vector2 = KeepLocal(RoofPortal);
			MistvalePassage mistvalePassage = AddMistPortal(transform, state, vector, BalconyFacing, vector2, RoofFacing);
			MistvalePassage mistvalePassage2 = AddMistPortal(transform, state, vector2, RoofFacing, vector, BalconyFacing);
			mistvalePassage.ExitTrigger = mistvalePassage2.GetComponent<Collider>();
			mistvalePassage2.ExitTrigger = mistvalePassage.GetComponent<Collider>();
			Host.Log.LogInfo("lev castle: Mistvale lever, green circuit and roof portals ready.");
		}
		catch
		{
			UnityEngine.Object.Destroy(transform.gameObject);
			throw;
		}
	}

	private MistvalePassage AddMistPortal(Transform holder, RoomState state, Vector3 at, Quaternion facing, Vector3 other, Quaternion exitFacing)
	{
		GameObject prefab = ZNetScene.instance.GetPrefab("portal_wood");
		TeleportWorld component = prefab.GetComponent<TeleportWorld>();
		GameObject gameObject = Scenery.Prop(prefab.name, holder, at, facing, Vector3.one);
		Transform transform = Twin(prefab.transform, gameObject.transform, prefab.GetComponentInChildren<TeleportWorldTrigger>(includeInactive: true).transform);
		Transform transform2 = Twin(prefab.transform, gameObject.transform, component.m_target_found.transform);
		transform2.gameObject.SetActive(value: false);
		MistvalePassage mistvalePassage = transform.gameObject.AddComponent<MistvalePassage>();
		mistvalePassage.Init(state, state.K("mist_circuit", "d"), transform2.gameObject, holder, other + exitFacing * Vector3.forward * 1.8f, exitFacing);
		return mistvalePassage;
	}

	private static Transform Twin(Transform root, Transform copy, Transform child)
	{
		if (!(child == root))
		{
			return Twin(root, copy, child.parent).GetChild(child.GetSiblingIndex());
		}
		return copy;
	}

	private void PlainsBuildings()
	{
		System.Random random = new System.Random(Seed ^ Site);
		List<string> list = new List<string>(PlainsBuildingsPool);
		List<int> list2 = new List<int> { 0, 1, 2, 3 };
		for (int i = 0; i < 2; i++)
		{
			int index = random.Next(list2.Count);
			int index2 = random.Next(list.Count);
			Vector3 plot = HousePlot(list2[index]);
			string name = list[index2];
			float yaw = random.Next(360);
			if (name.StartsWith("gobvill_", StringComparison.Ordinal))
			{
				CampBuilding(name, plot, Turn(yaw));
			}
			else
			{
				ZoneSystem.ZoneLocation zoneLocation = ZoneSystem.instance.m_locations.Find((ZoneSystem.ZoneLocation entry) => entry.m_name == name);
				if (zoneLocation == null)
				{
					throw new InvalidOperationException("Missing Plains location " + name);
				}
				Building(name, plot.x, plot.z, yaw, damaged: false, everything: false);
				Vector3 value = new Vector3(plot.x, plot.z, zoneLocation.m_exteriorRadius);
				plots[plots.Count - 1] = value;
				zones[zones.Count - 1] = value;
			}
			list.RemoveAt(index2);
			list2.RemoveAt(index);
		}
	}

	private void CampBuilding(string name, Vector3 plot, Quaternion rotation)
	{
		DungeonDB.RoomData room = DungeonDB.instance.GetRoom(name.GetStableHashCode());
		if (room == null)
		{
			throw new InvalidOperationException("Missing camp room " + name);
		}
		room.m_prefab.Load();
		try
		{
			Transform transform = room.m_prefab.Asset.transform;
			Vector3 vector = new Vector3(plot.x, GroundAt(plot.x, plot.z), plot.z);
			float num = 0f;
			ZNetView[] componentsInChildren = transform.GetComponentsInChildren<ZNetView>(includeInactive: true);
			foreach (ZNetView zNetView in componentsInChildren)
			{
				if (!(zNetView.GetComponent<WearNTear>() == null) && !(zNetView.GetComponent<Fireplace>() != null) && !(zNetView.GetComponent<Container>() != null))
				{
					string prefab = zNetView.name.Split(' ', '(')[0];
					Vector3 vector2 = transform.InverseTransformPoint(zNetView.transform.position);
					real.Add(new StampPiece
					{
						Prefab = prefab,
						Position = vector + rotation * vector2,
						Rotation = rotation * Quaternion.Inverse(transform.rotation) * zNetView.transform.rotation,
						Scale = zNetView.transform.lossyScale
					});
					num = Mathf.Max(num, Flat(vector2.x, vector2.z) + 2f);
				}
			}
			if (num == 0f)
			{
				throw new InvalidOperationException("No building parts in " + name);
			}
			Vector3 item = new Vector3(plot.x, plot.z, num);
			plots.Add(item);
			zones.Add(item);
		}
		finally
		{
			room.m_prefab.Release();
		}
	}

	private void CropBeds()
	{
		int num = rng.Next(HousePlots.Length);
		Vector2 value = PlantBed("Pickable_Barley_Wild", 1.5f, num, null);
		PlantBed("Pickable_Flax_Wild", 1.7f, (num + 1) % HousePlots.Length, value);
	}

	private Vector2 PlantBed(string prefab, float spacing, int firstPlot, Vector2? otherBed)
	{
		int columns = rng.Next(3, 5);
		Quaternion initial = Turn(Between(0f, 180f));
		List<Vector2> list = new List<Vector2>();
		for (int i = 0; i < HousePlots.Length; i++)
		{
			Vector3 vector = HousePlot((firstPlot + i) % HousePlots.Length);
			list.Add(new Vector2(vector.x, vector.z));
		}
		if (otherBed.HasValue)
		{
			list.Sort((Vector2 a, Vector2 b) => (b - otherBed.Value).sqrMagnitude.CompareTo((a - otherBed.Value).sqrMagnitude));
		}
		foreach (Vector2 item in list)
		{
			if (TryBed(item, prefab, columns, spacing, initial, otherBed))
			{
				return item;
			}
		}
		for (int num = -Shape.Half; num <= Shape.Half; num += 2)
		{
			for (int num2 = -Shape.Half; num2 <= Shape.Half; num2 += 2)
			{
				Vector2 vector2 = new Vector2(num2, num);
				if (TryBed(vector2, prefab, columns, spacing, initial, otherBed))
				{
					return vector2;
				}
			}
		}
		throw new InvalidOperationException("No open ground for " + prefab);
	}

	private bool TryBed(Vector2 centre, string prefab, int columns, float spacing, Quaternion initial, Vector2? otherBed)
	{
		if (otherBed.HasValue && Vector2.Dot(centre, otherBed.Value) >= 0f)
		{
			return false;
		}
		if (!Open(centre.x, centre.y, 1f, 4f))
		{
			return false;
		}
		float num = GroundAt(centre.x, centre.y);
		Vector3 vector = new Vector3(centre.x, num, centre.y);
		for (int i = 0; i < 6; i++)
		{
			Quaternion quaternion = initial * Turn((float)i * 30f);
			List<StampPiece> list = new List<StampPiece>(columns * 3);
			for (int j = 0; j < 3; j++)
			{
				for (int k = 0; k < columns; k++)
				{
					Vector3 position = vector + quaternion * new Vector3(((float)k - (float)(columns - 1) * 0.5f) * spacing, 0f, (float)(j - 1) * 1.8f);
					position.y = GroundAt(position.x, position.z);
					if (!Open(position.x, position.z, 0.7f, 3.5f) || Mathf.Abs(position.y - num) > 1.3f)
					{
						break;
					}
					list.Add(new StampPiece
					{
						Prefab = prefab,
						Position = position,
						Rotation = quaternion,
						Scale = Vector3.one
					});
				}
			}
			if (list.Count != columns * 3)
			{
				continue;
			}
			island.CultivateRows(list);
			real.AddRange(list);
			foreach (StampPiece item in list)
			{
				taken.Add(new Vector3(item.Position.x, item.Position.z, 0.9f));
			}
			return true;
		}
		return false;
	}

	private void CropRows()
	{
		int barley = rng.Next(9, 13);
		int flax = rng.Next(9, 13);
		float angle = Between(0f, 180f);
		int num = rng.Next(HousePlots.Length);
		for (int i = 0; i < HousePlots.Length; i++)
		{
			Vector3 vector = HousePlot((num + i) % HousePlots.Length);
			if (TryCropRows(vector.x, vector.z, angle, barley, flax))
			{
				return;
			}
		}
		for (int j = -Shape.Half; j <= Shape.Half; j += 2)
		{
			for (int k = -Shape.Half; k <= Shape.Half; k += 2)
			{
				if (TryCropRows(k, j, angle, barley, flax))
				{
					return;
				}
			}
		}
		throw new InvalidOperationException("No open ground for the two Plains crop rows.");
	}

	private bool TryCropRows(float x, float z, float angle, int barley, int flax)
	{
		if (!Open(x, z, 1f, 4f))
		{
			return false;
		}
		float num = GroundAt(x, z);
		Vector3 vector = new Vector3(x, 0f, z);
		for (int i = 0; i < 6; i++)
		{
			Quaternion quaternion = Turn(angle + (float)i * 30f);
			List<StampPiece> list = new List<StampPiece>(barley + flax);
			for (int j = 0; j < 2; j++)
			{
				int num2 = ((j == 0) ? barley : flax);
				float num3 = ((j == 0) ? 1.5f : 1.7f);
				for (int k = 0; k < num2; k++)
				{
					Vector3 position = vector + quaternion * new Vector3(((float)k - (float)(num2 - 1) * 0.5f) * num3, 0f, (j == 0) ? (-0.9f) : 0.9f);
					position.y = GroundAt(position.x, position.z);
					if (!Open(position.x, position.z, 0.7f, 3.5f) || Mathf.Abs(position.y - num) > 1.3f)
					{
						break;
					}
					list.Add(new StampPiece
					{
						Prefab = ((j == 0) ? "Pickable_Barley_Wild" : "Pickable_Flax_Wild"),
						Position = position,
						Rotation = quaternion,
						Scale = Vector3.one
					});
				}
			}
			if (list.Count != barley + flax)
			{
				continue;
			}
			if (Record.GetInt(K("layoutVersion")) >= 509)
			{
				island.CultivateRows(list);
			}
			real.AddRange(list);
			foreach (StampPiece item in list)
			{
				taken.Add(new Vector3(item.Position.x, item.Position.z, 0.9f));
			}
			return true;
		}
		return false;
	}

	private Vector2 RequiredSpot(float radius, int side = 0)
	{
		if (Find(Inner, 68f + Far, radius, 3.5f, 1000f, out var x, out var z))
		{
			if (side == 0)
			{
				return new Vector2(x, z);
			}
			x = Mathf.Abs(x) * (float)side;
			if (Mathf.Abs(x) > Layout.ClearX && Open(x, z, radius, radius))
			{
				return new Vector2(x, z);
			}
		}
		Vector2 result = Vector2.zero;
		int num = 0;
		for (int i = -Shape.Half; i <= Shape.Half; i++)
		{
			for (int j = -Shape.Half; j <= Shape.Half; j++)
			{
				if ((side == 0 || !((float)(side * i) <= Layout.ClearX)) && Open(i, j, radius, radius) && !float.IsNaN(Shape.Height(i, j)) && rng.Next(++num) == 0)
				{
					result = new Vector2(i, j);
				}
			}
		}
		if (num == 0)
		{
			throw new InvalidOperationException("No open ground for island vegetation or rock.");
		}
		return result;
	}

	private void RequiredPlant(string name, float radius)
	{
		Vector2 vector = RequiredSpot(radius);
		taken.Add(new Vector3(vector.x, vector.y, radius));
		Real(name, new Vector3(vector.x, GroundAt(vector.x, vector.y), vector.y), Turn(Between(0f, 360f)));
	}

	private void PlainsGrowth()
	{
		bool flag = Record.GetInt(K("layoutVersion")) < 510;
		if (flag)
		{
			CropRows();
		}
		else
		{
			CropBeds();
		}
		ZoneSystem.ZoneLocation zoneLocation = ZoneSystem.instance.m_locations.Find((ZoneSystem.ZoneLocation l) => l.m_name == "GoblinKing");
		if (zoneLocation == null)
		{
			throw new InvalidOperationException("Missing GoblinKing location");
		}
		zoneLocation.m_prefab.Load();
		Quaternion quaternion;
		try
		{
			Transform transform = zoneLocation.m_prefab.Asset.transform;
			ZNetView zNetView = Array.Find(transform.GetComponentsInChildren<ZNetView>(includeInactive: true), (ZNetView v) => v.gameObject.name.Split(' ', '(')[0] == "RockFinger");
			if (zNetView == null)
			{
				throw new InvalidOperationException("Missing RockFinger at GoblinKing");
			}
			Vector3 forward = -transform.InverseTransformPoint(zNetView.transform.position);
			forward.y = 0f;
			quaternion = Quaternion.Inverse(Quaternion.LookRotation(forward)) * Quaternion.Inverse(transform.rotation) * zNetView.transform.rotation;
		}
		finally
		{
			zoneLocation.m_prefab.Release();
		}
		int[] array = new int[2] { -1, 1 };
		foreach (int side in array)
		{
			Vector2 vector = RequiredSpot(3f, side);
			taken.Add(new Vector3(vector.x, vector.y, 3f));
			Vector3 local = new Vector3(vector.x, GroundAt(vector.x, vector.y), vector.y);
			Real("RockFinger", local, Quaternion.LookRotation(new Vector3(0f - vector.x, 0f, 0f - vector.y)) * quaternion);
		}
		if (flag)
		{
			for (int num2 = 0; num2 < 3; num2++)
			{
				RequiredPlant("Pinetree_01", 2.6f);
			}
		}
		else
		{
			int num3 = rng.Next(1, 11);
			for (int num4 = 0; num4 < num3; num4++)
			{
				RequiredPlant((rng.Next(2) == 0) ? "Birch1_aut" : "Birch2_aut", 2.6f);
			}
		}
		RequiredPlant("IT_Crop1_Mature", 0.8f);
		RequiredPlant("IT_Crop6_Mature", 1.2f);
		int num5 = rng.Next(2, 5);
		int num6 = rng.Next(1, 11);
		for (int num7 = 0; num7 < num5; num7++)
		{
			RequiredPlant("IT_WildMushroomGreen", 0.6f);
		}
		for (int num8 = 0; num8 < num6; num8++)
		{
			RequiredPlant("CloudberryBush", 1f);
		}
	}

	internal static LevCastle QuestIsle(Vector3 at, float within)
	{
		foreach (LevCastle item in All)
		{
			if (!(item == null) && item.Layout == LevLayout.Belmont)
			{
				Vector3 vector = item.transform.position - at;
				if (vector.x * vector.x + vector.z * vector.z <= within * within)
				{
					return item;
				}
			}
		}
		return null;
	}

	internal bool QuestSpot(Vector3 written, float reach, out Vector3 world, out float turn)
	{
		world = Vector3.zero;
		turn = transform.eulerAngles.y;
		ZDO record = Record;
		if (record == null || record.GetInt(K("real")) != 1 || !Loaded())
		{
			return false;
		}
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");
		Vector3 vector = new Vector3(written.x, written.y + Lift, written.z);
		for (int i = 0; i <= 4; i++)
		{
			for (int j = 0; j < ((i == 0) ? 1 : 8); j++)
			{
				float f = (float)j * MathF.PI / 4f;
				float num = (float)i * 0.6f;
				if (Physics.Raycast(transform.TransformPoint(vector + new Vector3(Mathf.Sin(f) * num, 1.2f, Mathf.Cos(f) * num)), Vector3.down, out var hitInfo, 4f, mask, QueryTriggerInteraction.Ignore) && !(hitInfo.normal.y < 0.7f) && !(Mathf.Abs(transform.InverseTransformPoint(hitInfo.point).y - vector.y) > reach) && !Physics.CheckSphere(hitInfo.point + Vector3.up * 0.55f, 0.35f, mask, QueryTriggerInteraction.Ignore))
				{
					world = hitInfo.point;
					return true;
				}
			}
		}
		if (!Physics.Raycast(transform.TransformPoint(vector + Vector3.up * 1.2f), Vector3.down, out var hitInfo2, 40f, mask, QueryTriggerInteraction.Ignore))
		{
			return false;
		}
		world = hitInfo2.point;
		Plugin.Log.Check("lev castle: no free floor at the quest's place " + written.x.ToString("F1") + ", " + written.y.ToString("F1") + ", " + written.z.ToString("F1") + "; put on what lies under it.");
		return true;
	}

	private void Rebuild()
	{
		float toY = ((Variant == 22) ? 9.38f : 8.38f);
		Carve(-1.33f, 1.5f, 4.38f, toY, 7.13f);
		Carve(4.62f, 6.56f, 4.38f, toY, -8.87f);
		if (Variant == 22)
		{
			Real("stone_wall_1x1", new Vector3(-1.07f, 9f, 7.13f), Quaternion.identity);
			Real("stone_wall_1x1", new Vector3(1.33f, 9f, 7.13f), Quaternion.identity);
			Real("stone_wall_1x1", new Vector3(4.9f, 9f, -8.87f), Quaternion.identity);
		}
		Together("wood_beam_1", Vector3.right, "wood_beam", pole: false);
		Together("wood_pole", Vector3.up, "wood_pole2", pole: true);
		if (Variant == 22)
		{
			GableRoofs();
		}
	}

	private void Carve(float fromX, float toX, float fromY, float toY, float z)
	{
		List<StampPiece> list = new List<StampPiece>(real.Count);
		Func<Vector3, bool> inside = (Vector3 p) => p.x > fromX + 0.01f && p.x < toX - 0.01f && p.y > fromY && p.y < toY && Mathf.Abs(p.z - z) < 0.7f;
		foreach (StampPiece item2 in real)
		{
			if (item2.Location)
			{
				list.Add(item2);
			}
			else if (item2.Prefab == "stone_wall_1x1" || item2.Prefab == "stone_wall_2x1")
			{
				Vector3[] array = ((!(item2.Prefab == "stone_wall_1x1")) ? new Vector3[2]
				{
					item2.Position + item2.Rotation * new Vector3(-0.5f, 0f, 0f),
					item2.Position + item2.Rotation * new Vector3(0.5f, 0f, 0f)
				} : new Vector3[1] { item2.Position });
				if (!Array.Exists(array, (Vector3 c) => inside(c)))
				{
					list.Add(item2);
					continue;
				}
				Vector3[] array2 = array;
				foreach (Vector3 vector in array2)
				{
					if (!inside(vector))
					{
						StampPiece item = item2;
						item.Prefab = "stone_wall_1x1";
						item.Position = vector;
						list.Add(item);
					}
				}
			}
			else if ((!(item2.Prefab == "stone_arch") && !(item2.Prefab == "wood_beam") && !(item2.Prefab == "wood_beam_1")) || !inside(item2.Position))
			{
				list.Add(item2);
			}
		}
		real.Clear();
		real.AddRange(list);
	}

	private void Together(string half, Vector3 axis, string whole, bool pole)
	{
		List<int> list = new List<int>();
		for (int i = 0; i < real.Count; i++)
		{
			if (!real[i].Location && real[i].Prefab == half)
			{
				list.Add(i);
			}
		}
		list.Sort((int a, int b) => Vector3.Dot(real[a].Position, Along(real[a], axis)).CompareTo(Vector3.Dot(real[b].Position, Along(real[b], axis))));
		HashSet<int> hashSet = new HashSet<int>();
		HashSet<int> hashSet2 = new HashSet<int>();
		int num = 0;
		int num2 = 0;
		foreach (int item in list)
		{
			if (hashSet.Contains(item))
			{
				continue;
			}
			hashSet.Add(item);
			StampPiece stampPiece = real[item];
			Vector3 vector = Along(stampPiece, axis);
			int num3 = -1;
			foreach (int item2 in list)
			{
				if (!hashSet.Contains(item2) && !(Mathf.Abs(Vector3.Dot(Along(real[item2], axis), vector)) < 0.97f))
				{
					Vector3 vector2 = real[item2].Position - stampPiece.Position;
					if (Mathf.Abs(vector2.magnitude - 1f) < 0.15f && Mathf.Abs(Vector3.Dot(vector2.normalized, vector)) > 0.95f)
					{
						num3 = item2;
						break;
					}
				}
			}
			stampPiece.Prefab = whole;
			if (num3 >= 0)
			{
				hashSet.Add(num3);
				hashSet2.Add(num3);
				stampPiece.Position = (stampPiece.Position + real[num3].Position) * 0.5f;
				num++;
			}
			else
			{
				if (pole)
				{
					if (vector.y > 0.9f)
					{
						stampPiece.Position += Vector3.down * 0.5f;
					}
				}
				else
				{
					bool flag = Corner(stampPiece.Position + vector * 0.5f, vector, half);
					bool flag2 = Corner(stampPiece.Position - vector * 0.5f, vector, half);
					if (flag != flag2)
					{
						stampPiece.Position += vector * (flag ? (-0.5f) : 0.5f);
					}
				}
				num2++;
			}
			real[item] = stampPiece;
		}
		List<StampPiece> list2 = new List<StampPiece>(real.Count);
		for (int num4 = 0; num4 < real.Count; num4++)
		{
			if (!hashSet2.Contains(num4))
			{
				list2.Add(real[num4]);
			}
		}
		real.Clear();
		real.AddRange(list2);
		Host.Log.LogInfo("lev castle: " + half + ": " + num + " pair(s) and " + num2 + " alone made " + whole + ".");
	}

	private bool Corner(Vector3 end, Vector3 along, string half)
	{
		foreach (StampPiece item in real)
		{
			if (!item.Location && (item.Prefab == half || item.Prefab == "wood_beam") && (item.Position - end).magnitude < 0.6f && Mathf.Abs(Vector3.Dot(item.Rotation * Vector3.right, along)) < 0.5f)
			{
				return true;
			}
		}
		return false;
	}

	private static Vector3 Along(StampPiece piece, Vector3 axis)
	{
		Vector3 vector = piece.Rotation * axis;
		if (!(((Mathf.Abs(vector.y) > 0.7f) ? vector.y : ((Mathf.Abs(vector.x) > Mathf.Abs(vector.z)) ? vector.x : vector.z)) < 0f))
		{
			return vector;
		}
		return -vector;
	}

	private void GableRoofs()
	{
		real.RemoveAll((StampPiece p) => !p.Location && (p.Prefab == "wood_roof_45" || p.Prefab == "wood_roof_ocorner_45") && Mathf.Abs(p.Position.x) < 11f && Mathf.Abs(p.Position.z) < 11f && p.Position.y > 13f);
		Action<float, float, float, bool> action = (float x3, float y2, float z2, bool rising) =>
		{
			Real(rising ? "ashwood_wall_roof_45" : "ashwood_wall_roof_45", new Vector3(x3, y2, z2), Turn(rising ? 270f : 90f));
		};
		float[] array = new float[2] { 6.59f, -6.41f };
		foreach (float num2 in array)
		{
			float[] array2 = new float[2] { 6.63f, -6.37f };
			foreach (float num4 in array2)
			{
				float y = 15.01f;
				float[] array3 = new float[2]
				{
					num2 - 1f,
					num2 + 1f
				};
				foreach (float x in array3)
				{
					Real("piece_grausten_roof_45", new Vector3(x, y, num4 - 1f), Turn(180f));
					Real("piece_grausten_roof_45", new Vector3(x, y, num4 + 1f), Quaternion.identity);
				}
				array3 = new float[2]
				{
					num2 - 1.8f,
					num2 + 1.8f
				};
				foreach (float arg in array3)
				{
					action(arg, 14.24f, num4 - 1f, arg4: true);
					action(arg, 14.24f, num4 + 1f, arg4: false);
				}
			}
		}
		array = new float[4] { -2.41f, -0.41f, 0.59f, 2.59f };
		foreach (float x2 in array)
		{
			Real("piece_grausten_roof_45", new Vector3(x2, 19.51f, -2.2f), Turn(180f));
			Real("piece_grausten_roof_45", new Vector3(x2, 19.51f, 2.63f), Quaternion.identity);
			Real("piece_grausten_roof_45", new Vector3(x2, 21.51f, -0.37f), Turn(180f));
			Real("piece_grausten_roof_45", new Vector3(x2, 21.51f, 0.63f), Quaternion.identity);
		}
		array = new float[2] { -3.2f, 3.4f };
		foreach (float num6 in array)
		{
			action(num6, 18.74f, -2.2f, arg4: true);
			action(num6, 18.74f, 2.63f, arg4: false);
			action(num6, 20.74f, -0.37f, arg4: true);
			action(num6, 20.74f, 0.63f, arg4: false);
			float[] array2 = new float[2] { -0.37f, 0.63f };
			foreach (float z in array2)
			{
				Real("ashwood_wall_2x2", new Vector3(num6, 19.74f, z), Turn(90f));
			}
		}
	}

	internal bool OnLand(Vector3 world)
	{
		if (island == null)
		{
			return false;
		}
		Vector3 local = transform.InverseTransformPoint(world);
		if (Layout.TwoIslands && Layout.InBuilding(local))
		{
			return true;
		}
		if (island.Covers(world))
		{
			return Shape.Inland(local.x, local.z) >= 0f;
		}
		return false;
	}

	private float GroundAt(float x, float z)
	{
		if (Template != null && !Mountain && !Template.Old(Layout) && Template.Height(x, z, out var height))
		{
			return height + (LiesLower ? Lift : 0f);
		}
		return Ground(x, z);
	}

	private void FromWriting()
	{
		real.Clear();
		things.Clear();
		zones.Clear();
		List<Vector3> fences = LevLook.Fences(Template.Pieces);
		List<StampPiece> list = ((LongYard && !Mountain) ? Cradle("Karve") : null);
		bool flag = Biome == 0 && Layout == LevLayout.Castle;
		Vector3 zero = Vector3.zero;
		int num = 0;
		foreach (StampPiece piece2 in Template.Pieces)
		{
			if (piece2.Prefab == "RaspberryBush" && LevLook.InGarden(piece2.Position, fences))
			{
				zero += piece2.Position;
				num++;
			}
		}
		if (num > 0)
		{
			zero /= (float)num;
		}
		Dictionary<string, List<Vector3>> places = BlueprintPlaces();
		System.Random dice = new System.Random(Seed * 7 + 3);
		bool flag2 = false;
		bool flag3 = Layout.TwoIslands && Template.Old(Layout);
		List<StampPiece>[] array = ((!flag3) ? null : new List<StampPiece>[2]
		{
			Cradle("Karve", front: true),
			Cradle("VikingShip", front: true)
		});
		foreach (StampPiece piece3 in Template.Pieces)
		{
			StampPiece piece = piece3;
			if (flag3 && piece.Prefab != "piece_drawbridge_log")
			{
				if (InCradle(piece, array[0]) || InCradle(piece, array[1]))
				{
					continue;
				}
				bool flag4 = FromBlueprint(places, piece);
				if ((!flag4 && piece.Position.y < 5.5f && Shape.Inland(piece.Position.x, piece.Position.z) < 0.5f) || (!flag4 && !Layout.InBuilding(piece.Position) && InYard(piece.Position.x, piece.Position.z, 0f)))
				{
					continue;
				}
			}
			bool flag5 = Layout.InBuilding(piece.Position);
			bool flag6 = LevLook.InGarden(piece.Position, fences);
			if ((!flag && num > 0 && Flat(piece.Position.x - zero.x, piece.Position.z - zero.z) < 6.2f && (LevLook.IsFence(piece.Prefab) || piece.Prefab == "RaspberryBush" || piece.Prefab == "IT_Crop1_Mature")) || (Biome != 0 && piece.Prefab.StartsWith("Beech", StringComparison.OrdinalIgnoreCase)) || (list != null && InCradle(piece, list)))
			{
				continue;
			}
			if (flag5 && !FromBlueprint(places, piece))
			{
				Age(ref piece, dice);
			}
			if (LevLook.Wild(piece.Prefab) && !flag6 && !flag5)
			{
				if (Biome != 0)
				{
					continue;
				}
				flag2 = true;
			}
			if (Biome != 0 && !flag5 && !flag6 && InBuildingZone(piece.Position))
			{
				continue;
			}
			if (Mountain)
			{
				if (!flag5 && !Shape.OnSummit(piece.Position.x, piece.Position.z))
				{
					continue;
				}
				piece.Position += Vector3.up * Lift;
			}
			if (LiesLower)
			{
				piece.Position += Vector3.up * Lift;
			}
			real.Add(piece);
		}
		if ((Mountain || LongYard) | flag3)
		{
			AddCradle();
		}
		if (Mountain)
		{
			MountainThings();
		}
		if (Biome != 0 || !flag2)
		{
			TakeStanding();
			if (Biome != 0)
			{
				BiomeBuildings();
			}
			else if (Layout.TwoIslands)
			{
				MeadowHouses();
			}
			if (Mountain)
			{
				Stakes();
				Blocks(24);
			}
			Growth();
		}
	}

	private Dictionary<string, List<Vector3>> BlueprintPlaces()
	{
		Dictionary<string, List<Vector3>> dictionary = new Dictionary<string, List<Vector3>>();
		bool flag = Layout == LevLayout.Belmont;
		Quaternion quaternion = Turn(180f);
		foreach (StampPiece item in IslandBlueprint.Load(Layout.Blueprint ?? (flag ? "sea_belmont.blueprint" : "sea_stronghold.blueprint")))
		{
			Vector3 vector;
			if (Layout.Blueprint != null)
			{
				vector = Turn(Layout.BlueprintYaw) * (item.Position - Layout.BlueprintOrigin);
			}
			else
			{
				vector = (flag ? new Vector3(item.Position.x - 1.3f, item.Position.y, item.Position.z + 13.4f) : (quaternion * item.Position));
			}
			if (!dictionary.TryGetValue(item.Prefab, out var value))
			{
				value = (dictionary[item.Prefab] = new List<Vector3>());
			}
			value.Add(vector + Vector3.up * (Layout.NoGround ? TopY : 4f));
		}
		return dictionary;
	}

	private static bool FromBlueprint(Dictionary<string, List<Vector3>> places, StampPiece piece)
	{
		if (places.TryGetValue(piece.Prefab, out var value))
		{
			return value.Exists((Vector3 p) => (p - piece.Position).sqrMagnitude < 0.06f);
		}
		return false;
	}

	private static void Age(ref StampPiece piece, System.Random dice)
	{
		if (!(piece.Health > 0f) || !(piece.Health <= 0.75f))
		{
			GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(piece.Prefab) : null);
			if (!(gameObject == null) && !(gameObject.GetComponent<WearNTear>() == null))
			{
				piece.Health = ((dice.Next(2) == 0) ? 0.5f : 0.15f);
				piece.Damaged = false;
			}
		}
	}

	private void MountainThings()
	{
		for (float num = 0.07f; num < 0.95f; num += 0.075f)
		{
			Vector3 vector = Shape.ClimbPoint(num);
			Vector2 vector2 = new Vector2(vector.x, vector.z);
			vector2 += vector2.normalized * 2f;
			things.Add(new Thing
			{
				Prefab = SeaNames.Torch,
				Local = new Vector3(vector2.x, Ground(vector2.x, vector2.y), vector2.y)
			});
		}
		for (int i = 0; i < Shape.CabinPads.Count; i++)
		{
			Vector3 vector3 = Shape.CabinPads[i];
			Vector2 vector4 = new Vector2(vector3.z, 0f - vector3.x).normalized * 6.5f;
			things.Add(new Thing
			{
				Prefab = SeaNames.Fire,
				Local = new Vector3(vector3.x + vector4.x, Ground(vector3.x + vector4.x, vector3.z + vector4.y), vector3.z + vector4.y)
			});
		}
	}

	private void TakeStanding()
	{
		taken.Clear();
		plots.Clear();
		if (Biome == 0)
		{
			for (int i = 0; i < HousePlots.Length; i++)
			{
				Vector3 vector = HousePlot(i);
				plots.Add(new Vector3(vector.x, vector.z, 8f));
			}
		}
		if (Biome == 0 && Layout == LevLayout.Castle)
		{
			plots.Add(new Vector3(Farm.x, Farm.z, 5.5f));
		}
		foreach (StampPiece item in real)
		{
			if (Mathf.Abs(item.Position.x) > Layout.ClearX || item.Position.z < 0f - Layout.ClearBack || item.Position.z > Layout.ClearFront)
			{
				taken.Add(new Vector3(item.Position.x, item.Position.z, 1.2f));
			}
		}
	}

	private void Sunflowers()
	{
		int i = 0;
		foreach (StampPiece item in real)
		{
			if (item.Prefab == "IT_Crop1_Mature")
			{
				i++;
			}
		}
		if (i >= 3)
		{
			return;
		}
		List<Vector3> list = LevLook.Fences(real);
		Vector3 zero = Vector3.zero;
		int num = 0;
		List<Vector3> list2 = new List<Vector3>();
		foreach (StampPiece item2 in real)
		{
			if (item2.Prefab == "RaspberryBush" && LevLook.InGarden(item2.Position, list))
			{
				zero += item2.Position;
				num++;
				list2.Add(item2.Position);
			}
		}
		if (num == 0)
		{
			return;
		}
		zero /= (float)num;
		float num2 = float.MaxValue;
		float num3 = float.MinValue;
		float num4 = float.MaxValue;
		float num5 = float.MinValue;
		foreach (Vector3 item3 in list)
		{
			if (!(Flat(item3.x - zero.x, item3.z - zero.z) > 8f))
			{
				num2 = Mathf.Min(num2, item3.x);
				num3 = Mathf.Max(num3, item3.x);
				num4 = Mathf.Min(num4, item3.z);
				num5 = Mathf.Max(num5, item3.z);
			}
		}
		foreach (StampPiece item4 in real)
		{
			if (item4.Prefab == "IT_Crop1_Mature")
			{
				list2.Add(item4.Position);
			}
		}
		for (; i < 3; i++)
		{
			Vector3 vector = Vector3.zero;
			float num6 = 0.9f;
			for (float num7 = num2 + 1f; num7 <= num3 - 1f; num7 += 0.2f)
			{
				for (float num8 = num4 + 1f; num8 <= num5 - 1f; num8 += 0.2f)
				{
					float num9 = float.MaxValue;
					foreach (Vector3 item5 in list2)
					{
						num9 = Mathf.Min(num9, Flat(item5.x - num7, item5.z - num8));
					}
					if (num9 > num6)
					{
						num6 = num9;
						vector = new Vector3(num7, zero.y, num8);
					}
				}
			}
			if (num6 <= 0.9f)
			{
				Host.Log.LogInfo("lev castle: room for " + i + " of 3 sunflowers in the garden.");
				break;
			}
			list2.Add(vector);
			Real("IT_Crop1_Mature", vector, Turn(Between(0f, 360f)));
		}
	}

	private void LavenderBushes()
	{
		List<Vector2> list = new List<Vector2>();
		foreach (StampPiece item in real)
		{
			if (item.Prefab == "IT_Crop6_Mature")
			{
				list.Add(new Vector2(item.Position.x, item.Position.z));
			}
		}
		if (list.Count >= 2)
		{
			return;
		}
		TakeStanding();
		for (int i = 0; i < 60; i++)
		{
			if (list.Count >= 2)
			{
				break;
			}
			if (!Find(17f + Layout.Grow, 55f + Far, 1.2f, 4f, 1000f, out var x, out var z))
			{
				continue;
			}
			bool flag = true;
			foreach (Vector2 item2 in list)
			{
				if (Flat(item2.x - x, item2.y - z) < 20f)
				{
					flag = false;
				}
			}
			if (flag)
			{
				list.Add(new Vector2(x, z));
				taken.Add(new Vector3(x, z, 1.2f));
				Real("IT_Crop6_Mature", new Vector3(x, GroundAt(x, z), z), Turn(Between(0f, 360f)));
			}
		}
	}

	private void Finish()
	{
		if (Layout == LevLayout.Belmont)
		{
			real.RemoveAll(HangingSkull);
		}
		bool noGround = Layout.NoGround;
		if (Biome == 0 && Layout == LevLayout.Castle)
		{
			Sunflowers();
		}
		if (Biome == 0 && Layout == LevLayout.Belmont)
		{
			TakeStanding();
			RequiredPlant("IT_Crop1_Mature", 0.8f);
		}
		if (Biome == 0 && !noGround)
		{
			LavenderBushes();
		}
		for (int i = 0; i < real.Count; i++)
		{
			StampPiece value = real[i];
			if (Array.IndexOf(Furniture, value.Prefab) >= 0 && (value.Health <= 0f || value.Health > 0.75f))
			{
				value.Health = 0.5f;
				value.Damaged = false;
			}
			string prefab = value.Prefab;
			value.Prefab = LevLook.For(value.Prefab, Land, Layout.InBuilding(value.Position));
			if (value.Prefab == "CastleKit_groundtorch" && prefab != "CastleKit_groundtorch")
			{
				value.Position += Vector3.down * 0.65f;
			}
			real[i] = value;
		}
		for (int j = 0; j < things.Count; j++)
		{
			Thing value2 = things[j];
			value2.Prefab = LevLook.For(value2.Prefab, Land, Layout.InBuilding(value2.Local));
			things[j] = value2;
		}
		if ((Biome == 4 || Biome == 6) && !noGround)
		{
			real.RemoveAll((StampPiece p) => IsPlainsFire(p.Prefab, p.Position));
			things.RemoveAll((Thing p) => IsPlainsFire(p.Prefab, p.Local));
			for (int num = 0; num < 3; num++)
			{
				Vector2 vector = RequiredSpot(2.5f);
				taken.Add(new Vector3(vector.x, vector.y, 3f));
				Real(DenPart.Bonfire, new Vector3(vector.x, GroundAt(vector.x, vector.y), vector.y), Turn(Between(0f, 360f)));
			}
		}
		if (Layout.TwoIslands)
		{
			ChurnFinish();
		}
		if (Variant != 0)
		{
			Restyle();
		}
	}

	private bool IsPlainsFire(string name, Vector3 position)
	{
		if (!(name == "bonfire") && !(name == DenPart.Bonfire))
		{
			if (!Layout.InBuilding(position))
			{
				if (!(name == SeaNames.Fire))
				{
					return name == "fire_pit";
				}
				return true;
			}
			return false;
		}
		return true;
	}

	private List<Spot> Floors(float halfX, float halfZ, float step, float low)
	{
		float topY = TopY;
		List<Spot> list = new List<Spot>();
		int num = Mathf.FloorToInt(halfX / step);
		int num2 = Mathf.FloorToInt(halfZ / step);
		for (int i = -num; i <= num; i++)
		{
			for (int j = -num2; j <= num2; j++)
			{
				RaycastHit[] array = Physics.RaycastAll(transform.TransformPoint(new Vector3((float)i * step, topY + 45f, (float)j * step)), Vector3.down, 45f, Stands, QueryTriggerInteraction.Ignore);
				for (int k = 0; k < array.Length; k++)
				{
					RaycastHit raycastHit = array[k];
					ZNetView componentInParent = raycastHit.collider.GetComponentInParent<ZNetView>();
					if (!(raycastHit.normal.y < 0.9f) && !(componentInParent == null) && Utils.GetPrefabName(componentInParent.gameObject).IndexOf("floor", StringComparison.OrdinalIgnoreCase) >= 0)
					{
						Vector3 vector = transform.InverseTransformPoint(raycastHit.point);
						if (vector.y > low)
						{
							list.Add(new Spot
							{
								X = i,
								Z = j,
								At = new Vector3((float)i * step, vector.y, (float)j * step)
							});
						}
					}
				}
			}
		}
		return list;
	}

	private bool Free(Vector3 p, float r)
	{
		Vector3 vector = transform.TransformPoint(p);
		return !Physics.CheckCapsule(vector + Vector3.up * (r + 0.15f), vector + Vector3.up * 1.7f, r, Stands, QueryTriggerInteraction.Ignore);
	}

	private bool TopFloor(out Vector3 chest, out Vector3 keeper)
	{
		chest = Vector3.zero;
		keeper = Vector3.zero;
		bool flag = Layout == LevLayout.Castle;
		float step = (flag ? 0.25f : 0.5f);
		int num = (flag ? 40 : 14);
		List<Spot> list = Floors(flag ? 3.4f : Layout.BoxX, flag ? 3.4f : Layout.BoxZ, step, TopY + 4f);
		list.Sort((Spot a, Spot b) => b.At.y.CompareTo(a.At.y));
		Dictionary<Vector2Int, List<Spot>> dictionary = new Dictionary<Vector2Int, List<Spot>>();
		foreach (Spot item in list)
		{
			Vector2Int key = new Vector2Int(item.X, item.Z);
			if (!dictionary.TryGetValue(key, out var value))
			{
				value = (dictionary[key] = new List<Spot>());
			}
			value.Add(item);
		}
		HashSet<Vector3> hashSet = new HashSet<Vector3>();
		foreach (Spot item2 in list)
		{
			if (hashSet.Contains(item2.At))
			{
				continue;
			}
			List<Vector3> level = new List<Vector3>();
			Queue<Spot> queue = new Queue<Spot>();
			queue.Enqueue(item2);
			hashSet.Add(item2.At);
			while (queue.Count > 0)
			{
				Spot spot = queue.Dequeue();
				level.Add(spot.At);
				Vector2Int[] array = new Vector2Int[4]
				{
					Vector2Int.up,
					Vector2Int.down,
					Vector2Int.left,
					Vector2Int.right
				};
				foreach (Vector2Int vector2Int in array)
				{
					if (!dictionary.TryGetValue(new Vector2Int(spot.X, spot.Z) + vector2Int, out var value2))
					{
						continue;
					}
					foreach (Spot item3 in value2)
					{
						if (!hashSet.Contains(item3.At) && Mathf.Abs(item3.At.y - item2.At.y) < 0.25f)
						{
							hashSet.Add(item3.At);
							queue.Enqueue(item3);
						}
					}
				}
			}
			if (level.Count < num)
			{
				continue;
			}
			Func<Vector3, float, int> func = (Vector3 p, float r) =>
			{
				int num7 = 0;
				foreach (Vector3 item4 in level)
				{
					if (Flat(item4.x - p.x, item4.z - p.z) <= r)
					{
						num7++;
					}
				}
				return num7;
			};
			Vector3 zero = Vector3.zero;
			if (!flag)
			{
				foreach (Vector3 item5 in level)
				{
					zero += item5;
				}
				zero /= (float)level.Count;
			}
			float num3 = float.MinValue;
			bool flag2 = false;
			foreach (Vector3 item6 in level)
			{
				if (Free(item6, 0.7f))
				{
					float num4 = (float)func(item6, 1.2f) - Flat(item6.x - zero.x, item6.z - zero.z) * 0.1f;
					if (num4 > num3)
					{
						num3 = num4;
						chest = item6;
						flag2 = true;
					}
				}
			}
			if (!flag2)
			{
				continue;
			}
			num3 = float.MinValue;
			flag2 = false;
			foreach (Vector3 item7 in level)
			{
				float num5 = Flat(item7.x - chest.x, item7.z - chest.z);
				if (!(num5 < 1.6f) && !(num5 > 3.5f) && Free(item7, 0.45f))
				{
					float num6 = (float)func(item7, 0.8f) - num5 * 0.1f;
					if (num6 > num3)
					{
						num3 = num6;
						keeper = item7;
						flag2 = true;
					}
				}
			}
			if (!flag2)
			{
				keeper = chest;
			}
			return true;
		}
		return false;
	}

	private List<Vector3> RaisedPosts(int count, Vector3 chest, Predicate<Vector3> where)
	{
		if (count == 0)
		{
			return new List<Vector3>();
		}
		List<Spot> list = Floors(Layout.BoxX, Layout.BoxZ, 0.5f, Layout.NoGround ? 1.5f : (TopY + 5f));
		Dictionary<Vector2Int, List<float>> dictionary = new Dictionary<Vector2Int, List<float>>();
		foreach (Spot item in list)
		{
			Vector2Int key = new Vector2Int(item.X, item.Z);
			if (!dictionary.TryGetValue(key, out var value))
			{
				value = (dictionary[key] = new List<float>());
			}
			value.Add(item.At.y);
		}
		List<KeyValuePair<float, Vector3>> list3 = new List<KeyValuePair<float, Vector3>>();
		foreach (Spot s in list)
		{
			int num = 0;
			Vector2Int[] array = new Vector2Int[4]
			{
				Vector2Int.up,
				Vector2Int.down,
				Vector2Int.left,
				Vector2Int.right
			};
			foreach (Vector2Int vector2Int in array)
			{
				if (dictionary.TryGetValue(new Vector2Int(s.X, s.Z) + vector2Int, out var value2) && value2.Exists((float y) => Mathf.Abs(y - s.At.y) < 0.3f))
				{
					num++;
				}
			}
			if (num >= 3 && where(s.At) && (!(Flat(s.At.x - chest.x, s.At.z - chest.z) < 5f) || !(Mathf.Abs(s.At.y - chest.y) < 1.5f)) && Free(s.At, 0.35f))
			{
				Vector3 vector = new Vector3(s.At.x, 0f, s.At.z).normalized;
				if (vector == Vector3.zero)
				{
					vector = Vector3.forward;
				}
				float key2 = ((!Physics.Raycast(transform.TransformPoint(s.At + Vector3.up * 1.6f), transform.TransformDirection((vector + Vector3.down * 0.5f).normalized), 5f, Stands, QueryTriggerInteraction.Ignore)) ? 20f : 0f) + Flat(s.At.x, s.At.z) * 0.3f + s.At.y * 0.3f;
				list3.Add(new KeyValuePair<float, Vector3>(key2, s.At + Vector3.up * 0.3f));
			}
		}
		list3.Sort((KeyValuePair<float, Vector3> a, KeyValuePair<float, Vector3> b) => b.Key.CompareTo(a.Key));
		List<Vector3> list4 = new List<Vector3>();
		float[] array2 = new float[3] { 10f, 7f, 4f };
		foreach (float apart in array2)
		{
			foreach (KeyValuePair<float, Vector3> p in list3)
			{
				if (list4.Count >= count)
				{
					break;
				}
				if (!list4.Exists((Vector3 q) => Vector3.Distance(q, p.Value) < apart))
				{
					list4.Add(p.Value);
				}
			}
		}
		return list4;
	}

	private Vector3 Edge(Vector3 post)
	{
		if (!Physics.Raycast(transform.TransformPoint(post + Vector3.up), Vector3.down, out var hitInfo, 3f, Stands, QueryTriggerInteraction.Ignore))
		{
			return post;
		}
		float y = transform.InverseTransformPoint(hitInfo.point).y;
		float num = Mathf.Sign(post.x);
		float num2 = Mathf.Sign(post.z);
		Queue<Vector2Int> queue = new Queue<Vector2Int>();
		HashSet<Vector2Int> hashSet = new HashSet<Vector2Int> { Vector2Int.zero };
		queue.Enqueue(Vector2Int.zero);
		Vector3 result = post;
		float num3 = float.MinValue;
		while (queue.Count > 0)
		{
			Vector2Int vector2Int = queue.Dequeue();
			Vector3 vector = new Vector3(post.x + (float)vector2Int.x * 0.25f, y, post.z + (float)vector2Int.y * 0.25f);
			Vector3 origin = transform.TransformPoint(vector + Vector3.up * 1.6f);
			bool flag = false;
			Vector3[] array = new Vector3[3]
			{
				new Vector3(num, -0.5f, 0f),
				new Vector3(0f, -0.5f, num2),
				new Vector3(num * 0.7f, -0.5f, num2 * 0.7f)
			};
			foreach (Vector3 vector2 in array)
			{
				if (!Physics.Raycast(origin, transform.TransformDirection(vector2.normalized), 5f, Stands, QueryTriggerInteraction.Ignore))
				{
					flag = true;
				}
			}
			float num4 = vector.x * num + vector.z * num2 + (flag ? 100f : 0f);
			if (num4 > num3)
			{
				num3 = num4;
				result = vector + Vector3.up * 0.3f;
			}
			Vector2Int[] array2 = new Vector2Int[4]
			{
				Vector2Int.up,
				Vector2Int.down,
				Vector2Int.left,
				Vector2Int.right
			};
			foreach (Vector2Int vector2Int2 in array2)
			{
				Vector2Int item = vector2Int + vector2Int2;
				if (hashSet.Contains(item))
				{
					continue;
				}
				hashSet.Add(item);
				Vector3 vector3 = new Vector3(post.x + (float)item.x * 0.25f, y, post.z + (float)item.y * 0.25f);
				if (!(vector3.x * num < 4f) && !(vector3.z * num2 < 4f) && !(Mathf.Abs(vector3.x) > 12f) && !(Mathf.Abs(vector3.z) > 12f) && Physics.Raycast(transform.TransformPoint(vector3 + Vector3.up * 0.8f), Vector3.down, out var hitInfo2, 1.6f, Stands, QueryTriggerInteraction.Ignore) && !(hitInfo2.normal.y < 0.8f) && !(Mathf.Abs(transform.InverseTransformPoint(hitInfo2.point).y - y) > 0.35f))
				{
					Vector3 vector4 = transform.TransformPoint(vector3);
					if (!Physics.CheckCapsule(vector4 + Vector3.up * 0.75f, vector4 + Vector3.up * 1.7f, 0.3f, Stands, QueryTriggerInteraction.Ignore))
					{
						queue.Enqueue(item);
					}
				}
			}
		}
		return result;
	}
}
