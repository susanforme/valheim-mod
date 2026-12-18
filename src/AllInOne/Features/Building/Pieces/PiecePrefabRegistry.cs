// Adapted from More Vanilla Build Prefabs 1.7.3 by Searica.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Jotunn.Configs;
using Jotunn.Managers;
using BuildingPieces.Extensions;
using BuildingPieces.PieceManagement;
using UnityEngine;
using PackSettings = AllInOne.Settings;

namespace BuildingPieces.PrefabManagement
{
	internal class IconManager : MonoBehaviour
	{
		private static readonly HashSet<string> DoNotCacheIcon = new HashSet<string> { "portal", "dvergrprops_wood_floor", "dvergrprops_wood_stair" };

		private static GameObject _gameObject;

		private static IconManager _instance;
		private static readonly HashSet<GameObject> Rendered = new();
		internal static bool NeedsResume { get; private set; }
		internal static void Resume()
		{
			NeedsResume = false;
			Instance.GeneratePrefabIcons(PiecePrefabRegistry.EligiblePrefabMap.Values.Where(item => item && !Rendered.Contains(item)));
		}

		internal static IconManager Instance => CreateInstance();

		internal static bool ShouldCacheIcon(string name)
		{
			return !DoNotCacheIcon.Contains(name);
		}

		private static IconManager CreateInstance()
		{
			if (_gameObject == null)
			{
				_gameObject = new GameObject();
				UnityEngine.Object.DontDestroyOnLoad(_gameObject);
			}
			if (_instance == null)
			{
				_instance = _gameObject.AddComponent<IconManager>();
			}
			return _instance;
		}

		internal static void Stop()
		{
			if (_instance) _instance.StopAllCoroutines();
			NeedsResume = Rendered.Count < PiecePrefabRegistry.EligiblePrefabMap.Count;
		}

		public void GeneratePrefabIcons(IEnumerable<GameObject> prefabs)
		{
			StartCoroutine(RenderCoroutine(prefabs));
		}

		private IEnumerator RenderCoroutine(IEnumerable<GameObject> gameObjects)
		{
			foreach (GameObject gameObject2 in gameObjects)
			{
				if (!gameObject2)
				{
					Log.LogWarning("Null prefab, cannot render icon");
					continue;
				}
				if (!gameObject2.TryGetComponent<Piece>(out var piece))
				{
					Log.LogWarning("Null piece, cannot render icon");
					continue;
				}
				Sprite result = GenerateObjectIcon(gameObject2);
				yield return new WaitForEndOfFrame();
				if (!piece) continue;
				if (result == null)
				{
					PickableItem.RandomItem[] array = piece.GetComponent<PickableItem>()?.m_randomItemPrefabs;
					if (array != null && array.Length != 0)
					{
						GameObject gameObject = array[0].m_itemPrefab?.gameObject;
						if (gameObject != null)
						{
							result = GenerateObjectIcon(gameObject);
							yield return new WaitForEndOfFrame();
						}
					}
				}
				if (piece && result) piece.m_icon = result;
				Rendered.Add(gameObject2);
				piece = null;
			}
			AllInOne.BuildingCatalog.IconsChanged();
		}

		private static Sprite GenerateObjectIcon(GameObject obj)
		{
			Jotunn.Managers.RenderManager.RenderRequest renderRequest = new Jotunn.Managers.RenderManager.RenderRequest(obj)
			{
				Rotation = Jotunn.Managers.RenderManager.IsometricRotation,
				UseCache = ShouldCacheIcon(obj.name)
			};
			return Jotunn.Managers.RenderManager.Instance.Render(renderRequest);
		}
	}
	internal static class PiecePrefabRegistry
	{
		internal static readonly Dictionary<string, Piece.Requirement[]> VanillaPieceResources = new Dictionary<string, Piece.Requirement[]>();

		private static readonly Dictionary<string, bool> DefaultRemoveSettings = new Dictionary<string, bool>();

		private static readonly HashSet<string> AddedPieceComponent = new HashSet<string>();

