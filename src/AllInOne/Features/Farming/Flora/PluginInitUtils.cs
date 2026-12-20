// Adapted from PlantEverything 1.21.4 by Advize. See Modules.md for provenance.
using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;
using SoftReferenceableAssets;
using UnityEngine;

namespace AllInOne.Flora;

internal static class PluginInitUtils
{
	internal static void InitPrefabRefs()
	{
		StaticMembers.Dbgl("InitPrefabRefs");
		if (StaticMembers.prefabRefs.Count > 0)
		{
			return;
		}
		Dictionary<string, AssetID> allAssetPathsInBundleMappedToAssetID = Runtime.GetAllAssetPathsInBundleMappedToAssetID();
		bool flag = false;
		StaticContent.VanillaPrefabRefs.ForEach(delegate(string s)
		{
			StaticMembers.prefabRefs.Add(s, null);
		});
		StaticContent.VanillaPrefabRefs.Clear();
		StaticMembers.deserializedExtraResources.ForEach(delegate(ExtraResource er)
		{
			StaticMembers.prefabRefs[er.prefabName] = null;
		});
		foreach (string key2 in allAssetPathsInBundleMappedToAssetID.Keys)
		{
			if (!key2.EndsWith(".prefab", StringComparison.Ordinal))
			{
				continue;
			}
			string key = key2.Split(new char[1] { '/' }).Last().Replace(".prefab", "");
			if (StaticMembers.prefabRefs.ContainsKey(key))
			{
				SoftReference<GameObject> softReference = new SoftReference<GameObject>(allAssetPathsInBundleMappedToAssetID[key2]);
				softReference.Load();
				StaticMembers.prefabRefs[key] = softReference.Asset;
				if (!StaticMembers.prefabRefs.Any((KeyValuePair<string, GameObject> keyValuePair) => !keyValuePair.Value))
				{
					StaticMembers.Dbgl("Found all prefab references.");
					flag = true;
					break;
				}
			}
		}
		if (!flag)
		{
			StaticMembers.Dbgl("Could not find all prefab references, attempting alternate prefab detection method.");
			List<string> list = (from kvp in StaticMembers.prefabRefs
				where !kvp.Value
				select kvp.Key).ToList();
			UnityEngine.Object[] array = Resources.FindObjectsOfTypeAll(typeof(GameObject));
			for (int num = 0; num < array.Length; num++)
			{
				GameObject gameObject = (GameObject)array[num];
				if (list.Contains(gameObject.name))
				{
					StaticMembers.prefabRefs[gameObject.name] = gameObject;
					list.Remove(gameObject.name);
					if (!list.Any())
					{
						StaticMembers.Dbgl("Found all prefab references on second attempt.");
						break;
					}
				}
			}
			foreach (string item in list)
			{
				StaticMembers.Dbgl("prefabRefs[" + item + "] value is null, removing key and value pair.");
				StaticMembers.prefabRefs.Remove(item);
			}
		}
		StaticContent.CustomPrefabRefs.ForEach(delegate(string s)
		{
			if (!StaticMembers.isDedicatedServer || !s.EndsWith("_Picked", StringComparison.Ordinal))
				StaticMembers.prefabRefs[s] = PluginUtils.CreatePrefab(s);
		});
		StaticContent.CustomPrefabRefs.Clear();
	}

	internal static bool InitExtraResourceRefs(ZNetScene instance, bool logErrors = false)
	{
		StaticMembers.Dbgl("InitExtraResourceRefs");
		bool result = false;
		foreach (ExtraResource deserializedExtraResource in StaticMembers.deserializedExtraResources)
		{
			if (!StaticMembers.prefabRefs.TryGetValue(deserializedExtraResource.prefabName, out var value) || !value)
			{
				value = instance.GetPrefab(deserializedExtraResource.prefabName);
				if ((bool)value)
				{
					StaticMembers.prefabRefs[deserializedExtraResource.prefabName] = value;
					StaticMembers.Dbgl("Added " + deserializedExtraResource.prefabName + " to prefabRefs");
					result = true;
				}
				else
				{
					StaticMembers.Dbgl("Could not find prefab reference for " + deserializedExtraResource.prefabName + ", skipping entry.", logErrors, LogLevel.Warning);
				}
			}
		}
		return result;
	}

