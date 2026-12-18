// Adapted from PlantEverything 1.21.4 by Advize. See Modules.md for provenance.
using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;
using UnityEngine;

namespace AllInOne.Flora;

internal static class StaticContent
{
	internal static readonly List<string> VanillaPrefabRefs = new List<string>
	{
		"sapling_seedonion", "Pinetree_01", "BirchSeeds", "Pickable_Thistle", "Beech_Sapling", "LingonberryBush", "sapling_seedkale", "Pickable_Mushroom_blue", "Pickable_Fiddlehead", "YggaShoot1",
		"FirTree", "AncientSeed", "Beech1", "VineAsh_sapling", "Bush02_en", "PineTree_Sapling", "BlueberryBush", "Acorn", "VineAsh", "FernAshlands",
		"YggaShoot3", "FirCone", "FirTree_Sapling", "Birch2", "AshlandsTree3", "PineCone", "Oak1", "sapling_onion", "sapling_turnip", "Oak_Sapling",
		"sapling_barley", "YggaShoot_small1", "Sap", "sapling_oat", "FirTree_big_Sapling", "YggaShoot2", "Birch2_aut", "sapling_jotunpuffs", "Beech_small1", "AshlandsTree4",
		"Birch_Sapling", "sapling_Kale", "Pickable_Branch", "sapling_carrot", "Bush01_heath", "Pickable_Dandelion", "Pickable_SmokePuff", "Cultivator", "vines", "AshlandsTree6_big",
		"sapling_seedcarrot", "Birch1_aut", "shrub_2", "BeechSeeds", "Birch1", "SwampTree1", "Pickable_Flint", "sapling_flax", "RaspberryBush", "CloudberryBush",
		"Bush01", "Pickable_Stone", "sfx_build_cultivator", "FirTree_small_dead", "sapling_poteitr", "Pickable_Mushroom", "shrub_2_heath", "vfx_Place_wood_pole", "sapling_magecap", "FirTree_small",
		"Pickable_Mushroom_yellow", "sapling_seedturnip", "AshlandsTree5"
	};

	internal static readonly List<string> CustomPrefabRefs = new List<string>
	{
		"Ancient_Sapling", "Ygga_Sapling", "Autumn_Birch_Sapling", "Ashwood_Sapling", "Pickable_Dandelion_Picked", "Pickable_Thistle_Picked", "Pickable_Mushroom_Picked", "Pickable_Mushroom_yellow_Picked", "Pickable_Mushroom_blue_Picked", "Pickable_SmokePuff_Picked",
		"Pickable_Fiddlehead_Picked"
	};

	private static Dictionary<GameObject, GameObject> treesToSeeds;

	internal static Dictionary<GameObject, GameObject> TreesToSeeds
	{
		get
		{
			object obj = treesToSeeds;
			if (obj == null)
			{
				obj = new Dictionary<GameObject, GameObject>
				{
					{
						StaticMembers.prefabRefs["Birch1"],
						StaticMembers.prefabRefs["BirchSeeds"]
					},
					{
						StaticMembers.prefabRefs["Birch2"],
						StaticMembers.prefabRefs["BirchSeeds"]
					},
					{
						StaticMembers.prefabRefs["Birch2_aut"],
						StaticMembers.prefabRefs["BirchSeeds"]
					},
					{
						StaticMembers.prefabRefs["Birch1_aut"],
						StaticMembers.prefabRefs["BirchSeeds"]
					},
					{
						StaticMembers.prefabRefs["Oak1"],
						StaticMembers.prefabRefs["Acorn"]
					},
					{
						StaticMembers.prefabRefs["SwampTree1"],
						StaticMembers.prefabRefs["AncientSeed"]
					},
					{
						StaticMembers.prefabRefs["Beech1"],
						StaticMembers.prefabRefs["BeechSeeds"]
					},
					{
						StaticMembers.prefabRefs["Pinetree_01"],
						StaticMembers.prefabRefs["PineCone"]
					},
					{
						StaticMembers.prefabRefs["FirTree"],
						StaticMembers.prefabRefs["FirCone"]
					}
				};
				treesToSeeds = (Dictionary<GameObject, GameObject>)obj;
			}
			return (Dictionary<GameObject, GameObject>)obj;
		}
	}

