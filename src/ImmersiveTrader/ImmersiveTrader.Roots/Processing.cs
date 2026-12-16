using System;
using System.Collections.Generic;
using System.Linq;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Roots;

internal static class Processing
{
	internal const int Capacity = 12;

	internal const int FuelMax = 50;

	internal const int WoodPerFood = 4;

	internal const int PanMaxStone = 20;

	internal const int PanMaxFuel = 40;

	internal const int StonesPerKaolin = 4;

	internal const float PanSecondsPerStone = 30f;

	internal static readonly string[] PanFuel = new string[6] { "Wood", "RoundLog", "FineWood", "ElderBark", "YggdrasilWood", "Frostwood" };

	internal const float SecondsPerFood = 1800f;

	internal static readonly string[][] Fuel = new string[3][]
	{
		new string[2] { "Wood", "RoundLog" },
		new string[2] { "FineWood", "ElderBark" },
		new string[3] { "YggdrasilWood", "Blackwood", "Frostwood" }
	};

	internal static readonly string[] FireName = new string[4]
	{
		Tr.N("No wood"),
		Tr.N("Poor branches burning"),
		Tr.N("Fine branches burning"),
		Tr.N("Best branches burning")
	};

	internal static readonly string[] LoadedName = new string[4]
	{
		Tr.N("No wood"),
		Tr.N("Poor branches loaded"),
		Tr.N("Fine branches loaded"),
		Tr.N("Best branches loaded")
	};

	internal static int FuelTier(string prefab)
	{
		for (int i = 0; i < 3; i++)
		{
			if (Array.IndexOf(Fuel[i], prefab) >= 0)
			{
				return i + 1;
			}
		}
		return 0;
	}

	internal static string PrefabName(ItemDrop.ItemData item)
	{
		if (!item.m_dropPrefab)
		{
			return "";
		}
		return item.m_dropPrefab.name;
	}

	internal static string FoodOutput(string source, int tier)
	{
		if (!RootsModule.Tiers.TryGetValue(source, out var value) || value[Math.Max(0, Math.Min(2, tier - 1))] == null)
		{
			return null;
		}
		return value[Math.Max(0, Math.Min(2, tier - 1))].Prefab;
	}

	internal static int CountFuel(Inventory inventory, int tier)
	{
		int num = 0;
		foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
		{
			if (FuelTier(PrefabName(allItem)) == tier)
			{
				num += allItem.m_stack;
			}
		}
		return num;
	}

	private static void Remove(GameObject obj, string name)
	{
		Transform transform = obj.transform.Find(name);
		if ((bool)transform)
		{
			UnityEngine.Object.DestroyImmediate(transform.gameObject);
		}
	}

	private static void Clear(GameObject obj, string name)
	{
		Transform transform = obj.transform.Find(name);
		if ((bool)transform)
		{
			for (int num = transform.childCount - 1; num >= 0; num--)
			{
				UnityEngine.Object.DestroyImmediate(transform.GetChild(num).gameObject);
			}
		}
	}