	internal static void InitPieceRefs()
	{
		StaticMembers.Dbgl("InitPieceRefs");
		if (StaticMembers.pieceRefs.Count > 0)
		{
			PluginUtils.RemoveFromCultivator(StaticMembers.pieceRefs.ConvertAll((Converter<PieceDB, PrefabDB>)((PieceDB x) => x)));
			StaticMembers.pieceRefs.Clear();
		}
		StaticMembers.pieceRefs = StaticContent.GeneratePieceRefs();
		StaticMembers.pieceRefs.RemoveAll(entry =>
		{
			if (!StaticMembers.prefabRefs.TryGetValue(entry.key, out var prefab) || !prefab)
			{
				prefab = ZNetScene.instance.GetPrefab(entry.key);
				if (prefab) StaticMembers.prefabRefs[entry.key] = prefab;
			}
			bool HasItem(string id) => ObjectDB.instance.GetItemPrefab(id)?.GetComponent<ItemDrop>();
			if (prefab && (entry.Resources.Count > 0 ? entry.Resources.Keys.All(HasItem) :
				prefab.TryGetComponent<Pickable>(out var pick) && pick.m_itemPrefab && HasItem(pick.m_itemPrefab.name)))
				return false;
			StaticMembers.Dbgl($"Skipping plant {entry.key}: prefab or ingredient missing.", true, LogLevel.Warning);
			return true;
		});
	}

