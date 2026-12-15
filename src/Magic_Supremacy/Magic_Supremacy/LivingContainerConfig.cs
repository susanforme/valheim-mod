using static ValheimCommon.UiText;
using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using ServerSync;
using UnityEngine;

namespace Magic_Supremacy;

internal static class LivingContainerConfig
{
	internal class RikoSpawnConfig
	{
		public ConfigEntry<float> CheckInterval;
		public ConfigEntry<float> SpawnChance;
		public ConfigEntry<int> MaxInWorld;
		public ConfigEntry<float> MinDistance;
		public ConfigEntry<float> MaxDistance;
		public ConfigEntry<float> MinAltitude;
		public ConfigEntry<float> MaxAltitude;
		public ConfigEntry<int> ContainerWidth;
		public ConfigEntry<int> ContainerHeight;
		public ConfigEntry<int> ContainerLootMin;
		public ConfigEntry<int> ContainerLootMax;
		public ConfigEntry<string> LootTable;
	}

	private static ConfigEntry<Magic_SupremacyPlugin.Toggle> _rikoEnabled;
	private static ConfigFile _config;
	private static ConfigSync _configSync;
	internal static readonly Dictionary<string, RikoSpawnConfig> RikoConfigs = new Dictionary<string, RikoSpawnConfig>();
	private const string DefaultLoot_Blackforest = "FoodEitrBlackforestCookieRiko_DO,2,4,12\r\n    DimEitrRemnant_DO,1,3,10\r\n    PageArcane_DO,1,2,3\r\n    SpiritTotem_DO,1,3,10\r\n    SpiritMushroom_DO,1,3,10\r\n    ShipRope_DO,1,2,4\r\n    SurtlingCore,1,2,8\r\n    Coins,1,50,7";
	private const string DefaultLoot_Swamp = "FoodEitrSwampCookieRiko_DO,2,4,10\r\n    DimEitrRemnant_DO,1,3,10\r\n    PageArcane_DO,1,2,3\r\n    SpiritDeath_DO,1,3,10\r\n    ShipRope_DO,1,2,4\r\n    Chain,1,4,8\r\n    Coins,1,50,7";
	private const string DefaultLoot_Mountain = "FoodEitrMountainCookieRiko_DO,2,4,10\r\n    DimEitrRemnant_DO,1,3,10\r\n    PageArcane_DO,1,2,3\r\n    SpiritFrost_DO,1,3,10\r\n    ShipRope_DO,1,2,4\r\n    JuteRed,2,5,7\r\n    Coins,1,75,7";
	private const string DefaultLoot_Plains = "FoodEitrPlainsCookieRiko_DO,2,4,10\r\n    DimEitrRemnant_DO,1,3,10\r\n    PageArcane_DO,1,2,3\r\n    SpiritFire_DO,1,3,10\r\n    SpiritStone_DO,1,3,10\r\n    ShipRope_DO,1,2,4\r\n    Tar,6,10,8\r\n    Coins,1,75,7";
	private const string DefaultLoot_Mistlands = "FoodEitrMistlandsCookieRiko_DO,1,4,12\r\n    PageArcane_DO,1,2,3\r\n    SpiritWind_DO,1,3,10\r\n    SpiritLight_DO,1,3,10\r\n    ShipRope_DO,1,2,4\r\n    Softtissue,1,3,6\r\n    RoyalJelly,2,6,8\r\n    DvergrNeedle,1,1,1\r\n    JuteBlue,2,5,7\r\n    Coins,1,100,7";
	private const string DefaultLoot_Ashlands = "FoodEitrAshlandsCookieRiko_DO,1,4,10\r\n    PageArcane_DO,1,2,3\r\n    SpiritStorm_DO,1,3,10\r\n    ShipRope_DO,1,2,4\r\n    Softtissue,2,5,8\r\n    CharcoalResin,2,6,12\r\n    MoltenCore,1,2,3\r\n    CelestialFeather,1,1,2\r\n    GemstoneCelestine_DO,1,1,1\r\n    GemstoneCryolite_DO,1,1,1\r\n    Coins,1,150,7";
	internal static bool IsRikoEnabled()
	{
		if (_rikoEnabled != null)
		{
			return _rikoEnabled.Value == Magic_SupremacyPlugin.Toggle.On;
		}
		return false;
	}

	internal static void Init(ConfigFile config, ConfigSync configSync)
	{
		_config = config;
		_configSync = configSync;
		CreateGlobalConfig();
		CreateRikoConfigs();
	}

	private static void CreateGlobalConfig()
	{
		_rikoEnabled = _config.Bind("Riko - General", "Enabled", Magic_SupremacyPlugin.Toggle.On, new ConfigDescription("Enable or disable Riko encounters entirely.", null, new ConfigurationManagerAttributes
		{
			Order = 100
		}));
		_configSync.AddConfigEntry(_rikoEnabled);
	}

