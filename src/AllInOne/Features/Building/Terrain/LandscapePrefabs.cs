using System;
using Jotunn;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal class AddPrefabs
{
	public static EffectList buildHoe;

	public static EffectList buildCultivater;

	public static EffectList buildStone;

	public static EffectList pickablePick;

	public static EffectList pickablePlace;

	public static EffectList pickableHit;

	public static EffectList pickableDestroy;

	public static CustomPiece _customPiece;

	public static void LoadPrefabs()
	{
		AddFX();
		AddSmooth();
		AddFlatten();
		AddLower();
		AddRaise();
		AddCultivateSmooth();
		AddCultivateFlatten();
		AddHoePavedSmooth();
		AddHoePavedFlatten();
		AddHoeDirtPath();
		// Register all network prefabs before joining a world. The synchronized rules
		// control visibility, placement and cost after Jötunn resolves the item references.
		foreach (Action add in new Action[] { AddRamp, AddTerrace, AddRoad, AddWall, AddMoat, AddRiver })
		{
			try { add(); }
			catch (Exception error) { AllInOnePlugin.Log.LogError(string.Format("Failed to load Dirty Hoe component {0}. {1}", add.Method.Name, error)); }
		}
		AddResetTerrain();
		AddPaintDirt();
		AddPaintCultivate();
		AddPaintPaved();
		AddPaintGrass();
		AddPaintSnow();
		AddPlaceableStone();
		AddPlaceableRock01();
		AddPlaceableRock02();
		AddPlaceablePond("mm_place_pond_01", 20);
		AddPlaceablePond("mm_place_pond_02", 40);
		AddPlaceableFrog();
	}

	public static void AddFX()
	{
		GameObject prefab = PrefabManager.Cache.GetPrefab<GameObject>("sfx_build_hoe");
		GameObject prefab2 = PrefabManager.Cache.GetPrefab<GameObject>("sfx_build_cultivator");
		GameObject prefab3 = PrefabManager.Cache.GetPrefab<GameObject>("sfx_axe_hit");
		GameObject prefab4 = PrefabManager.Cache.GetPrefab<GameObject>("sfx_pickable_pick");
		GameObject prefab5 = PrefabManager.Cache.GetPrefab<GameObject>("vfx_pickable_pick");
		GameObject prefab6 = PrefabManager.Cache.GetPrefab<GameObject>("sfx_rock_hit");
		GameObject prefab7 = PrefabManager.Cache.GetPrefab<GameObject>("sfx_rock_destroyed");
		EffectList effectList = new EffectList();
		effectList.m_effectPrefabs = new EffectList.EffectData[1]
		{
			new EffectList.EffectData
			{
				m_prefab = prefab
			}
		};
		buildHoe = effectList;
		effectList = new EffectList();
		effectList.m_effectPrefabs = new EffectList.EffectData[1]
		{
			new EffectList.EffectData
			{
				m_prefab = prefab2
			}
		};
		buildCultivater = effectList;
		effectList = new EffectList();
		effectList.m_effectPrefabs = new EffectList.EffectData[1]
		{
			new EffectList.EffectData
			{
				m_prefab = prefab3
			}
		};
		buildStone = effectList;
		effectList = new EffectList();
		effectList.m_effectPrefabs = new EffectList.EffectData[2]
		{
			new EffectList.EffectData
			{
				m_prefab = prefab4
			},
			new EffectList.EffectData
			{
				m_prefab = prefab5
			}
		};
		pickablePick = effectList;
		effectList = new EffectList();
		effectList.m_effectPrefabs = new EffectList.EffectData[1]
		{
			new EffectList.EffectData
			{
				m_prefab = prefab3
			}
		};
		pickablePlace = effectList;
		effectList = new EffectList();
		effectList.m_effectPrefabs = new EffectList.EffectData[1]
		{
			new EffectList.EffectData
			{
				m_prefab = prefab6
			}
		};
		pickableHit = effectList;
		effectList = new EffectList();
		effectList.m_effectPrefabs = new EffectList.EffectData[1]
		{
			new EffectList.EffectData
			{
				m_prefab = prefab7
			}
		};
		pickableDestroy = effectList;
	}

	public static void AddSmooth()
	{
		GameObject gameObject = LandscapeTools.dirtyhoe.LoadAsset<GameObject>("mm_smooth");
		_customPiece = new CustomPiece(gameObject, fixReference: true, new PieceConfig
		{
			Description = "$piece_hoe_smooth_desc",
			PieceTable = "_DirtyHoePieceTable",
			Category = "Terrain"
		});
		gameObject.GetComponent<Piece>().m_placeEffect = buildHoe;
		PieceManager.Instance.AddPiece(_customPiece);
	}

	public static void AddFlatten()
	{
		GameObject gameObject = LandscapeTools.dirtyhoe.LoadAsset<GameObject>("mm_flatten");
		_customPiece = new CustomPiece(gameObject, fixReference: true, new PieceConfig
		{
			Description = "$piece_hoe_flatten_desc",
			PieceTable = "_DirtyHoePieceTable",
			Category = "Terrain"
		});
		gameObject.GetComponent<Piece>().m_placeEffect = buildHoe;
		if (LandscapeSettings.toolShape.Value == LandscapeSettings.Shape.Circle)
		{
			gameObject.GetComponent<TerrainOp>().m_settings.m_square = false;
		}
		else
		{
			gameObject.GetComponent<TerrainOp>().m_settings.m_square = true;
		}
		PieceManager.Instance.AddPiece(_customPiece);
	}

	public static void AddLower()
	{
		GameObject gameObject = LandscapeTools.dirtyhoe.LoadAsset<GameObject>("mm_lower");
		_customPiece = new CustomPiece(gameObject, fixReference: true, new PieceConfig
		{
			Description = "$piece_hoe_lower_desc",
			PieceTable = "_DirtyHoePieceTable",
			Category = "Terrain"
		});
		gameObject.GetComponent<Piece>().m_placeEffect = buildStone;
		PieceManager.Instance.AddPiece(_customPiece);
	}

	public static void AddRaise()
	{
		GameObject gameObject = LandscapeTools.dirtyhoe.LoadAsset<GameObject>("mm_raise");
		_customPiece = new CustomPiece(gameObject, fixReference: true, new PieceConfig
		{
			Description = "$piece_hoe_raise_desc",
			PieceTable = "_DirtyHoePieceTable",
			Category = "Terrain",
			Requirements = new RequirementConfig[1]
			{
				new RequirementConfig
				{
					Item = "Stone",
					Amount = 2
				}
			}
		});
		gameObject.GetComponent<Piece>().m_placeEffect = buildHoe;
		gameObject.GetComponent<TerrainOp>().m_settings.m_square = LandscapeSettings.raiseShape.Value == LandscapeSettings.Shape.Square;
		PieceManager.Instance.AddPiece(_customPiece);
	}

	public static void AddCultivateSmooth()
	{
		GameObject gameObject = LandscapeTools.dirtyhoe.LoadAsset<GameObject>("mm_cultivate_smooth");
		_customPiece = new CustomPiece(gameObject, fixReference: true, new PieceConfig
		{
			Description = "$piece_hoe_cultivate_smooth_desc",
			PieceTable = "_DirtyHoePieceTable",
			Category = "Terrain"
		});
		gameObject.GetComponent<Piece>().m_placeEffect = buildCultivater;
		PieceManager.Instance.AddPiece(_customPiece);
	}

	public static void AddCultivateFlatten()
	{
		GameObject gameObject = LandscapeTools.dirtyhoe.LoadAsset<GameObject>("mm_cultivate_flatten");
		_customPiece = new CustomPiece(gameObject, fixReference: true, new PieceConfig
		{
			Description = "$piece_hoe_cultivate_flatten_desc",
			PieceTable = "_DirtyHoePieceTable",
			Category = "Terrain"
		});
		gameObject.GetComponent<Piece>().m_placeEffect = buildCultivater;
		if (LandscapeSettings.toolShape.Value == LandscapeSettings.Shape.Circle)
		{
			gameObject.GetComponent<TerrainOp>().m_settings.m_square = false;
		}
		else
		{
			gameObject.GetComponent<TerrainOp>().m_settings.m_square = true;
		}
		PieceManager.Instance.AddPiece(_customPiece);
	}

	public static void AddHoePavedSmooth()
	{
		GameObject gameObject = LandscapeTools.dirtyhoe.LoadAsset<GameObject>("mm_paved_smooth");
		_customPiece = new CustomPiece(gameObject, fixReference: true, new PieceConfig
		{
			Description = "$piece_hoe_paved_smooth_desc",
			PieceTable = "_DirtyHoePieceTable",
			Category = "Terrain",
			Requirements = new RequirementConfig[1]
			{
				new RequirementConfig
				{
					Item = "Stone",
					Amount = 1
				}
			}
		});
		gameObject.GetComponent<Piece>().m_placeEffect = buildHoe;
		ApplyPavingStation(gameObject);
		PieceManager.Instance.AddPiece(_customPiece);
	}

	public static void AddHoePavedFlatten()
	{
		GameObject gameObject = LandscapeTools.dirtyhoe.LoadAsset<GameObject>("mm_paved_flatten");
		_customPiece = new CustomPiece(gameObject, fixReference: true, new PieceConfig
		{
			Description = "$piece_hoe_paved_flatten_desc",
			PieceTable = "_DirtyHoePieceTable",
			Category = "Terrain",
			Requirements = new RequirementConfig[1]
			{
				new RequirementConfig
				{
					Item = "Stone",
					Amount = 1
				}
			}
		});
		gameObject.GetComponent<Piece>().m_placeEffect = buildHoe;
		ApplyPavingStation(gameObject);
		if (LandscapeSettings.toolShape.Value == LandscapeSettings.Shape.Circle)
		{
			gameObject.GetComponent<TerrainOp>().m_settings.m_square = false;
		}
		else
		{
			gameObject.GetComponent<TerrainOp>().m_settings.m_square = true;
		}
		PieceManager.Instance.AddPiece(_customPiece);
	}

	public static void AddHoeDirtPath()
	{
		GameObject gameObject = LandscapeTools.dirtyhoe.LoadAsset<GameObject>("mm_dirt_path");
		_customPiece = new CustomPiece(gameObject, fixReference: true, new PieceConfig
		{
			Description = "$piece_hoe_path_desc",
			PieceTable = "_DirtyHoePieceTable",
			Category = "Terrain"
		});
		gameObject.GetComponent<Piece>().m_placeEffect = buildHoe;
		PieceManager.Instance.AddPiece(_customPiece);
	}

	public static void AddRamp()
	{
		PieceConfig pieceConfig = new PieceConfig
		{
			Name = "$piece_hoe_ramp",
			Description = "$piece_hoe_ramp_desc",
			PieceTable = "_DirtyHoePieceTable",
			Category = "Terrain",
			Icon = LoadIcon("mm_ramp", "ramp")
		};
		pieceConfig.Requirements = new RequirementConfig[1]
		{
			new RequirementConfig
			{
				Item = "Stone",
				Amount = 5
			}
		};
		CustomPiece customPiece = new CustomPiece("mm_ramp", "path", pieceConfig);
		GameObject piecePrefab = customPiece.PiecePrefab;
		StripTerrainComponents(piecePrefab);
		Piece component = piecePrefab.GetComponent<Piece>();
		component.m_placeEffect = buildHoe;
		PieceManager.Instance.AddPiece(customPiece);
	}

	public static void AddTerrace()
	{
		PieceConfig pieceConfig = new PieceConfig
		{
			Name = "$piece_hoe_terrace",
			Description = "$piece_hoe_terrace_desc",
			PieceTable = "_DirtyHoePieceTable",
			Category = "Terrain",
			Icon = LoadIcon("mm_terrace", "terrace")
		};
		pieceConfig.Requirements = new RequirementConfig[1]
		{
			new RequirementConfig
			{
				Item = "Stone",
				Amount = 5
			}
		};
		CustomPiece customPiece = new CustomPiece("mm_terrace", "path", pieceConfig);
		StripTerrainComponents(customPiece.PiecePrefab);
		Piece component = customPiece.PiecePrefab.GetComponent<Piece>();
		component.m_placeEffect = buildHoe;
		PieceManager.Instance.AddPiece(customPiece);
	}

	public static void AddRoad()
	{
		PieceConfig pieceConfig = new PieceConfig
		{
			Name = "$piece_hoe_road",
			Description = "$piece_hoe_road_desc",
			PieceTable = "_DirtyHoePieceTable",
			Category = "Terrain",
			Icon = LoadIcon("mm_roadway", "road")
		};
		pieceConfig.Requirements = new RequirementConfig[1]
		{
			new RequirementConfig
			{
				Item = "Stone",
				Amount = 10
			}
		};
		CustomPiece customPiece = new CustomPiece("mm_road", "path", pieceConfig);
		StripTerrainComponents(customPiece.PiecePrefab);
		Piece component = customPiece.PiecePrefab.GetComponent<Piece>();
		component.m_placeEffect = buildHoe;
		PieceManager.Instance.AddPiece(customPiece);
	}

	public static void AddWall()
	{
		PieceConfig pieceConfig = new PieceConfig
		{
			Name = "$piece_hoe_wall",
			Description = "$piece_hoe_wall_desc",
			PieceTable = "_DirtyHoePieceTable",
			Category = "Terrain",
			Icon = LoadIcon("mm_wall", "wall")
		};
		pieceConfig.Requirements = new RequirementConfig[1]
		{
			new RequirementConfig
			{
				Item = "Stone",
				Amount = 10
			}
		};
		CustomPiece customPiece = new CustomPiece("mm_wall", "path", pieceConfig);
		StripTerrainComponents(customPiece.PiecePrefab);
		Piece component = customPiece.PiecePrefab.GetComponent<Piece>();
		component.m_placeEffect = buildHoe;
		PieceManager.Instance.AddPiece(customPiece);
	}

	public static void AddMoat()
	{
		PieceConfig pieceConfig = new PieceConfig
		{
			Name = "$piece_hoe_moat",
			Description = "$piece_hoe_moat_desc",
			PieceTable = "_DirtyHoePieceTable",
			Category = "Terrain",
			Icon = LoadIcon("mm_moat", "moat")
		};
		CustomPiece customPiece = new CustomPiece("mm_moat", "path", pieceConfig);
		StripTerrainComponents(customPiece.PiecePrefab);
		Piece component = customPiece.PiecePrefab.GetComponent<Piece>();
		component.m_placeEffect = buildHoe;
		component.m_resources = new Piece.Requirement[0];
		PieceManager.Instance.AddPiece(customPiece);
		RiverSection.Setup();
	}

	public static void AddRiver()
	{
		PieceConfig pieceConfig = new PieceConfig
		{
			Name = "$piece_hoe_river",
			Description = "$piece_hoe_river_desc",
			PieceTable = "_DirtyHoePieceTable",
			Category = "Terrain",
			Icon = LoadIcon("mm_river", "river")
		};
		CustomPiece customPiece = new CustomPiece("mm_river", "path", pieceConfig);
		StripTerrainComponents(customPiece.PiecePrefab);
		Piece component = customPiece.PiecePrefab.GetComponent<Piece>();
		component.m_placeEffect = buildHoe;
		component.m_resources = new Piece.Requirement[0];
		PieceManager.Instance.AddPiece(customPiece);
		RiverSection.Setup();
	}

	private static void StripTerrainComponents(GameObject prefab)
	{
		TerrainOp[] components = prefab.GetComponents<TerrainOp>();
		for (int i = 0; i < components.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(components[i]);
		}
		TerrainModifier[] components2 = prefab.GetComponents<TerrainModifier>();
		for (int i = 0; i < components2.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(components2[i]);
		}
		ZNetView[] components3 = prefab.GetComponents<ZNetView>();
		for (int i = 0; i < components3.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(components3[i]);
		}
	}

	public static void AddResetTerrain()
	{
		GameObject prefab = LandscapeTools.dirtyhoe.LoadAsset<GameObject>("mm_smooth");
		GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab("mm_reset_terrain", prefab);
		TerrainOP_Registry_Patches.AddOurName("mm_reset_terrain");
		Sprite sprite = LandscapeTools.LoadBundleIcon("mm_reset_terrain");
		if (sprite == null)
		{
			AllInOnePlugin.Log.LogWarning("Could not find the reset terrain icon \"mm_reset_terrain\" in the asset bundle; it will use the smooth icon.");
		}
		_customPiece = new CustomPiece(gameObject, fixReference: true, new PieceConfig
		{
			Name = "$piece_hoe_reset_terrain",
			Description = "$piece_hoe_reset_terrain_desc",
			PieceTable = "_DirtyHoePieceTable",
			Category = "Terrain",
			Icon = sprite
		});
		Piece component = gameObject.GetComponent<Piece>();
		component.m_placeEffect = buildHoe;
		component.m_resources = new Piece.Requirement[0];
		PieceManager.Instance.AddPiece(_customPiece);
	}

	public static void AddPaintDirt()
	{
		GameObject gameObject = LandscapeTools.dirtyhoe.LoadAsset<GameObject>("mm_paint_dirt");
		_customPiece = new CustomPiece(gameObject, fixReference: true, new PieceConfig
		{
			Description = "$piece_hoe_paint_dirt_desc",
			PieceTable = "_DirtyHoePieceTable",
			Category = "Paint"
		});
		gameObject.GetComponent<Piece>().m_placeEffect = buildCultivater;
		PieceManager.Instance.AddPiece(_customPiece);
	}

	public static void AddPaintCultivate()
	{
		GameObject gameObject = LandscapeTools.dirtyhoe.LoadAsset<GameObject>("mm_paint_cultivate");
		_customPiece = new CustomPiece(gameObject, fixReference: true, new PieceConfig
		{
			Description = "$piece_hoe_paint_cultivate_desc",
			PieceTable = "_DirtyHoePieceTable",
			Category = "Paint"
		});
		gameObject.GetComponent<Piece>().m_placeEffect = buildCultivater;
		PieceManager.Instance.AddPiece(_customPiece);
	}

	public static void AddPaintPaved()
	{
		GameObject gameObject = LandscapeTools.dirtyhoe.LoadAsset<GameObject>("mm_paint_paved");
		_customPiece = new CustomPiece(gameObject, fixReference: true, new PieceConfig
		{
			Description = "$piece_hoe_paint_paved_desc",
			PieceTable = "_DirtyHoePieceTable",
			Category = "Paint",
			Requirements = new RequirementConfig[1]
			{
				new RequirementConfig
				{
					Item = "Stone",
					Amount = 1
				}
			}
		});
		gameObject.GetComponent<Piece>().m_placeEffect = buildCultivater;
		ApplyPavingStation(gameObject);
		PieceManager.Instance.AddPiece(_customPiece);
	}

	public static void AddPaintGrass()
	{
		GameObject gameObject = LandscapeTools.dirtyhoe.LoadAsset<GameObject>("mm_paint_grass");
		_customPiece = new CustomPiece(gameObject, fixReference: true, new PieceConfig
		{
			Description = "$piece_hoe_paint_grass_desc",
			PieceTable = "_DirtyHoePieceTable",
			Category = "Paint"
		});
		gameObject.GetComponent<Piece>().m_placeEffect = buildCultivater;
		PieceManager.Instance.AddPiece(_customPiece);
	}

	public static void AddPaintSnow()
	{
		GameObject gameObject = LandscapeTools.dirtyhoe.LoadAsset<GameObject>("mm_paint_snow");
		TerrainOp[] components = gameObject.GetComponents<TerrainOp>();
		for (int i = 0; i < components.Length; i++)
		{
			components[i].m_settings.m_paintType = TerrainModifier.PaintType.DeepSnow;
		}
		_customPiece = new CustomPiece(gameObject, fixReference: true, new PieceConfig
		{
			Description = "$piece_hoe_paint_snow_desc",
			PieceTable = "_DirtyHoePieceTable",
			Category = "Paint"
		});
		gameObject.GetComponent<Piece>().m_placeEffect = buildCultivater;
		gameObject.GetComponent<Piece>().m_onlyInBiome = Heightmap.Biome.Mountain | Heightmap.Biome.DeepNorth;
		PieceManager.Instance.AddPiece(_customPiece);
	}

	public static void AddPlaceableStone()
	{
		GameObject gameObject = LandscapeTools.dirtyhoe.LoadAsset<GameObject>("mm_place_stone");
		_customPiece = new CustomPiece(gameObject, fixReference: true, new PieceConfig
		{
			PieceTable = "_DirtyHoePieceTable",
			Category = "Landscaping",
			Requirements = new RequirementConfig[1]
			{
				new RequirementConfig
				{
					Item = "Stone",
					Amount = 1
				}
			}
		});
		LandscapeScale.EnableScaleSync(gameObject);
		gameObject.GetComponent<Pickable>().m_pickEffector = pickablePick;
		WearNTear component = gameObject.GetComponent<WearNTear>();
		component.m_destroyedEffect = pickableDestroy;
		component.m_hitEffect = pickableHit;
		gameObject.GetComponent<Piece>().m_placeEffect = pickablePlace;
		ApplyPavingStation(gameObject);
		PieceManager.Instance.AddPiece(_customPiece);
	}

	public static void AddPlaceableRock01()
	{
		GameObject gameObject = LandscapeTools.dirtyhoe.LoadAsset<GameObject>("mm_place_rock_01");
		_customPiece = new CustomPiece(gameObject, fixReference: true, new PieceConfig
		{
			PieceTable = "_DirtyHoePieceTable",
			Category = "Landscaping",
			Requirements = new RequirementConfig[1]
			{
				new RequirementConfig
				{
					Item = "Stone",
					Amount = 10
				}
			}
		});
		MakePersistent(gameObject);
		LandscapeScale.EnableScaleSync(gameObject);
		Destructible component = gameObject.GetComponent<Destructible>();
		component.m_destroyedEffect = pickableDestroy;
		component.m_hitEffect = pickableHit;
		gameObject.GetComponent<Piece>().m_placeEffect = pickablePlace;
		ApplyPavingStation(gameObject);
		PieceManager.Instance.AddPiece(_customPiece);
	}

	public static void AddPlaceableRock02()
	{
		GameObject prefab = PrefabManager.Cache.GetPrefab<GameObject>("Rock_3_frac");
		GameObject gameObject = LandscapeTools.dirtyhoe.LoadAsset<GameObject>("mm_place_rock_02");
		_customPiece = new CustomPiece(gameObject, fixReference: true, new PieceConfig
		{
			PieceTable = "_DirtyHoePieceTable",
			Category = "Landscaping",
			Requirements = new RequirementConfig[1]
			{
				new RequirementConfig
				{
					Item = "Stone",
					Amount = 25
				}
			}
		});
		MakePersistent(gameObject);
		LandscapeScale.EnableScaleSync(gameObject);
		gameObject.GetComponent<Destructible>().m_spawnWhenDestroyed = prefab;
		gameObject.GetComponent<Piece>().m_placeEffect = pickablePlace;
		ApplyPavingStation(gameObject);
		PieceManager.Instance.AddPiece(_customPiece);
	}

	public static void AddPlaceablePond(string prefabName, int stoneCost)
	{
		GameObject gameObject = LandscapeTools.dirtyhoe.LoadAsset<GameObject>(prefabName);
		if (gameObject == null)
		{
			AllInOnePlugin.Log.LogWarning("Could not find the pond \"" + prefabName + "\" in the asset bundle.");
			return;
		}
		_customPiece = new CustomPiece(gameObject, fixReference: true, new PieceConfig
		{
			PieceTable = "_DirtyHoePieceTable",
			Category = "Landscaping",
			Requirements = new RequirementConfig[1]
			{
				new RequirementConfig
				{
					Item = "Stone",
					Amount = stoneCost
				}
			}
		});
		WearNTear component = gameObject.GetComponent<WearNTear>();
		component.m_destroyedEffect = pickableDestroy;
		component.m_hitEffect = pickableHit;
		gameObject.GetComponent<Piece>().m_placeEffect = buildStone;
		PondWater.Setup(gameObject);
		ApplyPavingStation(gameObject);
		PieceManager.Instance.AddPiece(_customPiece);
	}

	public static void AddPlaceableFrog()
	{
		GameObject gameObject = LandscapeTools.dirtyhoe.LoadAsset<GameObject>("mm_pond_frog");
		if (gameObject == null)
		{
			AllInOnePlugin.Log.LogWarning("Could not find the frog \"mm_pond_frog\" in the asset bundle.");
			return;
		}
		PondFrog.AddCollider(gameObject);
		PondFrog.AddVolume(gameObject);
		Sprite icon = PondFrog.Icon(gameObject);
		_customPiece = new CustomPiece(gameObject, fixReference: true, new PieceConfig
		{
			PieceTable = "_DirtyHoePieceTable",
			Category = "Landscaping",
			Icon = icon,
			Requirements = new RequirementConfig[1]
			{
				new RequirementConfig
				{
					Item = "GreydwarfEye",
					Amount = 1
				}
			}
		});
		gameObject.GetComponent<WearNTear>().m_destroyedEffect = pickablePick;
		gameObject.GetComponent<Piece>().m_placeEffect = pickablePick;
		PieceManager.Instance.AddPiece(_customPiece);
	}

	private static void MakePersistent(GameObject prefab)
	{
		ZNetView component = prefab.GetComponent<ZNetView>();
		if (component != null)
		{
			component.m_persistent = true;
		}
	}

	public static void ApplyPavingStation(GameObject prefab)
	{
		Piece piece = ((prefab == null) ? null : prefab.GetComponent<Piece>());
		if (!(piece == null))
		{
			piece.m_craftingStation = (LandscapeSettings.needWorkbench.Value ? Stonecutter() : null);
		}
	}

	private static CraftingStation Stonecutter()
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab("piece_stonecutter");
		if (!(prefab != null))
		{
			return null;
		}
		return prefab.GetComponent<CraftingStation>();
	}

	private static Sprite LoadIcon(string assetName, string pieceKind)
	{
		Sprite sprite = LandscapeTools.LoadBundleIcon(assetName);
		if (sprite == null)
		{
			AllInOnePlugin.Log.LogWarning("Could not find the " + pieceKind + " icon \"" + assetName + "\" in the asset bundle; the " + pieceKind + " will use the path icon.");
		}
		return sprite;
	}
}
