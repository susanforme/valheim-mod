using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Roots;

internal static class GardenObjects
{
	internal static readonly Dictionary<string, GameObject> Items = new Dictionary<string, GameObject>();

	internal static int Pieces;

	internal static readonly string[] Ids = new string[12]
	{
		"MosquitoNet", "RosemaryRoot", "LiveFlytrap", "OysterMushroom", "OysterMycelium", "Clay", "Fly", "RosemaryLeaves", "Kaolin", "FishBile",
		"SunflowerOil", "PressCrank"
	};

	internal static readonly string[] Names = new string[12]
	{
		Tr.N("Mosquito Net"),
		Tr.N("Rosemary Root"),
		Tr.N("Live Flytrap"),
		Tr.N("Oyster Mushroom"),
		Tr.N("Oyster Mushroom Mycelium"),
		Tr.N("Clay"),
		Tr.N("Fly"),
		Tr.N("Rosemary Sprigs"),
		Tr.N("Kaolin"),
		Tr.N("Fish Bile"),
		Tr.N("Sunflower Oil"),
		Tr.N("Press Crank")
	};

	internal static readonly string[] Descriptions = new string[12]
	{
		Tr.N("A knotted rope net, the heart of a mosquito trap. Carry it to a stand of fine wood."),
		Tr.N("A tangle of fragrant rosemary roots with soil still clinging to them. Plant three in a planter."),
		Tr.N("A carnivorous plant with a hungry grip. It even bites fingers!"),
		Tr.N("A pale, silvery oyster mushroom with a mild, earthy smell. A gentle remedy for weary bodies."),
		Tr.N("A mushroom with fine white threads at the base. Press it into a log to start a new colony."),
		Tr.N("Sticky grey clay. Shape it, fire it and it keeps its form for good."),
		Tr.N("A fat, buzzing fly caught in a flytrap. Its wings still twitch. Potion makers will pay for these."),
		Tr.N("Fresh sprigs of rosemary. Sharp, resinous and good for the lungs."),
		Tr.N("Soft, snow-white china clay boiled out of ordinary stone. Pure enough to fire into porcelain."),
		Tr.N("A bitter green bile scraped from fish. Brewers stir it into potions that fight poison."),
		Tr.N("Golden oil pressed from sunflower seeds. Smooth, mild and perfect for mellowing a potion."),
		Tr.N("A heavy wooden bar for turning the screw of a press. Without it a screw press is just a pile of timber.")
	};

	internal static void Register(Action<string> error)
	{
		for (int i = 0; i < Ids.Length; i++)
		{
			try
			{
				Item(i);
			}
			catch (Exception ex)
			{
				error("Garden item " + Ids[i] + ": " + ex);
			}
		}
		for (int j = 0; j < 8; j++)
		{
			try
			{
				Piece(j);
			}
			catch (Exception ex2)
			{
				error("Garden piece " + j + ": " + ex2);
			}
		}
		try
		{
			Potions.Register(error);
		}
		catch (Exception ex3)
		{
			error("Improved potions: " + ex3);
		}
		RootsModule.Log("Garden pieces: " + Pieces + "/8; items " + Items.Count + "/" + Ids.Length);
	}

	private static Sprite Icon(string name, Sprite fallback)
	{
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("RNR.Garden." + name + ".png");
		if (stream == null)
		{
			throw new Exception("Missing icon " + name);
		}
		byte[] array = new byte[stream.Length];
		stream.Read(array, 0, array.Length);
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
		texture2D.LoadImage(array);
		texture2D.filterMode = FilterMode.Point;
		return IconSizing.Fit(texture2D, fallback, 0.94f);
	}