	private static void CreateRikoConfigs()
	{
		CreateRiko("Blackforest", "Black Forest", 480f, 0.2f, 3, 18f, 36f, 0f, 2000f, 4, 1, 3, 4, "FoodEitrBlackforestCookieRiko_DO,2,4,12\r\n    DimEitrRemnant_DO,1,3,10\r\n    PageArcane_DO,1,2,3\r\n    SpiritTotem_DO,1,3,10\r\n    SpiritMushroom_DO,1,3,10\r\n    ShipRope_DO,1,2,4\r\n    SurtlingCore,1,2,8\r\n    Coins,1,50,7");
		CreateRiko("Swamp", "Swamp", 480f, 0.2f, 3, 18f, 36f, -1f, 2000f, 4, 1, 3, 4, "FoodEitrSwampCookieRiko_DO,2,4,10\r\n    DimEitrRemnant_DO,1,3,10\r\n    PageArcane_DO,1,2,3\r\n    SpiritDeath_DO,1,3,10\r\n    ShipRope_DO,1,2,4\r\n    Chain,1,4,8\r\n    Coins,1,50,7");
		CreateRiko("Mountain", "Mountain", 480f, 0.2f, 3, 18f, 36f, 10f, 2000f, 4, 1, 3, 4, "FoodEitrMountainCookieRiko_DO,2,4,10\r\n    DimEitrRemnant_DO,1,3,10\r\n    PageArcane_DO,1,2,3\r\n    SpiritFrost_DO,1,3,10\r\n    ShipRope_DO,1,2,4\r\n    JuteRed,2,5,7\r\n    Coins,1,75,7");
		CreateRiko("Plains", "Plains", 480f, 0.2f, 3, 18f, 36f, 0f, 2000f, 4, 1, 3, 4, "FoodEitrPlainsCookieRiko_DO,2,4,10\r\n    DimEitrRemnant_DO,1,3,10\r\n    PageArcane_DO,1,2,3\r\n    SpiritFire_DO,1,3,10\r\n    SpiritStone_DO,1,3,10\r\n    ShipRope_DO,1,2,4\r\n    Tar,6,10,8\r\n    Coins,1,75,7");
		CreateRiko("Mistlands", "Mistlands", 420f, 0.2f, 3, 15f, 40f, 12f, 2000f, 4, 1, 2, 4, "FoodEitrMistlandsCookieRiko_DO,1,4,12\r\n    PageArcane_DO,1,2,3\r\n    SpiritWind_DO,1,3,10\r\n    SpiritLight_DO,1,3,10\r\n    ShipRope_DO,1,2,4\r\n    Softtissue,1,3,6\r\n    RoyalJelly,2,6,8\r\n    DvergrNeedle,1,1,1\r\n    JuteBlue,2,5,7\r\n    Coins,1,100,7");
		CreateRiko("Ashlands", "Ashlands", 540f, 0.2f, 3, 18f, 36f, 0f, 2000f, 4, 1, 2, 3, "FoodEitrAshlandsCookieRiko_DO,1,4,10\r\n    PageArcane_DO,1,2,3\r\n    SpiritStorm_DO,1,3,10\r\n    ShipRope_DO,1,2,4\r\n    Softtissue,2,5,8\r\n    CharcoalResin,2,6,12\r\n    MoltenCore,1,2,3\r\n    CelestialFeather,1,1,2\r\n    GemstoneCelestine_DO,1,1,1\r\n    GemstoneCryolite_DO,1,1,1\r\n    Coins,1,150,7");
	}