	internal static void InitPieces()
	{
		StaticMembers.Dbgl("InitPieces");
		foreach (PieceDB pdb in StaticMembers.pieceRefs)
		{
			if (Enumerable.Contains(StaticMembers.config.DisabledResourceNames, pdb.key))
			{
				StaticMembers.Dbgl("Resource disabled: " + pdb.key + ", skipping.");
				pdb.enabled = false;
			}
			pdb.Piece.m_enabled = pdb.enabled;
			ItemDrop component = ObjectDB.instance.GetItemPrefab(pdb.Resource.Key).GetComponent<ItemDrop>();
			if (pdb.Resources.Count > 0)
			{
				List<Piece.Requirement> list = new List<Piece.Requirement>();
				foreach (string key in pdb.Resources.Keys)
				{
					list.Add(new Piece.Requirement
					{
						m_resItem = ObjectDB.instance.GetItemPrefab(key).GetComponent<ItemDrop>(),
						m_amount = pdb.Resources[key],
						m_recover = pdb.recover
					});
				}
				pdb.Piece.m_resources = list.ToArray();
			}
			else
			{
				pdb.Piece.m_resources = new Piece.Requirement[1]
				{
					new Piece.Requirement
					{
						m_resItem = component,
						m_amount = pdb.ResourceCost,
						m_recover = pdb.recover
					}
				};
			}
			if (!StaticMembers.isDedicatedServer)
			{
				var icon = pdb.icon ? PluginUtils.CreateSprite(pdb.key + "PieceIcon.png", new Rect(0f, 0f, 64f, 64f)) : null;
				pdb.Piece.m_icon = icon ? icon : component.m_itemData.GetIcon();
			}
			pdb.Piece.m_placeEffect.m_effectPrefabs = new EffectList.EffectData[2]
			{
				new EffectList.EffectData
				{
					m_prefab = StaticMembers.prefabRefs["vfx_Place_wood_pole"],
					m_enabled = true
				},
				new EffectList.EffectData
				{
					m_prefab = StaticMembers.prefabRefs["sfx_build_cultivator"],
					m_enabled = true
				}
			};
			if (pdb.snapPoints != null)
			{
				Transform transform = pdb.Prefab.transform.Find("_snappoint");
				if (StaticMembers.config.SnappableVines)
				{
					if (!transform)
					{
						foreach (Vector3 snapPoint in pdb.snapPoints)
						{
							GameObject gameObject = new GameObject("_snappoint");
							gameObject.tag = "snappoint";
							gameObject.transform.position = snapPoint;
							gameObject.transform.SetParent(pdb.Prefab.transform);
							gameObject.SetActive(value: false);
						}
					}
				}
				else
				{
					while ((bool)transform)
					{
						UnityEngine.Object.DestroyImmediate(transform.gameObject);
						transform = pdb.Prefab.transform.Find("_snappoint");
					}
				}
			}
			Pickable component2 = pdb.Prefab.GetComponent<Pickable>();
			if (!component2 || pdb.extraResource)
			{
				continue;
			}
			component2.m_respawnTimeMinutes = pdb.respawnTime;
			component2.m_amount = pdb.resourceReturn;
			pdb.Piece.m_onlyInBiome = pdb.biome;
			if (pdb.hideWhenPicked)
			{
				component2.m_hideWhenPicked = ((pdb.respawnTime > 0) ? component2.gameObject : null);
			}
			if (pdb.extraDrops) component2.m_extraDrops?.m_drops?.Clear();
			if (StaticMembers.isDedicatedServer) continue;
			Transform transform2 = pdb.Prefab.transform.Find("visual");
			if (!transform2)
			{
				continue;
			}
			if (!StaticMembers.prefabRefs.TryGetValue(pdb.key + "_Picked", out var spawner)) continue;
			Transform transform3 = spawner.transform.Find("PE_Picked");
			if ((bool)transform3)
			{
				if (StaticMembers.config.ShowPickableSpawners)
				{
					transform3.SetParent(pdb.Prefab.transform, worldPositionStays: false);
				}
				if (!StaticMembers.piecesInitialized)
				{
					MeshRenderer component3 = transform3.GetComponent<MeshRenderer>();
					var source = pdb.key == "Pickable_Thistle" ? transform2.Find("default") : transform2;
					if (!component3 || !source || !source.TryGetComponent<MeshRenderer>(out var component4) ||
						component4.sharedMaterials.Length == 0) continue;
					component3.sharedMaterials = component4.sharedMaterials;
					if (pdb.key.Contains("Dandelion"))
					{
						Material material = component4.sharedMaterials[0];
						component3.sharedMaterials = new Material[2] { material, material };
					}
				}
			}
			else
			{
				Transform transform4 = StaticMembers.prefabRefs[pdb.key].transform.Find("PE_Picked");
				if (!StaticMembers.config.ShowPickableSpawners && (bool)transform4)
				{
					transform4.SetParent(StaticMembers.prefabRefs[pdb.key + "_Picked"].transform);
				}
			}
		}
		FarmingModule.UpdateRemovalTargets(StaticMembers.pieceRefs);
		StaticMembers.piecesInitialized = true;
	}

	internal static void InitSaplingRefs()
	{
		StaticMembers.Dbgl("InitSaplingRefs");
		if (StaticMembers.saplingRefs.Count > 0)
		{
			PluginUtils.RemoveFromCultivator(StaticMembers.saplingRefs.ConvertAll((Converter<SaplingDB, PrefabDB>)((SaplingDB x) => x)));
			StaticMembers.saplingRefs.Clear();
		}
		StaticMembers.saplingRefs = StaticContent.GenerateCustomSaplingRefs();
	}

