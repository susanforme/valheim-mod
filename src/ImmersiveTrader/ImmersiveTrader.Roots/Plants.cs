using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Roots;

internal static class Plants
{
	internal static readonly Dictionary<string, GameObject> Items = new Dictionary<string, GameObject>();

	internal static int Pieces;

	internal static void Register(Action<string> error)
	{
		PlantItem[] items = PlantCatalog.Items;
		foreach (PlantItem plantItem in items)
		{
			try
			{
				GameObject prefab = PrefabManager.Instance.GetPrefab(plantItem.Seed ? "CarrotSeeds" : "Carrot");
				if (!prefab)
				{
					throw new Exception("Missing native crop item");
				}
				GameObject gameObject = RootsModule.Clone(plantItem.Prefab, prefab);
				ItemDrop component = gameObject.GetComponent<ItemDrop>();
				ItemDrop.ItemData.SharedData sharedData = new ItemDrop.ItemData.SharedData();
				FieldInfo[] fields = typeof(ItemDrop.ItemData.SharedData).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				foreach (FieldInfo fieldInfo in fields)
				{
					fieldInfo.SetValue(sharedData, fieldInfo.GetValue(prefab.GetComponent<ItemDrop>().m_itemData.m_shared));
				}
				component.m_itemData = new ItemDrop.ItemData();
				component.m_itemData.m_shared = sharedData;
				component.m_itemData.m_dropPrefab = gameObject;
				ItemKit.Apply(sharedData, plantItem.Prefab, ItemRole.Loot);
				sharedData.m_name = plantItem.Name;
				sharedData.m_description = (plantItem.Seed ? Tr.F("Plant to grow {0}.", Tr.T(plantItem.Name.Replace(" Seeds", ""))) : PlantCatalog.Description(plantItem.Id));
				sharedData.m_itemType = ItemDrop.ItemData.ItemType.Material;
				sharedData.m_food = 0f;
				sharedData.m_foodStamina = 0f;
				sharedData.m_foodEitr = 0f;
				sharedData.m_foodBurnTime = 0f;
				sharedData.m_maxStackSize = (plantItem.Seed ? 100 : 50);
				sharedData.m_weight = 0.1f;
				sharedData.m_buildPieces = null;
				sharedData.m_appendToolTip = null;
				sharedData.m_icons = new Sprite[1] { PlantModels.Icon(plantItem.Model, sharedData.m_icons.FirstOrDefault()) };
				PlantModels.HideOriginal(gameObject);
				PlantModels.Visual(gameObject, plantItem.Model, plantItem.Seed ? 0.38f : 0.6f).transform.localPosition = new Vector3(0f, 0.02f, 0f);
				if (!ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false)))
				{
					throw new Exception("Item registration failed");
				}
				Items.Add(plantItem.Prefab, gameObject);
			}
			catch (Exception ex)
			{
				error(plantItem.Id + ": " + ex);
			}
		}
		int[] rows = PlantCatalog.Rows;
		for (int i = 0; i < rows.Length; i++)
		{
			int row = rows[i];
			try
			{
				RegisterCrop(row, menu: true);
			}
			catch (Exception ex2)
			{
				error("Crop " + row + ": " + ex2);
			}
		}
		rows = new int[2] { 5, 7 };
		for (int i = 0; i < rows.Length; i++)
		{
			int row2 = rows[i];
			try
			{
				RegisterCrop(row2, menu: false);
			}
			catch (Exception ex3)
			{
				error("Legacy crop " + row2 + ": " + ex3);
			}
		}
		string[][] array = new string[2][]
		{
			new string[2] { "IT_FoxgloveCutting", "IT_FoxgloveFlowers" },
			new string[2] { "IT_LavenderCutting", "IT_LavenderFlowers" }
		};
		foreach (string[] array2 in array)
		{
			try
			{
				GameObject gameObject2 = Items[array2[1]];
				GameObject gameObject3 = RootsModule.Clone(array2[0], gameObject2);
				gameObject3.GetComponent<ItemDrop>().m_itemData = new ItemDrop.ItemData
				{
					m_shared = gameObject2.GetComponent<ItemDrop>().m_itemData.m_shared,
					m_dropPrefab = gameObject2
				};
				ItemKit.Declare(array2[0], ItemRole.Loot);
				ItemManager.Instance.AddItem(new CustomItem(gameObject3, fixReference: false));
			}
			catch (Exception ex4)
			{
				error("Legacy cutting: " + ex4);
			}
		}
	}

	private static void RegisterCrop(int row, bool menu)
	{
		int num = row switch
		{
			7 => 6,
			5 => 4,
			_ => row,
		};
		PlantItem plantItem = PlantCatalog.Items[PlantCatalog.Input(row)];
		PlantItem plantItem2 = PlantCatalog.Items[PlantCatalog.Output(row)];
		if (!Items.ContainsKey(plantItem.Prefab) || !Items.ContainsKey(plantItem2.Prefab))
		{
			throw new Exception("Missing planting/harvest item");
		}
		GameObject gameObject = RootsModule.Clone(PlantCatalog.CropPrefab(row) + "_Mature", PlantCatalog.Bush(row) ? "BlueberryBush" : "Pickable_Carrot");
		PlantModels.HideOriginal(gameObject);
		GameObject gameObject2 = PlantModels.Visual(gameObject, num * 4 + 2, 0f);
		Pickable component = gameObject.GetComponent<Pickable>();
		ResizeColliders(gameObject, PlantCatalog.Heights[row], PlantCatalog.ColliderRadius(row));
		if (PlantCatalog.Bush(row))
		{
			WalkThrough(gameObject);
		}
		component.m_itemPrefab = Items[plantItem2.Prefab];
		component.m_amount = (PlantCatalog.Bush(row) ? RootsModule.FlowersPerPick.Value : PlantCatalog.Yield(row));
		component.m_overrideName = PlantCatalog.PlantNames[num];
		component.m_respawnTimeMinutes = (PlantCatalog.Bush(row) ? RootsModule.FlowerRegrowMinutes.Value : 0f);
		component.m_hideWhenPicked = (PlantCatalog.Bush(row) ? gameObject2.transform.Find("Flowers").gameObject : null);
		if (PlantCatalog.Bush(row))
		{
			gameObject.AddComponent<RnrPickTuning>().Kind = "flower";
		}
		component.m_defaultPicked = false;
		component.m_defaultEnabled = true;
		component.m_respawnTimeInitMin = 0f;
		component.m_respawnTimeInitMax = 0f;
		component.m_extraDrops = new DropTable();
		component.m_hoverOffset = PlantCatalog.Heights[row] * 0.65f;
		DropOnDestroyed[] components = gameObject.GetComponents<DropOnDestroyed>();
		for (int i = 0; i < components.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(components[i]);
		}
		if (!PlantCatalog.Bush(row))
		{
			Destructible[] components2 = gameObject.GetComponents<Destructible>();
			for (int i = 0; i < components2.Length; i++)
			{
				UnityEngine.Object.DestroyImmediate(components2[i]);
			}
		}
		PrefabManager.Instance.AddPrefab(new CustomPrefab(gameObject, fixReference: false));
		GameObject gameObject3 = RootsModule.Clone(PlantCatalog.CropPrefab(row), "sapling_carrot");
		PlantModels.HideOriginal(gameObject3);
		Plant component2 = gameObject3.GetComponent<Plant>();
		component2.m_name = PlantCatalog.PlantNames[num];
		component2.m_growTime = PlantCatalog.GrowSeconds(row);
		component2.m_growTimeMax = component2.m_growTime;
		component2.m_grownPrefabs = new GameObject[1] { gameObject };
		component2.m_minScale = 1f;
		component2.m_maxScale = 1f;
		component2.m_growRadius = PlantCatalog.Radius(row);
		component2.m_needCultivatedGround = true;
		component2.m_biome = Heightmap.Biome.Meadows | Heightmap.Biome.BlackForest | Heightmap.Biome.Plains;
		component2.m_destroyIfCantGrow = false;
		RnrPlantVisuals rnrPlantVisuals = gameObject3.AddComponent<RnrPlantVisuals>();
		rnrPlantVisuals.Young = PlantModels.Visual(gameObject3, num * 4, 0f);
		rnrPlantVisuals.Middle = PlantModels.Visual(gameObject3, num * 4 + 1, 0f);
		rnrPlantVisuals.YoungUnhealthy = PlantModels.Visual(gameObject3, num * 4, 0f, unhealthy: true);
		rnrPlantVisuals.MiddleUnhealthy = PlantModels.Visual(gameObject3, num * 4 + 1, 0f, unhealthy: true);
		rnrPlantVisuals.Middle.SetActive(value: false);
		rnrPlantVisuals.YoungUnhealthy.SetActive(value: false);
		rnrPlantVisuals.MiddleUnhealthy.SetActive(value: false);
		PlantStagePatch.Bind(component2, rnrPlantVisuals);
		if (PlantCatalog.Bush(row))
		{
			WalkThrough(gameObject3);
		}
		Sprite icon = PlantModels.Icon(num * 4 + 2, Items[plantItem2.Prefab].GetComponent<ItemDrop>().m_itemData.m_shared.m_icons[0]);
		Piece component3 = gameObject3.GetComponent<Piece>();
		component3.m_spaceRequirement = PlantCatalog.Radius(row);
		component3.m_cultivatedGroundOnly = true;
		if (!menu)
		{
			PrefabManager.Instance.AddPrefab(new CustomPrefab(gameObject3, fixReference: false));
			return;
		}
		PieceConfig pieceConfig = new PieceConfig();
		pieceConfig.Name = PlantCatalog.PlantNames[num];
		pieceConfig.Description = (PlantCatalog.Bush(row) ? Tr.F("Permanent flowering bush. Plant with 3 flowers. First growth: 75 minutes. Pick {0} flowers; the bush stays and the flowers regrow in {1} hours.", RootsModule.FlowersPerPick.Value, (RootsModule.FlowerRegrowMinutes.Value / 60f).ToString("0.#")) : Tr.F("Three growth stages. Harvest: {0} {1}. Growth: 40 minutes.", PlantCatalog.Yield(row), Tr.T(plantItem2.Name)));
		pieceConfig.PieceTable = "Cultivator";
		pieceConfig.Category = "Misc";
		pieceConfig.Icon = icon;
		pieceConfig.Requirements = new RequirementConfig[1]
		{
			new RequirementConfig
			{
				Item = plantItem.Prefab,
				Amount = PlantCatalog.Cost(row),
				Recover = true
			}
		};
		PieceConfig pieceConfig2 = pieceConfig;
		if (!PieceManager.Instance.AddPiece(new CustomPiece(gameObject3, fixReference: true, pieceConfig2)))
		{
			throw new Exception("Cultivator recipe registration failed");
		}
		Pieces++;
		Unlocks.Saplings.Add(gameObject3.name);
	}

	private static void DropWood(GameObject obj)
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab("Wood");
		if (!prefab)
		{
			throw new Exception("Missing Wood");
		}
		Destructible destructible = obj.GetComponent<Destructible>();
		if (!destructible)
		{
			destructible = obj.AddComponent<Destructible>();
		}
		destructible.m_health = 20f;
		destructible.m_minToolTier = 0;
		destructible.m_destructibleType = DestructibleType.Default;
		GameObject prefab2 = PrefabManager.Instance.GetPrefab("Bush01");
		Destructible destructible2 = (prefab2 ? prefab2.GetComponent<Destructible>() : null);
		if ((bool)destructible2)
		{
			destructible.m_destroyedEffect = destructible2.m_destroyedEffect;
			destructible.m_hitEffect = destructible2.m_hitEffect;
		}
		DropOnDestroyed dropOnDestroyed = obj.GetComponent<DropOnDestroyed>();
		if (!dropOnDestroyed)
		{
			dropOnDestroyed = obj.AddComponent<DropOnDestroyed>();
		}
		dropOnDestroyed.m_dropWhenDestroyed = new DropTable
		{
			m_dropMin = 1,
			m_dropMax = 1,
			m_dropChance = 1f,
			m_oneOfEach = false,
			m_drops = new List<DropTable.DropData>
			{
				new DropTable.DropData
				{
					m_item = prefab,
					m_stackMin = 1,
					m_stackMax = 2,
					m_weight = 1f
				}
			}
		};
	}

	private static void WalkThrough(GameObject obj)
	{
		int num = LayerMask.NameToLayer("piece_nonsolid");
		if (num >= 0)
		{
			Transform[] componentsInChildren = obj.GetComponentsInChildren<Transform>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].gameObject.layer = num;
			}
		}
	}

	private static void ResizeColliders(GameObject obj, float height, float radius)
	{
		Collider[] componentsInChildren = obj.GetComponentsInChildren<Collider>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].enabled = false;
		}
		CapsuleCollider capsuleCollider = obj.AddComponent<CapsuleCollider>();
		capsuleCollider.direction = 1;
		capsuleCollider.center = new Vector3(0f, height * 0.5f, 0f);
		capsuleCollider.height = height;
		capsuleCollider.radius = Math.Min(radius, 0.35f);
	}

	internal static bool Command(string[] args, Terminal terminal)
	{
		if (args.Length == 1 && args[0].Equals("plants", StringComparison.OrdinalIgnoreCase))
		{
			Status(terminal);
			PlantItem[] items = PlantCatalog.Items;
			foreach (PlantItem plantItem in items)
			{
				terminal.AddString(plantItem.Prefab + " — " + plantItem.Name);
			}
			return true;
		}
		if (args.Length < 2 || !args[0].Equals("spawn", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		string category = args[1].ToLowerInvariant();
		if (!Enumerable.Contains(new string[7] { "seeds", "seed", "harvest", "fruits", "fruit", "flowers", "plants" }, category))
		{
			return false;
		}
		int result = 1;
		if (args.Length > 3 || (args.Length == 3 && (!int.TryParse(args[2], out result) || result < 1 || result > 50)))
		{
			terminal.AddString("it spawn seeds|harvest|plants [1–50]");
			return true;
		}
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer || !ZNetScene.instance)
		{
			terminal.AddString("Enter a world first.");
			return true;
		}
		IEnumerable<PlantItem> enumerable = PlantCatalog.Items.Where((PlantItem d) => category == "plants" || (category == "seeds" || category == "seed") == d.Seed);
		int num = 0;
		foreach (PlantItem item in enumerable)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(item.Prefab);
			if (!prefab)
			{
				terminal.AddString("Missing: " + item.Prefab);
				continue;
			}
			ItemDrop component = UnityEngine.Object.Instantiate(prefab, localPlayer.transform.position + localPlayer.transform.forward * 2f + localPlayer.transform.right * ((float)num * 0.45f - 1f) + Vector3.up * 0.5f, Quaternion.identity).GetComponent<ItemDrop>();
			component.m_itemData.m_stack = result;
			AccessTools.Method(typeof(ItemDrop), "Save").Invoke(component, null);
			num++;
		}
		terminal.AddString("Plant items spawned: " + num);
		return true;
	}

	internal static void Status(Terminal terminal)
	{
		terminal.AddString("Plants: " + Pieces + "/6; items: " + Items.Count + "/6");
	}
}