		internal static readonly Dictionary<string, GameObject> EligiblePrefabMap = new Dictionary<string, GameObject>();

		// Flora can initialize after the building catalog on a joining client.
		// Reserve its prefabs even before the cultivator table has been populated.
		private static readonly HashSet<string> IgnorePlantEverything = new(StringComparer.Ordinal);

		private static readonly HashSet<string> IgnoredPrefabs = new HashSet<string>
		{
			"Morkhalla_Stonepile", "SnowFirTree 2", "Player", "Valkyrie", "Valkyrie_End", "HelmetOdin", "CapeOdin", "CastleKit_pot03", "Ravens", "TERRAIN_TEST",
			"PlaceMarker", "Circle_section", "guard_stone_test", "odin", "dvergrprops_wood_stake", "Flies", "Pickable_DvergerThing", "demister_ball", "CargoCrate", "SunkenKit_int_towerwall_LOD",
			"fuling_turret", "dragoneggcup", "FishingRodFloat", "Pickable_RandomFood", "horizontal_web", "tolroko_flyer", "turf_roof_wall", "Pickable_Item", "Pickable_Barley_Wild", "Pickable_Flax_Wild",
			"Pickable_DolmenTreasure", "fenrirhide_hanging_door", "TreasureChest_blackforest", "TreasureChest_heath", "TreasureChest_heath_hildir", "TreasureChest_heath_hildir", "TreasureChest_meadows", "TreasureChest_meadows_buried", "TreasureChest_mountains", "TreasureChest_swamp",
			"shipwreck_karve_chest", "loot_chest_wood", "TreasureChest_deepnorth_village", "TreasureChest_meadows_01", "TreasureChest_meadows_02", "TreasureChest_meadows_combat", "TreasureChest_memorial_buried", "shipwreck_vikingship_chest", "TreasureChest_forestcrypt", "stonechest",
			"TreasureChest_plains_stone", "TreasureChest_mountaincave_hildir", "TreasureChest_plainsfortress_hildir", "TreasureChest_forestcrypt_hildir", "CastleKit_brazier", "CastleKit_groundtorch_unlit", "CastleKit_metal_groundtorch_unlit", "dvergrprops_lantern", "dvergrprops_crate_ashlands", "Charredfortress_LOD"
		};

		internal static bool TryGetVanillaPieceResources(GameObject gameObject, out Piece.Requirement[] defaultResources)
		{
			if (VanillaPieceResources.TryGetValue(gameObject.GetPrefabName(), out defaultResources))
			{
				return true;
			}
			defaultResources = null;
			return false;
		}

		internal static bool TryGetDefaultRemoveSettings(GameObject gameObject, out bool canRemove)
		{
			if (DefaultRemoveSettings.TryGetValue(gameObject.GetPrefabName(), out canRemove))
			{
				return true;
			}
			canRemove = false;
			return false;
		}

		public static bool IsCreativeModePiece(Piece piece)
		{
			if (IsManaged(piece) && PrefabConfigManager.TryGetPrefabConfig(piece.gameObject, out var prefabConfig, checkIfBound: true))
			{
				return prefabConfig.Rule.CreativeMode;
			}
			return false;
		}

		public static bool IsManaged(UnityEngine.Component component)
		{
			return EligiblePrefabMap.ContainsKey(component.gameObject.GetPrefabName());
		}

		public static bool IsManaged(GameObject gameObject)
		{
			return EligiblePrefabMap.ContainsKey(gameObject.GetPrefabName());
		}

		public static bool IsManaged(string name)
		{
			return EligiblePrefabMap.ContainsKey(name);
		}

		public static bool AddedPieceComponentTo(GameObject gameObject)
		{
			return AddedPieceComponent.Contains(gameObject.GetPrefabName());
		}

		public static bool AddedPieceComponentTo(string name)
		{
			return AddedPieceComponent.Contains(name);
		}

		public static bool AddedPieceComponentTo(UnityEngine.Component component)
		{
			return AddedPieceComponent.Contains(component.gameObject.GetPrefabName());
		}