	internal static void InitSaplings()
	{
		StaticMembers.Dbgl("InitSaplings");
		ModifyTreeDrops();
		foreach (SaplingDB item in StaticContent.GenerateVanillaSaplingRefs().Concat(StaticMembers.saplingRefs))
		{
			if (!StaticMembers.prefabRefs.TryGetValue(item.key, out var sapling) || !sapling ||
				!sapling.TryGetComponent<Plant>(out var component) || !sapling.TryGetComponent<Piece>(out var component2))
			{
				item.enabled = false;
				StaticMembers.Dbgl($"Skipping unavailable sapling {item.key}", true, LogLevel.Warning);
				continue;
			}
			component.m_growTime = (component.m_growTimeMax = item.growTime);
			component.m_growRadius = item.growRadius;
			component.m_minScale = item.minScale;
			component.m_maxScale = item.maxScale;
			component2.m_onlyInBiome = (component.m_biome = item.biome);
			component.m_tolerateCold = item.tolerateCold || !StaticMembers.config.PlantsRequireShielding;
			component.m_tolerateHeat = item.tolerateHeat || !StaticMembers.config.PlantsRequireShielding;
			component.m_destroyIfCantGrow = (component2.m_groundOnly = !StaticMembers.config.PlaceAnywhere);
			if (!StaticMembers.saplingRefs.Contains(item))
			{
				continue;
			}
			component.m_grownPrefabs = item.grownPrefabs;
			List<Piece.Requirement> list = new List<Piece.Requirement>();
			foreach (string key in item.Resources.Keys)
			{
				list.Add(new Piece.Requirement
				{
					m_resItem = ObjectDB.instance.GetItemPrefab(key).GetComponent<ItemDrop>(),
					m_amount = item.Resources[key],
					m_recover = false
				});
			}
			component2.m_resources = list.ToArray();
			if (Enumerable.Contains(StaticMembers.config.DisabledResourceNames, item.key))
			{
				StaticMembers.Dbgl("Resource disabled: " + item.key);
				item.enabled = false;
			}
			component2.m_enabled = item.enabled;
			if (StaticMembers.saplingsInitialized || StaticMembers.isDedicatedServer)
			{
				continue;
			}
			var icon = item.icon ? PluginUtils.CreateSprite(item.key + "PieceIcon.png", new Rect(0f, 0f, 64f, 64f)) : null;
			component2.m_icon = icon ? icon : component2.m_resources[0].m_resItem.m_itemData.GetIcon();
			try { InitSaplingVisuals(item, component2); }
			catch (Exception ex)
			{
				StaticMembers.Dbgl($"Sapling visual setup failed for {item.key}: {ex}", true, LogLevel.Warning);
			}
		}
		StaticMembers.saplingsInitialized = true;
		if (StaticMembers.moddedSaplingRefs.Count == 0)
		{
			return;
		}
		bool overrideModdedSaplings = StaticMembers.config.OverrideModdedSaplings;
		foreach (ModdedPlantDB moddedSaplingRef in StaticMembers.moddedSaplingRefs)
		{
			if (!moddedSaplingRef.Prefab)
			{
				StaticMembers.Dbgl(moddedSaplingRef.key + " reference is null, skipping application of modded sapling override settings", forceLog: true, LogLevel.Warning);
				continue;
			}
			Piece component4 = moddedSaplingRef.Prefab.GetComponent<Piece>();
			Plant component5 = moddedSaplingRef.Prefab.GetComponent<Plant>();
			component5.m_growTime = (overrideModdedSaplings ? StaticMembers.config.ModdedSaplingGrowthTime : moddedSaplingRef.growTime);
			component5.m_growTimeMax = (overrideModdedSaplings ? StaticMembers.config.ModdedSaplingGrowthTime : moddedSaplingRef.growTimeMax);
			component5.m_growRadius = (overrideModdedSaplings ? StaticMembers.config.ModdedSaplingGrowRadius : moddedSaplingRef.growRadius);
			component5.m_minScale = (overrideModdedSaplings ? StaticMembers.config.ModdedSaplingMinScale : moddedSaplingRef.minScale);
			component5.m_maxScale = (overrideModdedSaplings ? StaticMembers.config.ModdedSaplingMaxScale : moddedSaplingRef.maxScale);
			component4.m_onlyInBiome = (component5.m_biome = ((overrideModdedSaplings && !StaticMembers.config.EnforceBiomes) ? StaticMembers.AllBiomes : moddedSaplingRef.biome));
			component5.m_tolerateCold = moddedSaplingRef.tolerateCold || !StaticMembers.config.PlantsRequireShielding;
			component5.m_tolerateHeat = moddedSaplingRef.tolerateHeat || !StaticMembers.config.PlantsRequireShielding;
			component5.m_destroyIfCantGrow = (component4.m_groundOnly = !StaticMembers.config.PlaceAnywhere);
		}
	}