	internal static List<ExtraResource> GenerateExampleResources()
	{
		return new List<ExtraResource>(2)
		{
			new ExtraResource
			{
				prefabName = "PE_FakePrefab1",
				resourceName = "PretendSeeds1",
				resourceCost = 1,
				groundOnly = true,
				pieceName = "$pePickableMushroomName",
				pieceDescription = "$pePickableMushroomDescription"
			},
			new ExtraResource
			{
				prefabName = "PE_FakePrefab2",
				resourceName = "PretendSeeds2",
				resourceCost = 2,
				groundOnly = false
			}
		};
	}

	internal static List<PieceDB> BuiltInPieces(bool includeOptional = false)
	{
		bool enforceBiomes = StaticMembers.config.EnforceBiomes;
		List<PieceDB> list = new List<PieceDB>(11)
		{
			new PieceDB
			{
				key = "RaspberryBush",
				ResourceCost = StaticMembers.config.RaspberryCost,
				resourceReturn = StaticMembers.config.RaspberryReturn,
				respawnTime = StaticMembers.config.RaspberryRespawnTime,
				biome = (enforceBiomes ? Heightmap.Biome.Meadows : Heightmap.Biome.None),
				icon = true,
				isGrounded = true,
				recover = StaticMembers.config.RecoverResources
			},
			new PieceDB
			{
				key = "BlueberryBush",
				Resource = new KeyValuePair<string, int>("Blueberries", StaticMembers.config.BlueberryCost),
				ResourceCost = StaticMembers.config.BlueberryCost,
				resourceReturn = StaticMembers.config.BlueberryReturn,
				respawnTime = StaticMembers.config.BlueberryRespawnTime,
				biome = (enforceBiomes ? Heightmap.Biome.BlackForest : Heightmap.Biome.None),
				icon = true,
				isGrounded = true,
				recover = StaticMembers.config.RecoverResources
			},
			new PieceDB
			{
				key = "CloudberryBush",
				ResourceCost = StaticMembers.config.CloudberryCost,
				resourceReturn = StaticMembers.config.CloudberryReturn,
				respawnTime = StaticMembers.config.CloudberryRespawnTime,
				biome = (enforceBiomes ? Heightmap.Biome.Plains : Heightmap.Biome.None),
				icon = true,
				isGrounded = true,
				recover = StaticMembers.config.RecoverResources
			},
			new PieceDB
			{
				key = "LingonberryBush",
				ResourceCost = StaticMembers.config.LingonberryCost,
				resourceReturn = StaticMembers.config.LingonberryReturn,
				respawnTime = StaticMembers.config.LingonberryRespawnTime,
				biome = (enforceBiomes ? Heightmap.Biome.DeepNorth : Heightmap.Biome.None),
				icon = true,
				isGrounded = true,
				recover = StaticMembers.config.RecoverResources
			},
			new PieceDB
			{
				key = "Pickable_Mushroom",
				ResourceCost = StaticMembers.config.MushroomCost,
				resourceReturn = StaticMembers.config.MushroomReturn,
				respawnTime = StaticMembers.config.MushroomRespawnTime,
				recover = StaticMembers.config.RecoverResources,
				Name = "PickableMushroom",
				isGrounded = true
			},
			new PieceDB
			{
				key = "Pickable_Mushroom_yellow",
				ResourceCost = StaticMembers.config.YellowMushroomCost,
				resourceReturn = StaticMembers.config.YellowMushroomReturn,
				respawnTime = StaticMembers.config.YellowMushroomRespawnTime,
				recover = StaticMembers.config.RecoverResources,
				Name = "PickableYellowMushroom",
				isGrounded = true
			},
			new PieceDB
			{
				key = "Pickable_Mushroom_blue",
				ResourceCost = StaticMembers.config.BlueMushroomCost,
				resourceReturn = StaticMembers.config.BlueMushroomReturn,
				respawnTime = StaticMembers.config.BlueMushroomRespawnTime,
				recover = StaticMembers.config.RecoverResources,
				Name = "PickableBlueMushroom",
				isGrounded = true
			},
			new PieceDB
			{
				key = "Pickable_Thistle",
				ResourceCost = StaticMembers.config.ThistleCost,
				resourceReturn = StaticMembers.config.ThistleReturn,
				respawnTime = StaticMembers.config.ThistleRespawnTime,
				biome = (enforceBiomes ? Heightmap.Biome.BlackForest : Heightmap.Biome.None),
				recover = StaticMembers.config.RecoverResources,
				Name = "PickableThistle",
				isGrounded = true
			},
			new PieceDB
			{
				key = "Pickable_Dandelion",
				ResourceCost = StaticMembers.config.DandelionCost,
				resourceReturn = StaticMembers.config.DandelionReturn,
				respawnTime = StaticMembers.config.DandelionRespawnTime,
				biome = (enforceBiomes ? Heightmap.Biome.Meadows : Heightmap.Biome.None),
				recover = StaticMembers.config.RecoverResources,
				Name = "PickableDandelion",
				isGrounded = true
			},
			new PieceDB
			{
				key = "Pickable_SmokePuff",
				ResourceCost = StaticMembers.config.SmokePuffCost,
				resourceReturn = StaticMembers.config.SmokePuffReturn,
				respawnTime = StaticMembers.config.SmokePuffRespawnTime,
				biome = (enforceBiomes ? Heightmap.Biome.AshLands : Heightmap.Biome.None),
				recover = StaticMembers.config.RecoverResources,
				Name = "PickableSmokePuff",
				isGrounded = true
			},
			new PieceDB
			{
				key = "Pickable_Fiddlehead",
				ResourceCost = StaticMembers.config.FiddleheadCost,
				resourceReturn = StaticMembers.config.FiddleheadReturn,
				respawnTime = StaticMembers.config.FiddleheadRespawnTime,
				biome = (enforceBiomes ? Heightmap.Biome.AshLands : Heightmap.Biome.None),
				icon = true,
				recover = StaticMembers.config.RecoverResources,
				Name = "PickableFiddlehead",
				isGrounded = true,
				extraDrops = true
			}
		};
		if (includeOptional || StaticMembers.config.EnableMiscFlora)
		{
			list.AddRange(new PieceDB[11]
			{
				new PieceDB
				{
					key = "Beech_small1",
					Resource = new KeyValuePair<string, int>("BeechSeeds", 1),
					icon = true,
					Name = "BeechSmall",
					canBeRemoved = false
				},
				new PieceDB
				{
					key = "FirTree_small",
					Resource = new KeyValuePair<string, int>("FirCone", 1),
					icon = true,
					Name = "FirSmall",
					canBeRemoved = false
				},
				new PieceDB
				{
					key = "FirTree_small_dead",
					Resource = new KeyValuePair<string, int>("FirCone", 1),
					icon = true,
					Name = "FirSmallDead",
					canBeRemoved = false
				},
				new PieceDB
				{
					key = "Bush01",
					Resource = new KeyValuePair<string, int>("Wood", 2),
					icon = true,
					canBeRemoved = false
				},
				new PieceDB
				{
					key = "Bush01_heath",
					Resource = new KeyValuePair<string, int>("Wood", 2),
					icon = true,
					Name = "Bush02",
					canBeRemoved = false
				},
				new PieceDB
				{
					key = "Bush02_en",
					Resource = new KeyValuePair<string, int>("Wood", 3),
					icon = true,
					Name = "PlainsBush",
					canBeRemoved = false
				},
				new PieceDB
				{
					key = "shrub_2",
					Resource = new KeyValuePair<string, int>("Wood", 2),
					icon = true,
					Name = "Shrub01",
					canBeRemoved = false
				},
				new PieceDB
				{
					key = "shrub_2_heath",
					Resource = new KeyValuePair<string, int>("Wood", 2),
					icon = true,
					Name = "Shrub02",
					canBeRemoved = false
				},
				new PieceDB
				{
					key = "YggaShoot_small1",
					Resources = new Dictionary<string, int>
					{
						{ "YggdrasilWood", 1 },
						{ "Wood", 2 }
					},
					icon = true,
					Name = "YggaShoot",
					canBeRemoved = false
				},
				new PieceDB
				{
					key = "vines",
					Resource = new KeyValuePair<string, int>("Wood", 2),
					icon = true,
					recover = true,
					Name = "Vines",
					isGrounded = false,
					snapPoints = new List<Vector3>
					{
						new Vector3(1f, 0.5f, 0f),
						new Vector3(-1f, 0.5f, 0f),
						new Vector3(1f, -1f, 0f),
						new Vector3(-1f, -1f, 0f)
					}
				},
				new PieceDB
				{
					key = "FernAshlands",
					Resource = new KeyValuePair<string, int>("Wood", 2),
					icon = true,
					Name = "AshlandsFern",
					isGrounded = true,
					canBeRemoved = false
				}
			});
		}
		if (includeOptional || StaticMembers.config.EnableDebris)
		{
			list.AddRange(new PieceDB[3]
			{
				new PieceDB
				{
					key = "Pickable_Branch",
					ResourceCost = StaticMembers.config.PickableBranchCost,
					resourceReturn = StaticMembers.config.PickableBranchReturn,
					respawnTime = StaticMembers.config.PickableBranchRespawnTime,
					recover = StaticMembers.config.RecoverResources,
					Name = "PickableBranch",
					isGrounded = true
				},
				new PieceDB
				{
					key = "Pickable_Stone",
					ResourceCost = StaticMembers.config.PickableStoneCost,
					resourceReturn = StaticMembers.config.PickableStoneReturn,
					respawnTime = StaticMembers.config.PickableStoneRespawnTime,
					recover = StaticMembers.config.RecoverResources,
					Name = "PickableStone",
					isGrounded = true,
					hideWhenPicked = true
				},
				new PieceDB
				{
					key = "Pickable_Flint",
					ResourceCost = StaticMembers.config.PickableFlintCost,
					resourceReturn = StaticMembers.config.PickableFlintReturn,
					respawnTime = StaticMembers.config.PickableFlintRespawnTime,
					recover = StaticMembers.config.RecoverResources,
					Name = "PickableFlint",
					isGrounded = true
				}
			});
		}
		return list;
	}