	private static Transform Find(Transform root, string name)
	{
		Transform[] componentsInChildren = root.GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform in componentsInChildren)
		{
			if (transform.name == name)
			{
				return transform;
			}
		}
		return null;
	}

	internal static void Configure(GameObject obj, bool smoke, string title, bool pan = false)
	{
		Smelter smelter = obj.GetComponent<Smelter>();
		if (!smelter)
		{
			CookingStation component = obj.GetComponent<CookingStation>();
			if ((bool)component)
			{
				UnityEngine.Object.DestroyImmediate(component);
			}
			smelter = obj.AddComponent<Smelter>();
			Transform transform = Find(obj.transform, "add_food");
			Transform transform2 = Find(obj.transform, "add_fuel");
			Transform transform3 = Find(obj.transform, "output");
			Transform transform4 = Find(obj.transform, "Working");
			if (!transform || !transform2 || !transform3 || !transform4)
			{
				throw new Exception("piece_oven is missing add_food/add_fuel/output/Working");
			}
			smelter.m_addOreSwitch = transform.GetComponent<Switch>();
			smelter.m_addWoodSwitch = transform2.GetComponent<Switch>();
			smelter.m_outputPoint = transform3;
			smelter.m_enabledObject = transform4.gameObject;
			if (!smelter.m_addOreSwitch || !smelter.m_addWoodSwitch)
			{
				throw new Exception("piece_oven switches missing");
			}
		}
		LODGroup[] componentsInChildren = obj.GetComponentsInChildren<LODGroup>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
		}
		string[] array = new string[3] { "New", "Worn", "Broken" };
		foreach (string name in array)
		{
			Clear(obj, name);
		}
		array = new string[8] { "oven_destruction", "HaveFuel", "HaveOre", "NoOre", "HatchProxy", "colliders", "floor_2x2_snow", "PlayerBase" };
		foreach (string name2 in array)
		{
			Remove(obj, name2);
		}
		WearNTear[] componentsInChildren2 = obj.GetComponentsInChildren<WearNTear>(includeInactive: true);
		foreach (WearNTear obj2 in componentsInChildren2)
		{
			obj2.m_autoCreateFragments = false;
			obj2.m_fragmentRoots = null;
		}
		foreach (Transform item in obj.GetComponentsInChildren<Transform>(includeInactive: true).ToList())
		{
			if ((bool)item && item != obj.transform && item.name.StartsWith("$hud_snappoint"))
			{
				UnityEngine.Object.DestroyImmediate(item.gameObject);
			}
		}
		array = new string[12]
		{
			"slot1", "slot2", "slot3", "slot4", "done1", "done2", "done3", "done4", "burnt1", "burnt2",
			"burnt3", "burnt4"
		};
		foreach (string name3 in array)
		{
			Remove(obj, name3);
		}
		smelter.m_name = title;
		ref string addOreTooltip = ref smelter.m_addOreTooltip;
		string text;
		if (pan)
		{
			text = Tr.T("Add stones");
		}
		else
		{
			text = (smoke ? Tr.T("Add food to smoke") : Tr.T("Add food to dry"));
		}
		addOreTooltip = text;
		smelter.m_maxOre = 12;
		smelter.m_maxFuel = 50;
		smelter.m_fuelPerProduct = 4;
		smelter.m_secPerProduct = 1800f;
		if (pan)
		{
			smelter.m_maxOre = 20;
			smelter.m_maxFuel = 40;
			smelter.m_addOreTooltip = "$piece_smelter_additem";
			smelter.m_fuelPerProduct = 1;
			smelter.m_secPerProduct = 30f;
		}
		smelter.m_spawnStack = false;
		smelter.m_requiresRoof = false;
		smelter.m_roofCheckPoint = null;
		smelter.m_windmill = null;
		smelter.m_smokeSpawner = null;
		smelter.m_haveFuelObject = null;
		smelter.m_haveOreObject = null;
		smelter.m_noOreObject = null;
		smelter.m_disabledObject = null;
		smelter.m_animators = new Animator[0];
		smelter.m_addOreAnimationDuration = 0f;
		GameObject prefab = PrefabManager.Instance.GetPrefab("Wood");
		smelter.m_fuelItem = prefab.GetComponent<ItemDrop>();
		smelter.m_conversion = new List<Smelter.ItemConversion>();
		if (pan)
		{
			GameObject prefab2 = PrefabManager.Instance.GetPrefab("Stone");
			GameObject prefab3 = PrefabManager.Instance.GetPrefab("IT_Kaolin");
			if (!prefab2 || !prefab3)
			{
				throw new Exception("Stone or Kaolin prefab missing");
			}
			GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab("IT_PanStone", prefab2);
			smelter.m_conversion.Add(new Smelter.ItemConversion
			{
				m_from = gameObject.GetComponent<ItemDrop>(),
				m_to = prefab3.GetComponent<ItemDrop>()
			});
		}
		else
		{
			FoodDefinition[] all = FoodCatalog.All;
			foreach (FoodDefinition foodDefinition in all)
			{
				if (foodDefinition.Smoked == smoke)
				{
					GameObject prefab4 = PrefabManager.Instance.GetPrefab(foodDefinition.Source);
					GameObject prefab5 = PrefabManager.Instance.GetPrefab(foodDefinition.Prefab);
					if ((bool)prefab4 && (bool)prefab5 && (bool)prefab4.GetComponent<ItemDrop>() && (bool)prefab5.GetComponent<ItemDrop>())
					{
						smelter.m_conversion.Add(new Smelter.ItemConversion
						{
							m_from = prefab4.GetComponent<ItemDrop>(),
							m_to = prefab5.GetComponent<ItemDrop>()
						});
					}
				}
			}
		}
		RnrFoodMachine rnrFoodMachine = null;
		if (pan)
		{
			obj.AddComponent<RnrSaltPan>();
		}
		else
		{
			rnrFoodMachine = obj.AddComponent<RnrFoodMachine>();
			rnrFoodMachine.Smoke = smoke;
		}
		Vector3 at;
		Vector3 size;
		Vector3 at2;
		Vector3 size2;
		Vector3 localPosition;
		Vector3 vector;
		Vector3 vector2;
		Vector3 vector3;
		if (pan)
		{
			Body(obj, new Vector3(0f, 0.4f, -0.06f), new Vector3(1.7f, 0.8f, 1.5f));
			Body(obj, new Vector3(0f, 0.8f, -0.05f), new Vector3(1.5f, 0.5f, 1.4f));
			at = new Vector3(0f, 1.17f, 0f);
			size = new Vector3(1.3f, 0.3f, 1.2f);
			at2 = new Vector3(-0.05f, 0.32f, 0.86f);
			size2 = new Vector3(1.1f, 0.5f, 0.4f);
			localPosition = new Vector3(-0.05f, 0.5f, 1.5f);
			vector = new Vector3(-0.05f, 0.2f, 0.5f);
			vector2 = new Vector3(-0.05f, 0.45f, 0.85f);
			vector3 = new Vector3(0f, 1.3f, 0f);
		}
		else if (smoke)
		{
			Body(obj, new Vector3(0f, 0.27f, -0.168f), new Vector3(1.47f, 0.54f, 1.33f));
			Body(obj, new Vector3(0f, 0.775f, -0.17f), new Vector3(1.16f, 0.46f, 1.14f));
			Body(obj, new Vector3(0f, 1.275f, -0.17f), new Vector3(1f, 0.55f, 1.02f));
			Body(obj, new Vector3(0f, 1.65f, -0.13f), new Vector3(0.78f, 0.2f, 0.74f));
			Body(obj, new Vector3(0f, 1.87f, -0.18f), new Vector3(0.38f, 0.26f, 0.38f));
			at = new Vector3(0f, 1.04f, 0.66f);
			size = new Vector3(0.6f, 0.76f, 0.44f);
			at2 = new Vector3(-0.05f, 0.36f, 0.72f);
			size2 = new Vector3(1f, 0.62f, 0.44f);
			localPosition = new Vector3(0f, 0.7f, 1.3f);
			vector = new Vector3(-0.04f, 0.17f, 0.5f);
			vector2 = new Vector3(-0.04f, 0.45f, 0.8f);
			vector3 = new Vector3(0f, 2.05f, -0.18f);
			rnrFoodMachine.SlotPositions = new Vector3[3]
			{
				new Vector3(0f, 0.695f, 0.1f),
				new Vector3(0f, 0.985f, 0.1f),
				new Vector3(0f, 1.215f, 0.1f)
			};
			rnrFoodMachine.SlotSize = 0.3f;
			rnrFoodMachine.SlotHeights = new float[3] { 0.19f, 0.145f, 0.125f };
		}
		else
		{
			Body(obj, new Vector3(0f, 0.31f, -0.12f), new Vector3(1.7f, 0.62f, 1f));
			Body(obj, new Vector3(-0.77f, 0.95f, -0.1f), new Vector3(0.18f, 1.9f, 1.1f));
			Body(obj, new Vector3(0.69f, 0.95f, -0.1f), new Vector3(0.26f, 1.9f, 1.1f));
			at = new Vector3(0f, 1.2f, 0.05f);
			size = new Vector3(1.2f, 1.15f, 0.7f);
			at2 = new Vector3(0.04f, 0.31f, 0.62f);
			size2 = new Vector3(1.1f, 0.62f, 0.4f);
			localPosition = new Vector3(0.1f, 0.6f, 1.1f);
			vector = new Vector3(0.02f, 0.17f, 0.3f);
			vector2 = new Vector3(0f, 0.45f, 0.62f);
			vector3 = new Vector3(0f, 1.95f, -0.05f);
			List<Vector3> list = new List<Vector3>();
			float[] array2 = new float[3] { 0.79f, 1.18f, 1.68f };
			foreach (float y in array2)
			{
				float[] array3 = new float[4] { -0.45f, -0.15f, 0.15f, 0.45f };
				foreach (float x in array3)
				{
					list.Add(new Vector3(x, y, -0.05f));
				}
			}
			rnrFoodMachine.SlotPositions = list.ToArray();
			rnrFoodMachine.SlotSize = 0.27f;
		}
		Place(smelter.m_addOreSwitch.transform, at, size);
		Place(smelter.m_addWoodSwitch.transform, at2, size2);
		Renderer[] componentsInChildren3 = smelter.m_addWoodSwitch.GetComponentsInChildren<Renderer>(includeInactive: true);
		for (int i = 0; i < componentsInChildren3.Length; i++)
		{
			componentsInChildren3[i].enabled = false;
		}
		if ((bool)smelter.m_outputPoint)
		{
			smelter.m_outputPoint.localPosition = localPosition;
			smelter.m_outputPoint.localRotation = Quaternion.identity;
		}
		Transform transform5 = (smelter.m_enabledObject ? smelter.m_enabledObject.transform : null);
		if (!transform5)
		{
			return;
		}
		transform5.localPosition = vector;
		transform5.localRotation = Quaternion.identity;
		Component[] componentsInChildren4 = transform5.GetComponentsInChildren<Component>(includeInactive: true);
		foreach (Component component2 in componentsInChildren4)
		{
			if ((bool)component2)
			{
				switch (component2.GetType().Name)
				{
				case "SmokeSpawner":
				case "EffectArea":
				case "Aoe":
					UnityEngine.Object.Destroy(component2);
					break;
				}
			}
		}
		Transform[] componentsInChildren5 = transform5.GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform6 in componentsInChildren5)
		{
			if (transform6.name == "flames (1)" || transform6.name == "flames")
			{
				transform6.localPosition = Vector3.zero;
				transform6.localScale = Vector3.one * 0.45f;
			}
			else if (transform6.name == "sparcs (1)" || transform6.name == "sparcs")
			{
				transform6.localPosition = new Vector3(0f, 0.04f, 0.05f);
				transform6.localScale = Vector3.one * 0.45f;
			}
			else if (transform6.name == "flare")
			{
				transform6.localPosition = new Vector3(0f, 0.08f, 0.08f);
				transform6.localScale = Vector3.one * 0.45f;
			}
			else if (transform6.name == "Point light")
			{
				transform6.localPosition = vector2 - vector;
				Light component3 = transform6.GetComponent<Light>();
				if ((bool)component3)
				{
					component3.range *= 0.5f;
					component3.intensity *= 0.6f;
				}
			}
			else if (transform6.name == "smoke")
			{
				transform6.localPosition = vector3 - vector;
				transform6.localScale = Vector3.one * 0.6f;
				transform6.gameObject.SetActive(value: true);
			}
			else if (transform6.name == "logs_glowing" || transform6.name == "Quad (1)")
			{
				transform6.gameObject.SetActive(value: false);
			}
		}
	}

	private static void Place(Transform zone, Vector3 at, Vector3 size)
	{
		zone.localPosition = at;
		zone.localRotation = Quaternion.identity;
		BoxCollider component = zone.GetComponent<BoxCollider>();
		if ((bool)component)
		{
			component.center = Vector3.zero;
			component.size = size;
		}
	}

	private static void Body(GameObject parent, Vector3 center, Vector3 size)
	{
		GameObject gameObject = new GameObject("RNR body");
		gameObject.layer = parent.layer;
		gameObject.transform.SetParent(parent.transform, worldPositionStays: false);
		gameObject.transform.localPosition = center;
		gameObject.AddComponent<BoxCollider>().size = size;
	}
}
