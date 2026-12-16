using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Configuration;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Roots;

internal static class RootsModule
{
	internal static readonly Dictionary<string, FoodDefinition> Registered = new Dictionary<string, FoodDefinition>();

	internal static readonly Dictionary<string, FoodDefinition[]> Tiers = new Dictionary<string, FoodDefinition[]>();

	internal static BaseUnityPlugin Host;

	internal static ConfigEntry<float> MosquitoSpacing;

	internal static ConfigEntry<float> FlytrapSpacing;

	internal static ConfigEntry<float> OysterRegrowMinutes;

	internal static ConfigEntry<float> RosemaryRegrowMinutes;

	internal static ConfigEntry<float> FlowerRegrowMinutes;

	internal static ConfigEntry<int> FlowersPerPick;

	internal static ConfigEntry<ItemSource> ItemSourceSetting;

	internal static ConfigEntry<float> SmokehouseMinutes;

	internal static ConfigEntry<float> DryingRackMinutes;

	internal static readonly HashSet<string> Recorded = new HashSet<string>();

	private static HashSet<string> catalogNames;

	internal static readonly Dictionary<string, ConfigEntry<float>> WildPercent = new Dictionary<string, ConfigEntry<float>>();

	private static bool registered;

	internal static bool QuestRewards => ItemSources.QuestRewards;

	internal static void Log(string message)
	{
		if (Regex.IsMatch(message, "fail|rejected|missing|could not|not found", RegexOptions.IgnoreCase))
		{
			Plugin.Log.LogWarning(message);
		}
		else
		{
			Plugin.Log.LogDebug(message);
		}
	}