	private static void InitSaplingVisuals(SaplingDB item, Piece component2)
	{
		string[] array = new string[2] { "healthy", "unhealthy" };
		Transform transform = StaticMembers.prefabRefs["Birch_Sapling"].transform.Find(array[0]);
		AssetID.TryParse("f6de4704e075b4095ae641aed283b641", out AssetID result);
		var softReference = new SoftReference<Shader>(result);
		softReference.Load();
		var shader = softReference.Asset;
		if (item.source != "AshlandsTree3")
		{
			string[] array2 = array;
			foreach (string n in array2)
			{
				item.Prefab.transform.Find(n).GetComponent<MeshFilter>().mesh = transform.Find("Birch_Sapling").GetComponent<MeshFilter>().mesh;
			}
		}
		switch (item.source)
		{
		case "YggaShoot_small1":
		{
			string[] array7 = new string[6] { "birchleafs002", "birchleafs003", "birchleafs008", "birchleafs009", "birchleafs010", "birchleafs011" };
			Material[] sharedMaterials3 = new Material[1] { StaticMembers.prefabRefs[item.source].transform.Find("beech").GetComponent<MeshRenderer>().sharedMaterials[0] };
			Material[] sharedMaterials4 = new Material[1] { StaticMembers.prefabRefs[item.source].transform.Find("beech").GetComponent<MeshRenderer>().sharedMaterials[1] };
			string[] array2 = array;
			foreach (string n7 in array2)
			{
				item.Prefab.transform.Find(n7).GetComponent<MeshRenderer>().sharedMaterials = sharedMaterials4;
			}
			array2 = array7;
			foreach (string n8 in array2)
			{
				string[] array6 = array;
				foreach (string n9 in array6)
				{
					item.Prefab.transform.Find(n9).Find(n8).GetComponent<MeshFilter>()
						.mesh = transform.Find(n8).GetComponent<MeshFilter>().mesh;
					item.Prefab.transform.Find(n9).Find(n8).GetComponent<MeshRenderer>()
						.sharedMaterials = sharedMaterials3;
				}
			}
			break;
		}
		case "SwampTree1":
		{
			Material[] array4 = new Material[1] { StaticMembers.prefabRefs[item.source].transform.Find("swamptree1").GetComponent<MeshRenderer>().sharedMaterials[0] };
			array4[0].shader = shader;
			string[] array2 = array;
			foreach (string n3 in array2)
			{
				item.Prefab.transform.Find(n3).GetComponent<MeshRenderer>().sharedMaterials = array4;
			}
			break;
		}
		case "Birch1_aut":
		{
			string[] array5 = new string[6] { "birchleafs002", "birchleafs003", "birchleafs008", "birchleafs009", "birchleafs010", "birchleafs011" };
			Material[] sharedMaterials = new Material[1] { StaticMembers.prefabRefs[item.source].transform.Find("Lod0").GetComponent<MeshRenderer>().sharedMaterials[0] };
			Material[] sharedMaterials2 = new Material[1] { transform.Find("Birch_Sapling").GetComponent<MeshRenderer>().sharedMaterials[0] };
			string[] array2 = array;
			foreach (string n4 in array2)
			{
				item.Prefab.transform.Find(n4).GetComponent<MeshRenderer>().sharedMaterials = sharedMaterials2;
			}
			array2 = array5;
			foreach (string n5 in array2)
			{
				string[] array6 = array;
				foreach (string n6 in array6)
				{
					item.Prefab.transform.Find(n6).Find(n5).GetComponent<MeshFilter>()
						.mesh = transform.Find(n5).GetComponent<MeshFilter>().mesh;
					item.Prefab.transform.Find(n6).Find(n5).GetComponent<MeshRenderer>()
						.sharedMaterials = sharedMaterials;
				}
			}
			break;
		}
		case "AshlandsTree3":
		{
			Transform transform2 = StaticMembers.prefabRefs[item.source].transform.Find("default");
			MeshRenderer component3 = transform2.GetComponent<MeshRenderer>();
			Material[] array3 = new Material[1] { component3.sharedMaterials[0] };
			array3[0].shader = shader;
			array3[0].SetTexture("_EmissionMap", component3.sharedMaterials[0].GetTexture("_EmissiveTex"));
			string[] array2 = array;
			foreach (string n2 in array2)
			{
				item.Prefab.transform.Find(n2).GetComponent<MeshFilter>().mesh = transform2.GetComponent<MeshFilter>().mesh;
				item.Prefab.transform.Find(n2).GetComponent<MeshRenderer>().sharedMaterials = array3;
			}
			break;
		}
		}
		component2.m_placeEffect.m_effectPrefabs[0].m_prefab = StaticMembers.prefabRefs["vfx_Place_wood_pole"];
		component2.m_placeEffect.m_effectPrefabs[1].m_prefab = StaticMembers.prefabRefs["sfx_build_cultivator"];
		item.Prefab.GetComponent<Destructible>().m_hitEffect.m_effectPrefabs = StaticMembers.prefabRefs["Birch_Sapling"].GetComponent<Destructible>().m_hitEffect.m_effectPrefabs;
	}