	private static void CreateRiko(string id, string displayName, float checkInterval, float spawnChance, int maxInWorld, float minDistance, float maxDistance, float minAltitude, float maxAltitude, int containerWidth, int containerHeight, int lootMin, int lootMax, string defaultLoot)
	{
		string section = "Riko - " + displayName;
		RikoSpawnConfig rikoSpawnConfig = new RikoSpawnConfig();
		rikoSpawnConfig.CheckInterval = Bind(section, "Spawn Check Interval", checkInterval, "Seconds between spawn checks.\nApplied after the next Riko spawn check or after game restart.", 80);
		rikoSpawnConfig.SpawnChance = Bind(section, "Spawn Chance", spawnChance, "Chance for Riko to appear on each spawn check.", 70);
		rikoSpawnConfig.MaxInWorld = Bind(section, "Spawn Max In World", maxInWorld, "Maximum number of Riko encounters that can exist in the world at the same time.", 60);
		rikoSpawnConfig.MinDistance = Bind(section, "Spawn Min Distance", minDistance, "Minimum distance from the player where Riko can spawn.", 50);
		rikoSpawnConfig.MaxDistance = Bind(section, "Spawn Max Distance", maxDistance, "Maximum distance from the player where Riko can spawn.", 40);
		rikoSpawnConfig.MinAltitude = Bind(section, "Spawn Min Altitude", minAltitude, "Minimum ground altitude required for Riko to spawn.", 30);
		rikoSpawnConfig.MaxAltitude = Bind(section, "Spawn Max Altitude", maxAltitude, "Maximum ground altitude allowed for Riko to spawn.", 20);
		rikoSpawnConfig.ContainerWidth = Bind(section, "Container Width", containerWidth, "Number of item slots horizontally.\nApplied only to newly spawned Riko.", 19);
		rikoSpawnConfig.ContainerHeight = Bind(section, "Container Height", containerHeight, "Number of item slots vertically.\nApplied only to newly spawned Riko.", 18);
		rikoSpawnConfig.ContainerLootMin = Bind(section, "Container Loot Min", lootMin, "Minimum number of loot items inside the container.\nApplied only to newly spawned Riko.", 17);
		rikoSpawnConfig.ContainerLootMax = Bind(section, "Container Loot Max", lootMax, "Maximum number of loot items inside the container.\nApplied only to newly spawned Riko.", 16);
		rikoSpawnConfig.LootTable = _config.Bind(section, "Loot Table", defaultLoot, new ConfigDescription("Ratio is compared between entries.\nAny values can be used. Only their ratio matters.\nHigher value = more common loot.", null, new ConfigurationManagerAttributes
		{
			Order = 10,
			CustomDrawer = DrawLootTable
		}));
		RikoSpawnConfig rikoSpawnConfig2 = rikoSpawnConfig;
		_configSync.AddConfigEntry(rikoSpawnConfig2.CheckInterval);
		_configSync.AddConfigEntry(rikoSpawnConfig2.SpawnChance);
		_configSync.AddConfigEntry(rikoSpawnConfig2.MaxInWorld);
		_configSync.AddConfigEntry(rikoSpawnConfig2.MinDistance);
		_configSync.AddConfigEntry(rikoSpawnConfig2.MaxDistance);
		_configSync.AddConfigEntry(rikoSpawnConfig2.MinAltitude);
		_configSync.AddConfigEntry(rikoSpawnConfig2.MaxAltitude);
		_configSync.AddConfigEntry(rikoSpawnConfig2.ContainerWidth);
		_configSync.AddConfigEntry(rikoSpawnConfig2.ContainerHeight);
		_configSync.AddConfigEntry(rikoSpawnConfig2.ContainerLootMin);
		_configSync.AddConfigEntry(rikoSpawnConfig2.ContainerLootMax);
		_configSync.AddConfigEntry(rikoSpawnConfig2.LootTable);
		RikoConfigs[id] = rikoSpawnConfig2;
	}

	private static ConfigEntry<T> Bind<T>(string section, string key, T value, string description, int order)
	{
		ConfigEntry<T> configEntry = _config.Bind(section, key, value, new ConfigDescription(description, null, new ConfigurationManagerAttributes
		{
			Order = order
		}));
		_configSync.AddConfigEntry(configEntry);
		return configEntry;
	}

	private static void DrawLootTable(ConfigEntryBase entry)
	{
		List<string> list = (from l in ((entry.BoxedValue as string) ?? "").Split(new char[1] { '\n' }, StringSplitOptions.RemoveEmptyEntries)
			select l.Trim() into l
			where !l.StartsWith("#")
			select l).ToList();
		GUILayout.BeginVertical();
		GUILayout.BeginHorizontal();
		GUILayout.Label(T("ms_editor_prefab"), GUILayout.Width(200f));
		GUILayout.Label(T("ms_editor_min"), GUILayout.Width(46f));
		GUILayout.Label(T("ms_editor_max"), GUILayout.Width(46f));
		GUILayout.Label(T("ms_editor_ratio"), GUILayout.Width(44f));
		GUILayout.Space(68f);
		GUILayout.EndHorizontal();
		bool changed = false;
		for (int num = 0; num < list.Count; num++)
		{
			string[] array = list[num].Split(',');
			if (array.Length >= 4)
			{
				GUILayout.BeginHorizontal();
				string shown = array[0] == "ItemPrefab" ? T("vc_field_prefab") : array[0];
				string edited = GUILayout.TextField(shown, GUILayout.Width(200f));
				if (edited != shown) array[0] = edited;
				array[1] = GUILayout.TextField(array[1], GUILayout.Width(46f));
				array[2] = GUILayout.TextField(array[2], GUILayout.Width(46f));
				array[3] = GUILayout.TextField(array[3], GUILayout.Width(44f));
				if (GUILayout.Button(T("vc_editor_remove"), GUILayout.Width(68f)))
				{
					list.RemoveAt(num);
					changed = true;
					num--;
				}
				else
				{
					string row = string.Join(",", array);
					changed |= row != list[num];
					list[num] = row;
				}
				GUILayout.EndHorizontal();
			}
		}
		if (GUILayout.Button(T("ms_editor_add_entry"), GUILayout.Width(120f)))
		{
			list.Add("ItemPrefab,1,1,1");
			changed = true;
		}
		if (changed && ConfigSync.CanEdit(entry)) entry.BoxedValue = string.Join("\n", list);
		GUILayout.EndVertical();
	}
}