	internal static bool Own(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return false;
		}
		if (Recorded.Contains(name))
		{
			return true;
		}
		if (catalogNames == null)
		{
			catalogNames = new HashSet<string>();
			string[] ids = GardenObjects.Ids;
			foreach (string text in ids)
			{
				catalogNames.Add("IT_" + text);
			}
			PlantItem[] items = PlantCatalog.Items;
			foreach (PlantItem plantItem in items)
			{
				catalogNames.Add(plantItem.Prefab);
			}
			FoodDefinition[] all = FoodCatalog.All;
			foreach (FoodDefinition foodDefinition in all)
			{
				int[] array = new int[3] { 1, 2, 3 };
				foreach (int tier in array)
				{
					catalogNames.Add(foodDefinition.WithTier(tier).Prefab);
				}
			}
		}
		return catalogNames.Contains(name);
	}

	internal static GameObject Clone(string name, GameObject source)
	{
		Recorded.Add(name);
		return PrefabManager.Instance.CreateClonedPrefab(name, source);
	}

	internal static GameObject Clone(string name, string source)
	{
		Recorded.Add(name);
		return PrefabManager.Instance.CreateClonedPrefab(name, source);
	}

	private static ConfigEntry<T> Synced<T>(ConfigFile config, string key, T value, string description, int order, AcceptableValueBase range = null)
	{
		return config.Bind("Settings - RootAndRemedies", key, value, new ConfigDescription(description, range, ConfigLayout.Attr(order, admin: true)));
	}

	private static void Wild(ConfigFile config, string label, float percent, int order, params string[] prefabs)
	{
		ConfigEntry<float> value = Synced(config, "Open world - " + label, percent, "Chance (%) that one " + label + ((label == "Green mushroom") ? " pair" : "") + " spawns in each newly generated 64x64 m zone of its biome (also with 'it world force'). 0 = never.", order, new AcceptableValueRange<float>(0f, 99f));
		foreach (string key in prefabs)
		{
			WildPercent[key] = value;
		}
	}

	internal static void Bind(ConfigFile config)
	{
		ItemSourceSetting = Synced(config, "Items - ItemSource", ItemSource.Quests, "Where the garden items (clay, seeds, mosquito net ...) come from. Quests: from the quests. World: rare seeds in the world and items in chests. Both: both ways. Applies to newly explored areas and chests.", 100);
		MosquitoSpacing = Synced(config, "MosquitoTrapSpacing", 3f, "Minimum distance in metres between mosquito traps.", 90);
		FlytrapSpacing = Synced(config, "FlytrapSpacing", 3f, "Minimum distance in metres between flytrap planters.", 80);
		SmokehouseMinutes = Synced(config, "SmokehouseMinutes", 30f, "Minutes the smokehouse needs for one food (30 = one game day). The wood one food uses stays the same.", 78, new AcceptableValueRange<float>(5f, 120f));
		DryingRackMinutes = Synced(config, "DryingRackMinutes", 30f, "Minutes the drying rack needs for one food (30 = one game day). The wood one food uses stays the same.", 76, new AcceptableValueRange<float>(5f, 120f));
		Wild(config, "Sunflower", 15f, 70, "IT_Crop1_Mature");
		Wild(config, "Mugwort", 15f, 60, "IT_MugwortSeedPlant_Mature");
		Wild(config, "Foxglove", 8f, 50, "IT_Crop4_Mature");
		Wild(config, "Lavender", 8f, 40, "IT_Crop6_Mature");
		Wild(config, "Rowan", 25f, 30, "IT_RowanBush1", "IT_RowanBush2");
		Wild(config, "Blue mushroom", 80f, 20, "IT_WildMushroomBlue");
		Wild(config, "Green mushroom", 80f, 10, "IT_WildMushroomGreen");
		FlowersPerPick = FixedSettings.Of("Plants", "FlowersPerPick", 1);
		FlowerRegrowMinutes = FixedSettings.Of("Plants", "FlowerRegrowMinutes", 250f);
		OysterRegrowMinutes = FixedSettings.Of("Garden", "OysterRegrowMinutes", 45f);
		RosemaryRegrowMinutes = FixedSettings.Of("Garden", "RosemaryRegrowMinutes", 90f);
	}

	internal static void Init(BaseUnityPlugin host)
	{
		Host = host;
		AdminGate.Init();
	}

	internal static void Register()
	{
		if (registered)
		{
			return;
		}
		registered = true;
		ItLog log = Plugin.Log;
		FoodDefinition[] all = FoodCatalog.All;
		foreach (FoodDefinition foodDefinition in all)
		{
			int[] array = new int[3] { 1, 2, 3 };
			for (int j = 0; j < array.Length; j++)
			{
				int tier = array[j];
				FoodDefinition foodDefinition2 = foodDefinition.WithTier(tier);
				try
				{
					GameObject prefab = PrefabManager.Instance.GetPrefab(foodDefinition2.Source);
					if (!prefab)
					{
						throw new Exception("Missing prefab " + foodDefinition2.Source);
					}
					ItemDrop component = prefab.GetComponent<ItemDrop>();
					if (foodDefinition2.Source.StartsWith("Feast"))
					{
						throw new Exception("Feasts are disabled");
					}
					if (!component || component.m_itemData.m_shared.m_foodBurnTime <= 0f)
					{
						throw new Exception("Missing food data " + foodDefinition2.Source);
					}
					GameObject source = prefab;
					GameObject gameObject = Clone(foodDefinition2.Prefab, source);
					ItemDrop itemDrop = gameObject.GetComponent<ItemDrop>() ?? gameObject.AddComponent<ItemDrop>();
					itemDrop.m_itemData = new ItemDrop.ItemData();
					ItemDrop.ItemData.SharedData sharedData = new ItemDrop.ItemData.SharedData();
					FieldInfo[] fields = typeof(ItemDrop.ItemData.SharedData).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
					foreach (FieldInfo fieldInfo in fields)
					{
						fieldInfo.SetValue(sharedData, fieldInfo.GetValue(component.m_itemData.m_shared));
					}
					itemDrop.m_itemData.m_shared = sharedData;
					itemDrop.m_itemData.m_dropPrefab = gameObject;
					ItemKit.Apply(sharedData, foodDefinition2.Prefab, ItemRole.Loot);
					foodDefinition2.BaseDuration = sharedData.m_foodBurnTime;
					foodDefinition2.BaseName = sharedData.m_name;
					sharedData.m_name = foodDefinition2.Name;
					sharedData.m_foodBurnTime += FoodRules.ExtraSeconds(foodDefinition2.Tier);
					sharedData.m_foodRegen += FoodRules.HealthTick(foodDefinition2.Tier);
					sharedData.m_itemType = ItemDrop.ItemData.ItemType.Consumable;
					sharedData.m_buildPieces = null;
					sharedData.m_appendToolTip = null;
					using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("RNR.Icons." + foodDefinition2.Id + ".png"))
					{
						if (stream == null)
						{
							throw new Exception("Missing icon " + foodDefinition2.Id);
						}
						byte[] array2 = new byte[(int)stream.Length];
						int num;
						for (int l = 0; l < array2.Length; l += num)
						{
							num = stream.Read(array2, l, array2.Length - l);
							if (num == 0)
							{
								throw new Exception("Incomplete icon");
							}
						}
						Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
						if (!texture2D.LoadImage(array2))
						{
							throw new Exception("Invalid icon");
						}
						texture2D.filterMode = FilterMode.Point;
						Sprite sprite = IconSizing.Fit(texture2D, component.m_itemData.m_shared.m_icons.FirstOrDefault());
						sharedData.m_icons = new Sprite[1] { sprite };
						if (sprite.texture != texture2D)
						{
							UnityEngine.Object.Destroy(texture2D);
						}
					}
					Component[] components = gameObject.GetComponents<Component>();
					foreach (Component component2 in components)
					{
						if (component2 is Feast || component2 is Piece || component2 is WearNTear)
						{
							UnityEngine.Object.DestroyImmediate(component2);
						}
					}
					if (!gameObject.GetComponent<Rigidbody>())
					{
						gameObject.AddComponent<Rigidbody>();
					}
					if (!ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false)))
					{
						throw new Exception("Registration rejected");
					}
					Registered.Add(foodDefinition2.Name, foodDefinition2);
					if (!Tiers.TryGetValue(foodDefinition2.Source, out var value))
					{
						value = new FoodDefinition[3];
						Tiers[foodDefinition2.Source] = value;
					}
					value[foodDefinition2.Tier - 1] = foodDefinition2;
				}
				catch (Exception ex)
				{
					log.LogError(foodDefinition2.Id + " tier " + tier + ": " + ex);
				}
			}
		}
		log.LogDebug("Foods: " + Registered.Count + "/" + FoodCatalog.All.Length * 3 + " (3 tiers each)");
		Plants.Register((string message) =>
		{
			log.LogError(message);
		});
		log.LogDebug("Crops: " + Plants.Pieces + "/6; items " + Plants.Items.Count + "/6");
		GardenObjects.Register((string message) =>
		{
			log.LogError(message);
		});
		WorldSpawn.Register((string message) =>
		{
			log.LogError(message);
		});
		Rowan.Register((string message) =>
		{
			log.LogError(message);
		});
		Mushrooms.Register((string message) =>
		{
			log.LogError(message);
		});
		Meals.Register((string message) =>
		{
			log.LogError(message);
		});
	}

	internal static float Percent(Character character, string effect)
	{
		Player player = character as Player;
		if (!player)
		{
			return 0f;
		}
		List<KeyValuePair<string, int>> list = new List<KeyValuePair<string, int>>();
		foreach (Player.Food food in player.GetFoods())
		{
			if (food.m_time > 0f && food.m_item != null && Registered.TryGetValue(food.m_item.m_shared.m_name, out var value) && value.Effect == effect)
			{
				list.Add(new KeyValuePair<string, int>(value.Source, value.Tier));
			}
		}
		return FoodRules.Percent(list);
	}

	internal static string Family(ItemDrop.ItemData item)
	{
		if (!Registered.TryGetValue(item.m_shared.m_name, out var value))
		{
			return item.m_shared.m_name;
		}
		return value.BaseName;
	}

	internal static Player.Food Twin(Player player, ItemDrop.ItemData item)
	{
		Player.Food food = null;
		foreach (Player.Food food2 in player.GetFoods())
		{
			if (food2.m_time > 0f && food2.m_item != null && food2.m_item.m_shared.m_name != item.m_shared.m_name && (Registered.ContainsKey(item.m_shared.m_name) || Registered.ContainsKey(food2.m_item.m_shared.m_name)) && Family(food2.m_item) == Family(item))
			{
				if (food2.CanEatAgain())
				{
					return food2;
				}
				if (food == null)
				{
					food = food2;
				}
			}
		}
		return food;
	}
}