	// Never edit vanilla drop tables in place. Restore the exact references when
	// the next world or a server update no longer overrides seed drops.
	private static readonly Dictionary<TreeBase, DropTable> OriginalDrops = new();

	internal static void RestoreTreeDrops()
	{
		foreach (var pair in OriginalDrops)
			if (pair.Key) pair.Key.m_dropWhenDestroyed = pair.Value;
		OriginalDrops.Clear();
	}

	internal static void ModifyTreeDrops()
	{
		RestoreTreeDrops();
		if (!StaticMembers.config.EnableSeedOverrides) return;
		foreach (var pair in StaticContent.TreesToSeeds)
		{
			var tree = pair.Key.GetComponent<TreeBase>();
			if (!tree || tree.m_dropWhenDestroyed == null) continue;
			var source = tree.m_dropWhenDestroyed;
			OriginalDrops[tree] = source;
			var drops = new List<DropTable.DropData>(source.m_drops);
			drops.RemoveAll(item => item.m_item == pair.Value);
			drops.Add(new DropTable.DropData
			{
				m_item = pair.Value, m_stackMin = StaticMembers.config.SeedDropMin,
				m_stackMax = StaticMembers.config.SeedDropMax, m_weight = 1f
			});
			tree.m_dropWhenDestroyed = new DropTable
			{
				m_drops = drops,
				m_dropMin = StaticMembers.config.TreeDropMin,
				m_dropMax = StaticMembers.config.TreeDropMax,
				m_dropChance = Mathf.Clamp01(StaticMembers.config.DropChance),
				m_oneOfEach = StaticMembers.config.OneOfEach
			};
		}
	}