		public static void Initialize()
		{
			InitEligiblePrefabs();
			Log.LogInfo("Initializing default pieces");
			Sprite prefab = PackSettings.Dedicated ? null : PrefabManager.Cache.GetPrefab<Sprite>("mapicon_hildir1");
			foreach (KeyValuePair<string, GameObject> item in EligiblePrefabMap.OrderBy((KeyValuePair<string, GameObject> x) => x.Key))
			{
				Piece piece = InitPieceComponent(item.Value, prefab);
				PrefabConfigManager.BindPrefabConfig(item.Value, piece);
				UpdateDefaultRemoveSettings(piece);
			}
			Log.LogDebug("Initializing default icons");
			if (!PackSettings.Dedicated) IconManager.Instance.GeneratePrefabIcons(EligiblePrefabMap.Values);
		}

		private static void InitEligiblePrefabs()
		{
			Log.LogInfo("Initializing prefabs");
			IgnorePlantEverything.Clear();
			foreach (var plant in AllInOne.Flora.StaticContent.BuiltInPieces(includeOptional: true))
				IgnorePlantEverything.Add(plant.key);
			foreach (var plant in AllInOne.Flora.StaticMembers.deserializedExtraResources)
				IgnorePlantEverything.Add(plant.prefabName);
			HashSet<string> existingBuildablePrefabs = GetExistingBuildablePrefabs();
			foreach (GameObject prefab in ZNetScene.instance.m_prefabs.ToArray())
			{
				if (prefab && prefab.IsRootPrefab() && GetEligiblePrefab(prefab, out var result) && !EligiblePrefabMap.ContainsKey(result.name) && !existingBuildablePrefabs.Contains(result.name) && EnsureNoDuplicateZNetView(result))
				{
					EligiblePrefabMap.Add(result.name, result);
					UpdateVanillaResources(result);
					try
					{
						PrefabPatcher.PatchPrefabIfNeeded(result);
					}
					catch (Exception arg)
					{
						Log.LogWarning($"Failed to patch prefab {result.name}: {arg}");
					}
				}
			}
			Log.LogInfo($"Found {EligiblePrefabMap.Count} prefabs");
		}

		private static HashSet<string> GetExistingBuildablePrefabs()
		{
			return UnityEngine.Resources.FindObjectsOfTypeAll<PieceTable>().Where(t => t && t.m_pieces != null)
				.SelectMany(table => table.m_pieces).Where(piece => piece).Select(piece => piece.name).ToHashSet();
		}

		private static bool EnsureNoDuplicateZNetView(GameObject prefab)
		{
			if (!prefab)
			{
				return false;
			}
			ZNetView[] components = prefab.GetComponents<ZNetView>();
			if (components == null)
			{
				return true;
			}
			for (int i = 1; i < components.Length; i++)
			{
				UnityEngine.Object.DestroyImmediate(components[i]);
			}
			return components.Length <= 1;
		}

		private static void UpdateVanillaResources(GameObject prefab)
		{
			if (prefab.TryGetComponent<Piece>(out var component) && component.m_resources != null)
			{
				VanillaPieceResources.Add(prefab.name, component.m_resources);
			}
			else
			{
				VanillaPieceResources.Add(prefab.name, Array.Empty<Piece.Requirement>());
			}
		}

		private static void UpdateDefaultRemoveSettings(Piece piece)
		{
			if (!DefaultRemoveSettings.ContainsKey(piece.name))
			{
				DefaultRemoveSettings.Add(piece.name, piece.m_canBeRemoved);
			}
		}