	internal static List<PieceDB> GeneratePieceRefs()
	{
		var list = BuiltInPieces();
		if (StaticMembers.config.EnableExtraResources)
		{
			List<string> list2 = StaticMembers.layersForPieceRemoval.ToList();
			bool resolveMissingReferences = false;
			foreach (ExtraResource deserializedExtraResource in StaticMembers.deserializedExtraResources)
			{
				if (!StaticMembers.prefabRefs.ContainsKey(deserializedExtraResource.prefabName) || !StaticMembers.prefabRefs[deserializedExtraResource.prefabName])
				{
					StaticMembers.Dbgl(deserializedExtraResource.prefabName + " is not in dictionary of prefab references or has a null value", forceLog: false, LogLevel.Warning);
					resolveMissingReferences = true;
					continue;
				}
				if (!(ObjectDB.instance?.GetItemPrefab(deserializedExtraResource.resourceName)?.GetComponent<ItemDrop>()))
				{
					StaticMembers.Dbgl(deserializedExtraResource.prefabName + "'s required resource " + deserializedExtraResource.resourceName + " not found", forceLog: false, LogLevel.Warning);
					resolveMissingReferences = true;
					continue;
				}
				list.Add(new PieceDB
				{
					key = deserializedExtraResource.prefabName,
					Resource = new KeyValuePair<string, int>(deserializedExtraResource.resourceName, deserializedExtraResource.resourceCost),
					isGrounded = deserializedExtraResource.groundOnly,
					extraResource = true,
					pieceName = ((deserializedExtraResource.pieceName == "") ? deserializedExtraResource.prefabName : deserializedExtraResource.pieceName),
					pieceDescription = deserializedExtraResource.pieceDescription
				});
				Collider[] componentsInChildren = StaticMembers.prefabRefs[deserializedExtraResource.prefabName].GetComponentsInChildren<Collider>();
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					string item = LayerMask.LayerToName(componentsInChildren[i].gameObject.layer);
					list2.Add(item);
				}
			}
			StaticMembers.layersForPieceRemoval = list2.Distinct().ToArray();
			StaticMembers.resolveMissingReferences = resolveMissingReferences;
		}
		return list;
	}

	internal static List<SaplingDB> GenerateCustomSaplingRefs()
	{
		List<SaplingDB> list = new List<SaplingDB>(4);
		list.Add(new SaplingDB
		{
			key = "Ashwood_Sapling",
			biome = (StaticMembers.config.EnforceBiomes ? (Heightmap.Biome.Meadows | Heightmap.Biome.BlackForest | Heightmap.Biome.Plains | Heightmap.Biome.AshLands) : StaticMembers.AllBiomes),
			source = "AshlandsTree3",
			Resources = new Dictionary<string, int>
			{
				{ "BeechSeeds", 1 },
				{ "SulfurStone", 1 }
			},
			icon = true,
			growTime = StaticMembers.config.AshwoodGrowthTime,
			growRadius = StaticMembers.config.AshwoodGrowRadius,
			minScale = StaticMembers.config.AshwoodMinScale,
			maxScale = StaticMembers.config.AshwoodMaxScale,
			grownPrefabs = new GameObject[4]
			{
				StaticMembers.prefabRefs["AshlandsTree3"],
				StaticMembers.prefabRefs["AshlandsTree4"],
				StaticMembers.prefabRefs["AshlandsTree5"],
				StaticMembers.prefabRefs["AshlandsTree6_big"]
			},
			tolerateHeat = true
		});
		list.Add(new SaplingDB
		{
			key = "Ygga_Sapling",
			biome = (StaticMembers.config.EnforceBiomes ? (Heightmap.Biome.Meadows | Heightmap.Biome.BlackForest | Heightmap.Biome.Plains | Heightmap.Biome.Mistlands) : StaticMembers.AllBiomes),
			source = "YggaShoot_small1",
			Resource = new KeyValuePair<string, int>("Sap", 1),
			icon = true,
			growTime = StaticMembers.config.YggaGrowthTime,
			growRadius = StaticMembers.config.YggaGrowRadius,
			minScale = StaticMembers.config.YggaMinScale,
			maxScale = StaticMembers.config.YggaMaxScale,
			grownPrefabs = new GameObject[3]
			{
				StaticMembers.prefabRefs["YggaShoot1"],
				StaticMembers.prefabRefs["YggaShoot2"],
				StaticMembers.prefabRefs["YggaShoot3"]
			}
		});
		list.Add(new SaplingDB
		{
			key = "Ancient_Sapling",
			biome = (StaticMembers.config.EnforceBiomes ? (Heightmap.Biome.Meadows | Heightmap.Biome.Swamp | Heightmap.Biome.BlackForest | Heightmap.Biome.Plains) : StaticMembers.AllBiomes),
			source = "SwampTree1",
			Resource = new KeyValuePair<string, int>("AncientSeed", 1),
			icon = true,
			growTime = StaticMembers.config.AncientGrowthTime,
			growRadius = StaticMembers.config.AncientGrowRadius,
			minScale = StaticMembers.config.AncientMinScale,
			maxScale = StaticMembers.config.AncientMaxScale,
			grownPrefabs = new GameObject[1] { StaticMembers.prefabRefs["SwampTree1"] }
		});
		list.Add(new SaplingDB
		{
			key = "Autumn_Birch_Sapling",
			biome = (StaticMembers.config.EnforceBiomes ? (Heightmap.Biome.Meadows | Heightmap.Biome.BlackForest | Heightmap.Biome.Plains) : StaticMembers.AllBiomes),
			source = "Birch1_aut",
			Resource = new KeyValuePair<string, int>("BirchSeeds", 1),
			icon = true,
			growTime = StaticMembers.config.AutumnBirchGrowthTime,
			growRadius = StaticMembers.config.AutumnBirchGrowRadius,
			minScale = StaticMembers.config.AutumnBirchMinScale,
			maxScale = StaticMembers.config.AutumnBirchMaxScale,
			grownPrefabs = new GameObject[2]
			{
				StaticMembers.prefabRefs["Birch1_aut"],
				StaticMembers.prefabRefs["Birch2_aut"]
			}
		});
		return list;
	}

	internal static List<SaplingDB> GenerateVanillaSaplingRefs()
	{
		return new List<SaplingDB>(6)
		{
			new SaplingDB
			{
				key = "Beech_Sapling",
				biome = (StaticMembers.config.EnforceBiomesVanilla ? (Heightmap.Biome.Meadows | Heightmap.Biome.BlackForest | Heightmap.Biome.Plains) : StaticMembers.AllBiomes),
				growTime = StaticMembers.config.BeechGrowthTime,
				growRadius = StaticMembers.config.BeechGrowRadius,
				minScale = StaticMembers.config.BeechMinScale,
				maxScale = StaticMembers.config.BeechMaxScale
			},
			new SaplingDB
			{
				key = "PineTree_Sapling",
				biome = (StaticMembers.config.EnforceBiomesVanilla ? (Heightmap.Biome.Meadows | Heightmap.Biome.BlackForest | Heightmap.Biome.Plains) : StaticMembers.AllBiomes),
				growTime = StaticMembers.config.PineGrowthTime,
				growRadius = StaticMembers.config.PineGrowRadius,
				minScale = StaticMembers.config.PineMinScale,
				maxScale = StaticMembers.config.PineMaxScale
			},
			new SaplingDB
			{
				key = "FirTree_Sapling",
				biome = (StaticMembers.config.EnforceBiomesVanilla ? (Heightmap.Biome.Meadows | Heightmap.Biome.Mountain | Heightmap.Biome.BlackForest | Heightmap.Biome.Plains) : StaticMembers.AllBiomes),
				growTime = StaticMembers.config.FirGrowthTime,
				growRadius = StaticMembers.config.FirGrowRadius,
				minScale = StaticMembers.config.FirMinScale,
				maxScale = StaticMembers.config.FirMaxScale,
				tolerateCold = true
			},
			new SaplingDB
			{
				key = "Birch_Sapling",
				biome = (StaticMembers.config.EnforceBiomesVanilla ? (Heightmap.Biome.Meadows | Heightmap.Biome.BlackForest | Heightmap.Biome.Plains) : StaticMembers.AllBiomes),
				growTime = StaticMembers.config.BirchGrowthTime,
				growRadius = StaticMembers.config.BirchGrowRadius,
				minScale = StaticMembers.config.BirchMinScale,
				maxScale = StaticMembers.config.BirchMaxScale
			},
			new SaplingDB
			{
				key = "Oak_Sapling",
				biome = (StaticMembers.config.EnforceBiomesVanilla ? (Heightmap.Biome.Meadows | Heightmap.Biome.BlackForest | Heightmap.Biome.Plains) : StaticMembers.AllBiomes),
				growTime = StaticMembers.config.OakGrowthTime,
				growRadius = StaticMembers.config.OakGrowRadius,
				minScale = StaticMembers.config.OakMinScale,
				maxScale = StaticMembers.config.OakMaxScale
			},
			new SaplingDB
			{
				key = "FirTree_big_Sapling",
				biome = (StaticMembers.config.EnforceBiomesVanilla ? (Heightmap.Biome.Meadows | Heightmap.Biome.Mountain | Heightmap.Biome.BlackForest | Heightmap.Biome.Plains) : StaticMembers.AllBiomes),
				growTime = StaticMembers.config.TimberwoodGrowthTime,
				growRadius = StaticMembers.config.TimberwoodGrowRadius,
				minScale = StaticMembers.config.TimberwoodMinScale,
				maxScale = StaticMembers.config.TimberwoodMaxScale,
				tolerateCold = true
			}
		};
	}

	internal static List<PrefabDB> GenerateCropRefs()
	{
		bool enableCropOverrides = StaticMembers.config.EnableCropOverrides;
		return new List<PrefabDB>(14)
		{
			new PrefabDB
			{
				key = "sapling_barley",
				biome = GetAllowedCropBiomes(Heightmap.Biome.Plains),
				resourceCost = ((!enableCropOverrides) ? 1 : StaticMembers.config.BarleyCost),
				resourceReturn = (enableCropOverrides ? StaticMembers.config.BarleyReturn : 2)
			},
			new PrefabDB
			{
				key = "sapling_carrot",
				biome = GetAllowedCropBiomes(),
				resourceCost = ((!enableCropOverrides) ? 1 : StaticMembers.config.CarrotCost),
				resourceReturn = ((!enableCropOverrides) ? 1 : StaticMembers.config.CarrotReturn)
			},
			new PrefabDB
			{
				key = "sapling_flax",
				biome = GetAllowedCropBiomes(Heightmap.Biome.Plains),
				resourceCost = ((!enableCropOverrides) ? 1 : StaticMembers.config.FlaxCost),
				resourceReturn = (enableCropOverrides ? StaticMembers.config.FlaxReturn : 2)
			},
			new PrefabDB
			{
				key = "sapling_onion",
				biome = GetAllowedCropBiomes(),
				resourceCost = ((!enableCropOverrides) ? 1 : StaticMembers.config.OnionCost),
				resourceReturn = ((!enableCropOverrides) ? 1 : StaticMembers.config.OnionReturn)
			},
			new PrefabDB
			{
				key = "sapling_seedcarrot",
				biome = GetAllowedCropBiomes(),
				resourceCost = ((!enableCropOverrides) ? 1 : StaticMembers.config.SeedCarrotCost),
				resourceReturn = (enableCropOverrides ? StaticMembers.config.SeedCarrotReturn : 3)
			},
			new PrefabDB
			{
				key = "sapling_seedonion",
				biome = GetAllowedCropBiomes(),
				resourceCost = ((!enableCropOverrides) ? 1 : StaticMembers.config.SeedOnionCost),
				resourceReturn = (enableCropOverrides ? StaticMembers.config.SeedOnionReturn : 3)
			},
			new PrefabDB
			{
				key = "sapling_seedturnip",
				biome = GetAllowedCropBiomes(Heightmap.Biome.Meadows | Heightmap.Biome.Swamp | Heightmap.Biome.BlackForest | Heightmap.Biome.Plains | Heightmap.Biome.AshLands | Heightmap.Biome.Mistlands),
				resourceCost = ((!enableCropOverrides) ? 1 : StaticMembers.config.SeedTurnipCost),
				resourceReturn = (enableCropOverrides ? StaticMembers.config.SeedTurnipReturn : 3)
			},
			new PrefabDB
			{
				key = "sapling_turnip",
				biome = GetAllowedCropBiomes(Heightmap.Biome.Meadows | Heightmap.Biome.Swamp | Heightmap.Biome.BlackForest | Heightmap.Biome.Plains | Heightmap.Biome.AshLands | Heightmap.Biome.Mistlands),
				resourceCost = ((!enableCropOverrides) ? 1 : StaticMembers.config.TurnipCost),
				resourceReturn = ((!enableCropOverrides) ? 1 : StaticMembers.config.TurnipReturn)
			},
			new PrefabDB
			{
				key = "sapling_magecap",
				biome = GetAllowedCropBiomes(Heightmap.Biome.Mistlands),
				resourceCost = ((!enableCropOverrides) ? 1 : StaticMembers.config.MagecapCost),
				resourceReturn = ((!enableCropOverrides) ? 1 : StaticMembers.config.MagecapReturn),
				extraDrops = true
			},
			new PrefabDB
			{
				key = "sapling_jotunpuffs",
				biome = GetAllowedCropBiomes(Heightmap.Biome.Mistlands),
				resourceCost = ((!enableCropOverrides) ? 1 : StaticMembers.config.JotunPuffsCost),
				resourceReturn = ((!enableCropOverrides) ? 1 : StaticMembers.config.JotunPuffsReturn),
				extraDrops = true
			},
			new PrefabDB
			{
				key = "sapling_oat",
				biome = GetAllowedCropBiomes(),
				resourceCost = ((!enableCropOverrides) ? 1 : StaticMembers.config.OatCost),
				resourceReturn = (enableCropOverrides ? StaticMembers.config.OatReturn : 3)
			},
			new PrefabDB
			{
				key = "sapling_poteitr",
				biome = GetAllowedCropBiomes(),
				resourceCost = ((!enableCropOverrides) ? 1 : StaticMembers.config.PoteitrCost),
				resourceReturn = (enableCropOverrides ? StaticMembers.config.PoteitrReturn : 3)
			},
			new PrefabDB
			{
				key = "sapling_Kale",
				biome = GetAllowedCropBiomes(),
				resourceCost = ((!enableCropOverrides) ? 1 : StaticMembers.config.KaleCost),
				resourceReturn = (enableCropOverrides ? StaticMembers.config.KaleReturn : 3)
			},
			new PrefabDB
			{
				key = "sapling_seedkale",
				biome = GetAllowedCropBiomes(),
				resourceCost = ((!enableCropOverrides) ? 1 : StaticMembers.config.SeedKaleCost),
				resourceReturn = (enableCropOverrides ? StaticMembers.config.SeedKaleReturn : 3)
			}
		};
	}

	private static Heightmap.Biome GetAllowedCropBiomes(Heightmap.Biome vanillaBiomes = Heightmap.Biome.Meadows | Heightmap.Biome.BlackForest | Heightmap.Biome.Plains | Heightmap.Biome.AshLands)
	{
		if (!StaticMembers.config.EnforceBiomesVanilla)
		{
			return StaticMembers.AllBiomes;
		}
		return vanillaBiomes;
	}

	internal static List<ModdedPlantDB> GenerateCustomPlantRefs(List<GameObject> customPlants)
	{
		List<ModdedPlantDB> list = new List<ModdedPlantDB>();
		foreach (GameObject customPlant in customPlants)
		{
			Plant component = customPlant.GetComponent<Plant>();
			list.Add(new ModdedPlantDB
			{
				key = customPlant.name,
				biome = component.m_biome,
				tolerateCold = component.m_tolerateCold,
				tolerateHeat = component.m_tolerateHeat,
				minScale = component.m_minScale,
				maxScale = component.m_maxScale,
				growTime = component.m_growTime,
				growTimeMax = component.m_growTimeMax,
				growRadius = component.m_growRadius
			});
			StaticMembers.prefabRefs[customPlant.name] = customPlant;
		}
		return list;
	}
}