	internal static void InitCrops()
	{
		StaticMembers.Dbgl("InitCrops");
		CropRecovery.ClearTypes();
		bool enableCropOverrides = StaticMembers.config.EnableCropOverrides;
		foreach (PrefabDB item in StaticContent.GenerateCropRefs())
		{
			if (!StaticMembers.prefabRefs.TryGetValue(item.key, out var crop) || !crop ||
				!crop.TryGetComponent<Piece>(out var component) || component.m_resources is not { Length: > 0 } ||
				!crop.TryGetComponent<Plant>(out var component2) || component2.m_grownPrefabs is not { Length: > 0 } ||
				!component2.m_grownPrefabs[0] || !component2.m_grownPrefabs[0].TryGetComponent<Pickable>(out var component3))
			{
				StaticMembers.Dbgl($"Skipping unavailable crop {item.key}", true, LogLevel.Warning);
				continue;
			}
			component.m_resources[0].m_amount = item.resourceCost;
			component.m_primaryTarget = (component.m_randomTarget = StaticMembers.config.EnemiesTargetCrops);
			component2.m_biome = item.biome;
			component2.m_tolerateCold = item.tolerateCold || !StaticMembers.config.PlantsRequireShielding;
			component2.m_tolerateHeat = item.tolerateHeat || !StaticMembers.config.PlantsRequireShielding;
			component2.m_minScale = (enableCropOverrides ? StaticMembers.config.CropMinScale : 0.9f);
			component2.m_maxScale = (enableCropOverrides ? StaticMembers.config.CropMaxScale : 1.1f);
			component2.m_growTime = (enableCropOverrides ? StaticMembers.config.CropGrowTimeMin : 4000f);
			component2.m_growTimeMax = (enableCropOverrides ? StaticMembers.config.CropGrowTimeMax : 5000f);
			component2.m_growRadius = (enableCropOverrides ? StaticMembers.config.CropGrowRadius : 0.5f);
			component2.m_needCultivatedGround = (component.m_cultivatedGroundOnly = !enableCropOverrides || StaticMembers.config.CropRequireCultivation);
			if (component2.m_needCultivatedGround && component2.m_attachDistance <= 0f)
				CropRecovery.Register(item.key, component2.m_grownPrefabs[0].name, component3.m_respawnTimeMinutes);
			component3.m_amount = item.resourceReturn;
			if (item.extraDrops)
			{
				component3.m_extraDrops.m_drops.Clear();
				if (!enableCropOverrides)
				{
					component3.m_extraDrops.m_drops.Add(new DropTable.DropData
					{
						m_item = component3.m_itemPrefab,
						m_stackMin = 1,
						m_stackMax = 1,
						m_weight = 0f
					});
				}
			}
		}
		if (StaticMembers.moddedCropRefs.Count == 0)
		{
			return;
		}
		enableCropOverrides = enableCropOverrides && StaticMembers.config.OverrideModdedCrops;
		foreach (ModdedPlantDB moddedCropRef in StaticMembers.moddedCropRefs)
		{
			if (!moddedCropRef.Prefab)
			{
				StaticMembers.Dbgl(moddedCropRef.key + " reference is null, skipping application of crop override settings", forceLog: true, LogLevel.Warning);
				continue;
			}
			Piece component4 = moddedCropRef.Prefab.GetComponent<Piece>();
			Plant component5 = moddedCropRef.Prefab.GetComponent<Plant>();
			component4.m_primaryTarget = (component4.m_randomTarget = StaticMembers.config.EnemiesTargetCrops);
			component5.m_biome = ((enableCropOverrides && !StaticMembers.config.EnforceBiomesVanilla) ? StaticMembers.AllBiomes : moddedCropRef.biome);
			component5.m_tolerateCold = moddedCropRef.tolerateCold || !StaticMembers.config.PlantsRequireShielding;
			component5.m_tolerateHeat = moddedCropRef.tolerateHeat || !StaticMembers.config.PlantsRequireShielding;
			component5.m_minScale = (enableCropOverrides ? StaticMembers.config.CropMinScale : moddedCropRef.minScale);
			component5.m_maxScale = (enableCropOverrides ? StaticMembers.config.CropMaxScale : moddedCropRef.maxScale);
			component5.m_growTime = (enableCropOverrides ? StaticMembers.config.CropGrowTimeMin : moddedCropRef.growTime);
			component5.m_growTimeMax = (enableCropOverrides ? StaticMembers.config.CropGrowTimeMax : moddedCropRef.growTimeMax);
			component5.m_growRadius = (enableCropOverrides ? StaticMembers.config.CropGrowRadius : moddedCropRef.growRadius);
			component5.m_needCultivatedGround = (component4.m_cultivatedGroundOnly = !enableCropOverrides || StaticMembers.config.CropRequireCultivation);
		}
	}