		internal static Piece InitPieceComponent(GameObject prefab, Sprite defaultIcon)
		{
			if (!prefab.TryGetComponent<Piece>(out var component))
			{
				component = prefab.AddComponent<Piece>();
				component.enabled = false;
				component.m_enabled = false;
				component.m_name = prefab.name;
				component.m_groundOnly = false;
				component.m_groundPiece = false;
				component.m_cultivatedGroundOnly = false;
				component.m_waterPiece = (bool)component.GetComponent<Floating>() || (bool)component.GetComponent<Ship>();
				component.m_noInWater = false;
				component.m_notOnWood = false;
				component.m_notOnTiltingSurface = false;
				component.m_inCeilingOnly = false;
				component.m_notOnFloor = false;
				component.m_onlyInTeleportArea = false;
				component.m_allowedInDungeons = false;
				component.m_clipEverything = false;
				component.m_clipGround = false;
				component.m_allowRotatedOverlap = true;
				component.m_repairPiece = false;
				component.m_onlyInBiome = Heightmap.Biome.None;
				component.m_randomTarget = false;
				component.m_canBeRemoved = false;
				component.m_usage = UsageTagManager.GetPieceUsage(prefab);
				AddedPieceComponent.Add(prefab.GetPrefabName());
				Log.LogDebug("Created Piece component for: " + prefab.name);
			}
			if (component.m_icon == null)
			{
				component.m_icon = defaultIcon;
			}
			if (component.m_usage == (Piece.UsageTagFlags)0)
			{
				component.m_usage = UsageTagManager.GetPieceUsage(prefab);
			}
			return component;
		}

		private static bool GetEligiblePrefab(GameObject prefab, out GameObject result)
		{
			if (ShouldIgnorePrefab(prefab))
			{
				result = null;
				return false;
			}
			if (IgnorePlantEverything.Contains(prefab.name))
			{
				result = null;
				return false;
			}
			if (PrefabConfigManager.TryGetPrefabConfig(prefab.name, out var prefabConfig) && !string.IsNullOrWhiteSpace(prefabConfig.SpawnOnDestroyed))
			{
				result = prefab;
				return true;
			}
			if (prefab.TryGetComponent<Destructible>(out var component) && (bool)component.m_spawnWhenDestroyed && component.m_spawnWhenDestroyed.IsRootPrefab() && component.m_spawnWhenDestroyed.TryGetComponent<MineRock5>(out var component2))
			{
				if (!IsValidMineRock5(component2))
				{
					result = null;
					return false;
				}
				result = component.m_spawnWhenDestroyed;
				return true;
			}
			if (prefab.TryGetComponent<MineRock5>(out var component3) && !IsValidMineRock5(component3))
			{
				result = null;
				return false;
			}
			result = prefab;
			return true;
		}

		private static bool IsValidMineRock5(MineRock5 mineRock5)
		{
			if ((bool)mineRock5)
			{
				return mineRock5.GetComponentsInChildren<Collider>().Length >= 1;
			}
			return false;
		}

		private static bool ShouldIgnorePrefab(GameObject prefab)
		{
			if (IgnoredPrefabs.Contains(prefab.name))
			{
				return true;
			}
			if ((bool)prefab.GetComponent<Projectile>() || (bool)prefab.GetComponent<Humanoid>() || (bool)prefab.GetComponent<AnimalAI>() || (bool)prefab.GetComponent<Character>() || (bool)prefab.GetComponent<CreatureSpawner>() || (bool)prefab.GetComponent<Fish>() || (bool)prefab.GetComponent<RandomFlyingBird>() || (bool)prefab.GetComponent<MusicLocation>() || (bool)prefab.GetComponent<Aoe>() || (bool)prefab.GetComponent<ItemDrop>() || (bool)prefab.GetComponent<DungeonGenerator>() || (bool)prefab.GetComponent<TerrainModifier>() || (bool)prefab.GetComponent<EventZone>() || (bool)prefab.GetComponent<LocationProxy>() || (bool)prefab.GetComponent<LootSpawner>() || (bool)prefab.GetComponent<Mister>() || (bool)prefab.GetComponent<Ragdoll>() || (bool)prefab.GetComponent<MineRock5>() || (bool)prefab.GetComponent<TombStone>() || (bool)prefab.GetComponent<LiquidVolume>() || (bool)prefab.GetComponent<Gibber>() || (bool)prefab.GetComponent<ShipConstructor>() || (bool)prefab.GetComponent<TriggerSpawner>() || (bool)prefab.GetComponent<TeleportAbility>() || (bool)prefab.GetComponent<Trader>() || (bool)prefab.GetComponent<Aoe>() || (bool)prefab.GetComponent<CamShaker>() || prefab.name.StartsWith("_") || prefab.name.StartsWith("OLD_") || prefab.name.EndsWith("OLD") || prefab.name.EndsWith("_old") || prefab.name.StartsWith("vfx_") || prefab.name.StartsWith("sfx_") || prefab.name.StartsWith("fx_") || prefab.name.Contains("Random") || prefab.name.Contains("random") || prefab.name.EndsWith("_test"))
			{
				return true;
			}
			if (prefab.name.StartsWith("BBH_") || prefab.name.StartsWith("rrr_") || prefab.name.StartsWith("CLLC_"))
			{
				return true;
			}
			return false;
		}