	private static void Item(int i)
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab("Carrot");
		GameObject gameObject = RootsModule.Clone("IT_" + Ids[i], prefab);
		ItemDrop.ItemData.SharedData sharedData = new ItemDrop.ItemData.SharedData();
		FieldInfo[] fields = typeof(ItemDrop.ItemData.SharedData).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (FieldInfo fieldInfo in fields)
		{
			fieldInfo.SetValue(sharedData, fieldInfo.GetValue(prefab.GetComponent<ItemDrop>().m_itemData.m_shared));
		}
		gameObject.GetComponent<ItemDrop>().m_itemData = new ItemDrop.ItemData
		{
			m_shared = sharedData,
			m_dropPrefab = gameObject
		};
		ItemKit.Apply(sharedData, "IT_" + Ids[i], ItemRole.Loot);
		sharedData.m_name = Names[i];
		sharedData.m_description = Tr.T(Descriptions[i]);
		sharedData.m_itemType = ItemDrop.ItemData.ItemType.Material;
		sharedData.m_food = 0f;
		sharedData.m_foodStamina = 0f;
		sharedData.m_foodEitr = 0f;
		sharedData.m_foodBurnTime = 0f;
		sharedData.m_buildPieces = null;
		sharedData.m_appendToolTip = null;
		sharedData.m_maxStackSize = 50;
		sharedData.m_weight = 0.1f;
		sharedData.m_icons = new Sprite[1] { Icon(Ids[i], sharedData.m_icons[0]) };
		PlantModels.HideOriginal(gameObject);
		if (Ids[i] == "PressCrank")
		{
			GardenVisual.PlaceModel(gameObject, "crank", 1f, Vector3.zero, Vector3.zero);
		}
		else
		{
			GardenVisual.Item(gameObject, i);
		}
		if (!ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false)))
		{
			throw new Exception("Registration rejected");
		}
		Items.Add(Ids[i], gameObject);
	}

	private static RequirementConfig Req(string id, int amount)
	{
		return new RequirementConfig
		{
			Item = id,
			Amount = amount,
			Recover = true
		};
	}

	private static void Free(Piece piece)
	{
		piece.m_groundOnly = false;
		piece.m_groundPiece = false;
		piece.m_notOnWood = false;
		piece.m_notOnFloor = false;
		piece.m_notOnTiltingSurface = false;
		piece.m_cultivatedGroundOnly = false;
		piece.m_spaceRequirement = 0f;
		piece.m_noClipping = false;
	}

	private static void PiecePan()
	{
		GameObject gameObject = RootsModule.Clone("IT_SaltPan", "piece_oven");
		Free(gameObject.GetComponent<Piece>());
		GardenVisual.Piece(gameObject, 6);
		Processing.Configure(gameObject, smoke: false, "Clay Salt Pan", pan: true);
		GameObject gameObject2 = new GameObject("snap");
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		gameObject2.tag = "snappoint";
		Sprite icon = Icon("SaltPan", PrefabManager.Instance.GetPrefab("Stone").GetComponent<ItemDrop>().m_itemData.m_shared.m_icons[0]);
		RequirementConfig[] requirements = new RequirementConfig[2]
		{
			Req("Stone", 20),
			Req("IT_Clay", 1)
		};
		if (!PieceManager.Instance.AddPiece(new CustomPiece(gameObject, fixReference: true, new PieceConfig
		{
			Name = "Clay Salt Pan",
			CraftingStation = "piece_workbench",
			Description = Tr.T("Boils stone down to Kaolin. Put stones in from the top and burn any wood below. Four stones make one Kaolin, which drops in front of the pan."),
			PieceTable = "Hammer",
			Category = "Crafting",
			Icon = icon,
			Requirements = requirements
		})))
		{
			throw new Exception("Piece registration rejected");
		}
		Pieces++;
	}

	private static void PiecePress()
	{
		GameObject gameObject = RootsModule.Clone("IT_ScrewPress", "cauldron_ext5_mortarandpestle");
		PlantModels.HideOriginal(gameObject);
		GardenVisual.Piece(gameObject, 7);
		CraftingStation component = PrefabManager.Instance.GetPrefab("piece_preptable").GetComponent<CraftingStation>();
		gameObject.GetComponent<StationExtension>().m_craftingStation = component;
		gameObject.GetComponent<Piece>().m_craftingStation = component;
		Sprite icon = Icon("ScrewPress", PrefabManager.Instance.GetPrefab("Stone").GetComponent<ItemDrop>().m_itemData.m_shared.m_icons[0]);
		RequirementConfig[] requirements = new RequirementConfig[4]
		{
			Req("FineWood", 10),
			Req("BronzeNails", 5),
			Req("Stone", 5),
			Req("IT_PressCrank", 1)
		};
		if (!PieceManager.Instance.AddPiece(new CustomPiece(gameObject, fixReference: true, new PieceConfig
		{
			Name = "Screw Press",
			Description = Tr.T("An addition to the Food Preparation Table. Unlocks pressing Sunflower Oil from Sunflower Heads and Fish Bile from fish and serpent meat."),
			PieceTable = "Hammer",
			Category = "Crafting",
			Icon = icon,
			Requirements = requirements
		})))
		{
			throw new Exception("Piece registration rejected");
		}
		Pieces++;
		Recipes();
	}

	private static void Recipes()
	{
		Add("IT_Recipe_SunflowerOil", "IT_SunflowerOil", 1, "IT_SunflowerHead", 1);
		SortedDictionary<int, List<string>> sortedDictionary = new SortedDictionary<int, List<string>>();
		string[] array = new string[12]
		{
			"Fish1", "Fish2", "Fish3", "Fish4_cave", "Fish5", "Fish6", "Fish7", "Fish8", "Fish9", "Fish10",
			"Fish11", "Fish12"
		};
		foreach (string text in array)
		{
			GameObject prefab = PrefabManager.Instance.GetPrefab(text);
			if ((bool)prefab)
			{
				string name = prefab.GetComponent<ItemDrop>().m_itemData.m_shared.m_name;
				string text2 = Localization.instance.Localize(name);
				int key = Potions.BileYield(text2);
				RootsModule.Log("Fish bile: " + text + " (" + text2 + ") -> " + key);
				if (!sortedDictionary.TryGetValue(key, out var value))
				{
					value = (sortedDictionary[key] = new List<string>());
				}
				value.Add(text);
			}
		}
		array = new string[2] { "SerpentMeat", "BoneMawSerpentMeat" };
		foreach (string item in array)
		{
			if (!sortedDictionary.TryGetValue(5, out var value2))
			{
				value2 = (sortedDictionary[5] = new List<string>());
			}
			value2.Add(item);
		}
		foreach (KeyValuePair<int, List<string>> item2 in sortedDictionary)
		{
			AddAny("IT_Recipe_FishBile_x" + item2.Key, "IT_FishBile", item2.Key, item2.Value.ToArray(), 1);
		}
		static void Add(string name2, string item2, int amount, string material, int count)
		{
			AddAny(name2, item2, amount, new string[1] { material }, count);
		}
		static void AddAny(string text3, string item2, int amount, string[] materials, int count)
		{
			try
			{
				RecipeConfig recipeConfig = new RecipeConfig
				{
					Name = text3,
					Item = item2,
					Amount = amount,
					CraftingStation = "piece_preptable",
					MinStationLevel = 2,
					RequireOnlyOneIngredient = (materials.Length > 1),
					Requirements = materials.Select((string m) => new RequirementConfig
					{
						Item = m,
						Amount = count
					}).ToArray()
				};
				WorldCheck.RecipeTried(text3, item2);
				if (!ItemManager.Instance.AddRecipe(new CustomRecipe(recipeConfig)))
				{
					RootsModule.Log("Recipe rejected: " + text3);
					WorldCheck.RecipeRejected(text3, "the game rejected it");
				}
			}
			catch (Exception ex)
			{
				RootsModule.Log("Recipe " + text3 + ": " + ex.Message);
				WorldCheck.RecipeRejected(text3, ex.Message);
			}
		}
	}

	private static void PieceOven(int i)
	{
		bool flag = i == 5;
		string[] array = new string[6] { "MosquitoTrap", "RosemaryPlanter", "FlytrapPlanter", "OysterWall", "DryingRack", "Smokehouse" };
		string[] array2 = new string[6] { "Mosquito Trap", "Rosemary Planter", "Potted Flytrap", "Oyster Mushroom Wall Planter", "Wicker Drying Rack", "Clay Smokehouse" };
		GameObject gameObject = RootsModule.Clone("IT_" + array[i], "piece_oven");
		Piece component = gameObject.GetComponent<Piece>();
		component.m_groundOnly = false;
		component.m_groundPiece = false;
		component.m_notOnWood = false;
		component.m_notOnFloor = false;
		component.m_notOnTiltingSurface = false;
		component.m_cultivatedGroundOnly = false;
		component.m_spaceRequirement = 0f;
		component.m_noClipping = false;
		GardenVisual.Piece(gameObject, i);
		Processing.Configure(gameObject, flag, array2[i]);
		GameObject gameObject2 = new GameObject("snap");
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		gameObject2.tag = "snappoint";
		RequirementConfig[] requirements = ((!flag) ? new RequirementConfig[4]
		{
			Req("Wood", 20),
			Req("RoundLog", 5),
			Req("Stone", 5),
			Req("IT_Clay", 1)
		} : new RequirementConfig[4]
		{
			Req("Stone", 20),
			Req("Wood", 5),
			Req("RoundLog", 10),
			Req("IT_Clay", 1)
		});
		Sprite icon = Icon(array[i], PrefabManager.Instance.GetPrefab("Stone").GetComponent<ItemDrop>().m_itemData.m_shared.m_icons[0]);
		string description = (flag ? Tr.T("Smokes food over a wood fire. Load up to 12 foods; one is finished every game day and uses 4 wood. The wood you burn sets the quality of the food.") : Tr.T("Dries food over a wood fire. Load up to 12 foods; one is finished every game day and uses 4 wood. The wood you burn sets the quality of the food."));
		if (!PieceManager.Instance.AddPiece(new CustomPiece(gameObject, fixReference: true, new PieceConfig
		{
			Name = array2[i],
			CraftingStation = "piece_workbench",
			Description = description,
			PieceTable = "Hammer",
			Category = "Crafting",
			Icon = icon,
			Requirements = requirements
		})))
		{
			throw new Exception("Piece registration rejected");
		}
		Pieces++;
	}

	private static void Piece(int i)
	{
		switch (i)
		{
		case 4:
		case 5:
			PieceOven(i);
			return;
		case 6:
			PiecePan();
			return;
		case 7:
			PiecePress();
			return;
		}
		string[] array = new string[6] { "MosquitoTrap", "RosemaryPlanter", "FlytrapPlanter", "OysterWall", "DryingRack", "Smokehouse" };
		string[] array2 = new string[6] { "Mosquito Trap", "Rosemary Planter", "Potted Flytrap", "Oyster Mushroom Wall Planter", "Wicker Drying Rack", "Clay Smokehouse" };
		GameObject gameObject = RootsModule.Clone("IT_" + array[i], "piece_beehive");
		PlantModels.HideOriginal(gameObject);
		StripHiveEffects(gameObject, i == 1 || i == 2 || i == 5);
		Beehive component = gameObject.GetComponent<Beehive>();
		Piece component2 = gameObject.GetComponent<Piece>();
		component2.m_groundOnly = false;
		component2.m_groundPiece = false;
		component2.m_notOnWood = false;
		component2.m_notOnFloor = false;
		component2.m_notOnTiltingSurface = false;
		component2.m_cultivatedGroundOnly = false;
		component2.m_spaceRequirement = 0f;
		component2.m_noClipping = false;
		Collider[] componentsInChildren = gameObject.GetComponentsInChildren<Collider>(includeInactive: true);
		for (int j = 0; j < componentsInChildren.Length; j++)
		{
			componentsInChildren[j].enabled = false;
		}
		Vector3 size = i switch
		{
			4 => new Vector3(1.65f, 1.9f, 1.45f),
			3 => new Vector3(1.04f, 2f, 0.86f),
			2 => new Vector3(0.9f, 1.25f, 0.9f),
			1 => new Vector3(2f, 0.9f, 1f),
			0 => new Vector3(1f, 2.5f, 1f),
			_ => new Vector3(1.5f, 2f, 1.7f),
		};
		if (i < 4)
		{
			BoxCollider boxCollider = gameObject.AddComponent<BoxCollider>();
			boxCollider.size = size;
			boxCollider.center = new Vector3(0f, size.y / 2f, 0f);
		}
		GameObject[] array3 = GardenVisual.Piece(gameObject, i);
		GameObject gameObject2 = new GameObject("snap");
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		gameObject2.tag = "snappoint";
		RequirementConfig[] requirements = i switch
		{
			4 => new RequirementConfig[3]
			{
				Req("Wood", 30),
				Req("FineWood", 10),
				Req("Resin", 10)
			},
			3 => new RequirementConfig[1] { Req("IT_OysterMycelium", 1) },
			2 => new RequirementConfig[2]
			{
				Req("Stone", 3),
				Req("IT_LiveFlytrap", 1)
			},
			1 => new RequirementConfig[2]
			{
				Req("Stone", 3),
				Req("IT_RosemaryRoot", 1)
			},
			0 => new RequirementConfig[2]
			{
				Req("IT_MosquitoNet", 1),
				Req("FineWood", 4)
			},
			_ => new RequirementConfig[3]
			{
				Req("Stone", 30),
				Req("IT_Clay", 20),
				Req("Wood", 20)
			},
		};
		if (i == 0 || i == 2)
		{
			RnrInsectProducer rnrInsectProducer = gameObject.AddComponent<RnrInsectProducer>();
			rnrInsectProducer.Flies = i == 2;
			rnrInsectProducer.Radius = Math.Max(0.1f, ((i == 2) ? RootsModule.FlytrapSpacing : RootsModule.MosquitoSpacing).Value);
			GameObject gameObject3 = ((i == 0) ? PrefabManager.Instance.GetPrefab("Needle") : Items["Fly"]);
			component.m_name = array2[i];
			component.m_honeyItem = gameObject3.GetComponent<ItemDrop>();
			component.m_secPerUnit = 1200f;
			component.m_maxHoney = 4;
			component.m_effectOnlyInDaylight = false;
			component.m_maxCover = 0f;
			component.m_biome = (Heightmap.Biome)(-1);
			component.m_extractText = "Collect";
			component.m_checkText = "Check";
			component.m_happyText = "";
			component.m_sleepText = "";
			component.m_areaText = "";
			component.m_freespaceText = "";
			component.m_beeEffect = new GameObject("Insects disabled");
			component.m_beeEffect.transform.SetParent(gameObject.transform, worldPositionStays: false);
			component.m_spawnPoint = new GameObject("Output").transform;
			component.m_spawnPoint.SetParent(gameObject.transform, worldPositionStays: false);
			component.m_spawnPoint.localPosition = new Vector3(0f, 0.5f, 0.8f);
			component.m_spawnEffect = new EffectList();
		}
		else
		{
			UnityEngine.Object.DestroyImmediate(component);
			Pickable pickable = gameObject.AddComponent<Pickable>();
			pickable.m_itemPrefab = Items[(i == 1) ? "RosemaryLeaves" : "OysterMushroom"];
			pickable.m_amount = 3;
			pickable.m_overrideName = array2[i];
			pickable.m_respawnTimeMinutes = ((i == 3) ? RootsModule.OysterRegrowMinutes.Value : RootsModule.RosemaryRegrowMinutes.Value);
			pickable.m_hideWhenPicked = array3[1];
			pickable.m_defaultPicked = true;
			pickable.m_defaultEnabled = true;
			pickable.m_respawnTimeInitMin = 0f;
			pickable.m_respawnTimeInitMax = 0f;
			pickable.m_extraDrops = new DropTable();
			pickable.m_hoverOffset = 0.7f;
			gameObject.AddComponent<RnrPickTuning>().Kind = ((i == 3) ? "oyster" : "rosemary");
			RnrGardenStages rnrGardenStages = gameObject.AddComponent<RnrGardenStages>();
			rnrGardenStages.Trimmed = array3[0];
			rnrGardenStages.Grown = array3[1];
		}
		Sprite icon = Icon(array[i], PrefabManager.Instance.GetPrefab("Stone").GetComponent<ItemDrop>().m_itemData.m_shared.m_icons[0]);
		if (!PieceManager.Instance.AddPiece(new CustomPiece(gameObject, fixReference: true, new PieceConfig
		{
			Name = array2[i],
			CraftingStation = "piece_workbench",
			Description = i switch
			{
				3 => Tr.T("Gives 3 oyster mushrooms every 45 minutes."),
				5 => Tr.T("Smokes food over a wood fire. Load up to 12 foods; one is finished every game day. The wood you burn sets the quality."),
				4 => Tr.T("Dries food over a wood fire. Load up to 12 foods; one is finished every game day. The wood you burn sets the quality."),
				2 => Tr.T("Produces 1 Fly every 20 minutes, day and night. Flies do not fly in the rain. Keep planters at least 3 m apart."),
				0 => Tr.T("Produces 1 Needle every 20 minutes, day and night. Mosquitoes do not fly in the rain. Keep traps at least 3 m apart."),
				_ => Tr.T("Gives 3 rosemary leaves every 90 minutes."),
			},
			PieceTable = "Hammer",
			Category = "Crafting",
			Icon = icon,
			Requirements = requirements
		})))
		{
			throw new Exception("Piece registration rejected");
		}
		Pieces++;
	}

	private static void StripHiveEffects(GameObject obj, bool stone)
	{
		MonoBehaviour[] components = obj.GetComponents<MonoBehaviour>();
		foreach (MonoBehaviour monoBehaviour in components)
		{
			if ((bool)monoBehaviour && monoBehaviour.GetType().GetField("m_spawnOnDamage", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) != null)
			{
				UnityEngine.Object.DestroyImmediate(monoBehaviour);
			}
		}
		Transform[] componentsInChildren = obj.GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform in componentsInChildren)
		{
			if ((bool)transform && transform != obj.transform && transform.name == "BeeEffect")
			{
				UnityEngine.Object.DestroyImmediate(transform.gameObject);
			}
		}
		ZSFX[] componentsInChildren2 = obj.GetComponentsInChildren<ZSFX>(includeInactive: true);
		foreach (ZSFX zSFX in componentsInChildren2)
		{
			if ((bool)zSFX)
			{
				UnityEngine.Object.DestroyImmediate(zSFX.gameObject);
			}
		}
		Component[] componentsInChildren3 = obj.GetComponentsInChildren<Component>(includeInactive: true);
		foreach (Component component in componentsInChildren3)
		{
			if ((bool)component)
			{
				string name = component.GetType().Name;
				if (name == "AudioSource")
				{
					UnityEngine.Object.DestroyImmediate(component);
				}
				else if (name == "ParticleSystem" && component.gameObject != obj)
				{
					UnityEngine.Object.DestroyImmediate(component.gameObject);
				}
			}
		}
		Beehive component2 = obj.GetComponent<Beehive>();
		if ((bool)component2)
		{
			component2.m_spawnEffect = new EffectList();
		}
		WearNTear component3 = obj.GetComponent<WearNTear>();
		if ((bool)component3)
		{
			GameObject prefab = PrefabManager.Instance.GetPrefab(stone ? "stone_wall_1x1" : "wood_beam");
			WearNTear wearNTear = (prefab ? prefab.GetComponent<WearNTear>() : null);
			if ((bool)wearNTear)
			{
				component3.m_hitEffect = wearNTear.m_hitEffect;
				component3.m_destroyedEffect = wearNTear.m_destroyedEffect;
				component3.m_switchEffect = wearNTear.m_switchEffect;
			}
			else
			{
				component3.m_hitEffect = new EffectList();
				component3.m_destroyedEffect = new EffectList();
				component3.m_switchEffect = new EffectList();
			}
		}
	}

	internal static void Status(Terminal t)
	{
		t.AddString("Garden: " + Pieces + "/8 pieces; " + Items.Count + "/" + Ids.Length + " items");
	}

	internal static bool Command(string[] a, Terminal t)
	{
		if (a.Length == 2 && a[0] == "garden" && a[1] == "nearby")
		{
			RnrInsectProducer.Nearby(t);
			return true;
		}
		if (a.Length == 1 && a[0] == "garden")
		{
			Status(t);
			foreach (KeyValuePair<string, GameObject> item in Items)
			{
				t.AddString("IT_" + item.Key);
			}
			return true;
		}
		if (a.Length < 2 || a[0] != "spawn" || a[1] != "garden")
		{
			return false;
		}
		int result = 1;
		if (a.Length > 3 || (a.Length == 3 && (!int.TryParse(a[2], out result) || result < 1 || result > 50)))
		{
			t.AddString("it spawn garden [1–50]");
			return true;
		}
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer || !ZNetScene.instance)
		{
			t.AddString("Enter a world first.");
			return true;
		}
		int num = 0;
		foreach (KeyValuePair<string, GameObject> item2 in Items)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab("IT_" + item2.Key);
			if ((bool)prefab)
			{
				UnityEngine.Object.Instantiate(prefab, localPlayer.transform.position + localPlayer.transform.forward * 2f + localPlayer.transform.right * ((float)num++ * 0.4f - 1.4f) + Vector3.up, Quaternion.identity).GetComponent<ItemDrop>().SetStack(result);
			}
		}
		Status(t);
		return true;
	}
}