	internal static void InitVines()
	{
		StaticMembers.Dbgl("InitVines");
		if (!StaticMembers.prefabRefs.TryGetValue("VineAsh_sapling", out var vine) || !vine ||
			!vine.TryGetComponent<Plant>(out var component) || !vine.TryGetComponent<Piece>(out var piece) ||
			!StaticMembers.prefabRefs.TryGetValue("VineAsh", out var grown) || !grown ||
			!grown.TryGetComponent<Pickable>(out var component2)) return;
		component.m_biome = (StaticMembers.config.EnforceBiomesVanilla ? (Heightmap.Biome.Meadows | Heightmap.Biome.Swamp | Heightmap.Biome.BlackForest | Heightmap.Biome.Plains | Heightmap.Biome.AshLands | Heightmap.Biome.Ocean | Heightmap.Biome.Mistlands) : Heightmap.Biome.All);
		component.m_needCultivatedGround = (piece.m_cultivatedGroundOnly = !StaticMembers.config.EnableCropOverrides || StaticMembers.config.CropRequireCultivation);
		component.m_growTime = (StaticMembers.config.EnableVineOverrides ? StaticMembers.config.VinesGrowthTime : 200f);
		component.m_growTimeMax = (StaticMembers.config.EnableVineOverrides ? StaticMembers.config.VinesGrowthTime : 300f);
		component.m_attachDistance = (StaticMembers.config.EnableVineOverrides ? StaticMembers.config.VinesAttachDistance : 1.8f);
		component.m_growRadiusVines = (StaticMembers.config.EnableVineOverrides ? StaticMembers.config.VineGrowRadius : 1.8f);
		component.m_tolerateCold = !StaticMembers.config.PlantsRequireShielding;
		component2.m_amount = (StaticMembers.config.EnableVineOverrides ? StaticMembers.config.VineBerryReturn : 3);
		component2.m_respawnTimeInitMax = ((!StaticMembers.config.EnableVineOverrides) ? 150 : 0);
		component2.m_respawnTimeMinutes = (StaticMembers.config.EnableVineOverrides ? StaticMembers.config.VineBerryRespawnTime : 200);
	}

	internal static void InitCultivator()
	{
		StaticMembers.Dbgl("InitCultivator");
		PieceTable buildPieces = PluginUtils.CultivatorTable();
		for (int i = 0; i < StaticMembers.saplingRefs.Count; i++)
		{
			if (StaticMembers.saplingRefs[i].enabled && !buildPieces.m_pieces.Contains(StaticMembers.saplingRefs[i].Prefab))
			{
				buildPieces.m_pieces.Insert(Math.Min(18, buildPieces.m_pieces.Count), StaticMembers.saplingRefs[i].Prefab);
			}
		}
		for (int j = 0; j < StaticMembers.pieceRefs.Count; j++)
		{
			if (StaticMembers.pieceRefs[j].enabled && !buildPieces.m_pieces.Contains(StaticMembers.pieceRefs[j].Prefab))
			{
				buildPieces.m_pieces.Add(StaticMembers.pieceRefs[j].Prefab);
			}
		}
		// The former custom tinted vine was removed by PlantEverything. Keep
		// the game's actual vine recipe when another table rebuild omitted it.
		if (StaticMembers.prefabRefs.TryGetValue("VineAsh_sapling", out var vine) && vine &&
			vine.TryGetComponent<Piece>(out var vinePiece) && vinePiece.m_enabled &&
			!buildPieces.m_pieces.Any(p => p && p.name == vine.name))
			buildPieces.m_pieces.Add(vine);
		buildPieces.m_canRemovePieces = true;
		BuildingCatalog.TablesChanged();
	}

	internal static void FullInit(ZNetScene instance)
	{
		StaticMembers.Dbgl("Performing full mod initialization");
		InitExtraResourceRefs(instance);
		InitPieceRefs();
		InitPieces();
		InitSaplingRefs();
		InitSaplings();
		InitCultivator();
		InitCrops();
		InitVines();
		for (int i = 0; i < StaticMembers.saplingRefs.Count; i++)
		{
			GameObject prefab = StaticMembers.saplingRefs[i].Prefab;
			if (!instance.m_prefabs.Contains(prefab))
			{
				instance.m_prefabs.Add(prefab);
				instance.m_namedPrefabs[instance.GetPrefabHash(prefab)] = prefab;
			}
		}
	}
}