		public static void ApplyPrefabConfigSettings()
		{
			foreach (KeyValuePair<string, GameObject> item in EligiblePrefabMap)
			{
				if (!item.Value)
				{
					Log.LogWarning("Prefab " + item.Key + " is null!");
					continue;
				}
				if (!PrefabConfigManager.TryGetPrefabConfig(item.Key, out var prefabConfig, checkIfBound: true))
				{
					Log.LogWarning("Prefab " + item.Key + " does not have a valid config!");
					continue;
				}
				Piece piece = prefabConfig.Piece;
				prefabConfig.ResourcesAvailable = true;
				piece.m_resources = PieceReqsManager.ConfigurePieceRequirements(prefabConfig);
				piece.m_enabled = PieceCatalog.Enabled(prefabConfig, PrefabAuthority.LocalAdmin);
				prefabConfig.RestoreComfort();
				if (PieceCatalog.ComfortPatchesEnabled) PrefabPatcher.ApplyComfortPatches(item.Value);
				piece.m_name = prefabConfig.PieceName ?? prefabConfig.Name;
				piece.m_description = PieceNameManager.GetPieceDescription(prefabConfig);
				SetCanBeRemoved(piece);
				piece.m_allowedInDungeons = prefabConfig.Rule.AllowedInDungeons;
				piece.m_clipEverything = prefabConfig.Rule.ClipEverything;
				piece.m_clipGround = prefabConfig.Rule.ClipGround;
				piece.m_category = PieceCategoryManager.GetPieceCategory(prefabConfig.Rule.Category);
				piece.m_craftingStation = GetCraftingStation(prefabConfig.Rule.CraftingStation);
				if (prefabConfig._comfortGroup.HasValue)
				{
					piece.m_comfortGroup = prefabConfig._comfortGroup.Value;
				}
				SfxManager.FixPlacementSfx(piece);
			}
		}

		private static void SetCanBeRemoved(Piece piece)
		{
			bool canRemove;
			if (AddedPieceComponentTo(piece) || IsNonRemovablePiece(piece))
			{
				piece.m_canBeRemoved = false;
			}
			else if (TryGetDefaultRemoveSettings(piece.gameObject, out canRemove))
			{
				piece.m_canBeRemoved = canRemove;
			}
			else
			{
				Log.LogWarning("Could not find remove settings for " + piece.name);
			}
		}

		internal static bool IsNonRemovablePiece(Piece piece)
		{
			if (!IsCreativeModePiece(piece) && !piece.GetComponent<Ship>())
			{
				return piece.GetComponent<Vagon>();
			}
			return true;
		}

		private static CraftingStation GetCraftingStation(string name)
		{
			string internalName = CraftingStations.GetInternalName(name);
			if (!string.IsNullOrEmpty(internalName) && ZNetScene.instance.m_namedPrefabs.TryGetValue(internalName.GetStableHashCode(), out var value) && (bool)value)
			{
				return value.GetComponent<CraftingStation>();
			}
			return null;
		}
	}
}
