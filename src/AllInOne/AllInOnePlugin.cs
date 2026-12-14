// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInProcess("valheim.exe")]
public class AllInOnePlugin : BaseUnityPlugin
{
	public const string PluginGuid = "Anonymous.AllInOne";

	public const string PluginName = "AllInOne";

	public const string ReleaseVersion = "41";

	public const string PluginVersion = "41.0.0";

	internal static ManualLogSource Log;

	internal static ConfigEntry<bool> AutoPinDungeons;

	internal static ConfigEntry<bool> AutoPinPortals;

	internal static ConfigEntry<bool> AutoPinMistlands;

	internal static ConfigEntry<bool> ChestSizeEnabled;

	internal static ConfigEntry<bool> ReturnAllBuildMaterials;

	internal static ConfigEntry<string> ChestRows;

	internal static ConfigEntry<string> AutomationNoInput;

	internal static ConfigEntry<string> AutomationNoFuel;

	internal static ConfigEntry<string> AutomationNoOutput;

	internal static ConfigEntry<bool> KeepInventory;

	internal static ConfigEntry<bool> KeepSkills;

	internal static ConfigEntry<bool> KeepFood;

	internal static ConfigEntry<bool> KeepGearOnDeath;

	internal static ConfigEntry<bool> UnrestrictedPortals;

	internal static ConfigEntry<float> TeleportLoadSeconds;

	internal static ConfigEntry<bool> ShowProductionTime;

	internal static ConfigEntry<bool> ReplantCrops;

	internal static ConfigEntry<int> MultiCraftAmount;

	internal static ConfigEntry<bool> NoWeightLimit;

	internal static ConfigEntry<float> MaxCarryWeight;

	internal static ConfigEntry<bool> CraftFromContainers;

	internal static ConfigEntry<float> CraftRange;

	internal static ConfigEntry<bool> ShowHaveCount;

	internal static ConfigEntry<bool> QuickStackEnabled;

	internal static ConfigEntry<float> QuickStackRange;

	internal static ConfigEntry<KeyboardShortcut> QuickStackKey;

	internal static ConfigEntry<KeyboardShortcut> SortKey;

	internal static ConfigEntry<bool> ProtectHotbar;

	internal static ConfigEntry<bool> InfiniteDurability;

	internal static ConfigEntry<bool> AutoRepair;

	internal static ConfigEntry<float> ProductionSpeed;

	internal static ConfigEntry<float> ProductionCapacity;

	internal static ConfigEntry<bool> AutoDeposit;

	internal static ConfigEntry<bool> AutoFuel;

	internal static ConfigEntry<bool> AutoFuelSmelters;

	internal static ConfigEntry<bool> AutoLoadInputs;

	internal static ConfigEntry<int> InputReserve;

	internal static ConfigEntry<int> FuelReserve;

	internal static ConfigEntry<float> ProductionChestRange;

	internal static ConfigEntry<bool> PlantEverything;

	internal static ConfigEntry<bool> CropsAnyBiome;

	internal static ConfigEntry<float> MeleeAimAngle;

	internal static ConfigEntry<float> PickableRegrowPercent;

	internal static ConfigEntry<bool> ShowRegrowTime;

	internal static ConfigEntry<bool> MapShare;

	internal static ConfigEntry<bool> ShowClock;

	internal static ConfigEntry<float> ClockX;

	internal static ConfigEntry<float> ClockY;

	internal static ConfigEntry<float> ClockSize;

	internal static ConfigEntry<float> RestedDelay;

	internal static ConfigEntry<float> CameraFov;

	internal static ConfigEntry<float> CameraMaxDistance;

	internal static ConfigEntry<float> WispRange;

	internal static ConfigEntry<bool> BuildTilt;

	internal static ConfigEntry<KeyboardShortcut> TiltKeyX;

	internal static ConfigEntry<KeyboardShortcut> TiltKeyZ;

	internal static ConfigEntry<KeyboardShortcut> TiltResetKey;

	internal static ConfigEntry<float> DurabilityLossRate;

	internal static ConfigEntry<bool> BuildCameraEnabled;

	internal static ConfigEntry<KeyboardShortcut> BuildCameraKey;

	internal static ConfigEntry<float> BuildCameraSpeed;

	internal static ConfigEntry<float> BuildCameraFastMultiplier;

	internal static ConfigEntry<float> BuildCameraSensitivity;

	internal static ConfigEntry<float> BuildCameraPlaceDistance;

	internal static ConfigEntry<bool> ArcheryTweaks;

	internal static ConfigEntry<float> ProjectileGravity;

	internal static ConfigEntry<float> ProjectileVelocity;

	internal static ConfigEntry<bool> ConvergeAim;

	internal static ConfigEntry<bool> NoProjectileSpread;

	internal static ConfigEntry<bool> InventoryRows;

	internal static ConfigEntry<int> InventoryRowCount;

	internal static ConfigEntry<bool> BigStacks;

	internal static ConfigEntry<int> MaxStackSize;

	internal static ConfigEntry<bool> TeleportHomeEnabled;

	internal static ConfigEntry<KeyboardShortcut> TeleportHomeKey;

	internal static ConfigEntry<float> TeleportChannelSeconds;

	internal static ConfigEntry<bool> TeleportBlockInCombat;

	internal static ConfigEntry<float> TeleportCooldown;

	internal static ConfigEntry<bool> TeleportPlayerEnabled;

	internal static ConfigEntry<KeyboardShortcut> TeleportPlayerKey;

	internal static ConfigEntry<float> TeleportPlayerCooldown;

	internal static ConfigEntry<bool> QuickSlotsEnabled;

	internal static ConfigEntry<int> QuickSlotRowFromBottom;

	internal static ConfigEntry<KeyboardShortcut> QuickSlotModifier;

	internal static ConfigEntry<KeyboardShortcut>[] QuickSlotKeys = new ConfigEntry<KeyboardShortcut>[8];

	internal static ConfigEntry<bool> ShowQuickSlotBar;

	internal static ConfigEntry<float> QuickSlotBarX;

	internal static ConfigEntry<float> QuickSlotBarY;

	internal static ConfigEntry<float> QuickSlotBarSize;

	internal static ConfigEntry<float> QuickSlotBarOpacity;

	internal static ConfigEntry<bool> QuickSlotBarHideInInventory;

	internal static ConfigEntry<bool> EquipmentRowEnabled;

	internal static ConfigEntry<int> EquipmentRowFromBottom;

	internal static ConfigEntry<int> EquipmentRowCount;

	internal static ConfigEntry<float> SkillGainRate;

	internal static ConfigEntry<float> WalkSpeedPercent;

	internal static ConfigEntry<float> RunSpeedPercent;

	internal static ConfigEntry<float> SneakSpeedPercent;

	internal static ConfigEntry<float> JumpHeightPercent;

	internal static ConfigEntry<float> RunStaminaPercent;

	internal static ConfigEntry<float> SneakStaminaPercent;

	internal static ConfigEntry<float> JumpStaminaPercent;

	internal static ConfigEntry<float> PlayerNameplateDistance;

	internal static ConfigEntry<bool> HighlightRows;

	internal static ConfigEntry<string> QuickSlotTint;

	internal static ConfigEntry<string> EquipmentTint;

	internal static ConfigEntry<bool> PassiveGuardianPower;

	internal static ConfigEntry<bool> BlueprintEnabled;

	internal static ConfigEntry<KeyboardShortcut> BlueprintCopyKey;

	internal static ConfigEntry<KeyboardShortcut> BlueprintPasteKey;

	internal static ConfigEntry<float> BlueprintRadius;

	internal static ConfigEntry<float> BlueprintUp;

	internal static ConfigEntry<float> BlueprintDown;

	internal static ConfigEntry<int> BlueprintPiecesPerFrame;

	internal static ConfigEntry<bool> BlueprintNoCollapse;

	internal static ConfigEntry<bool> BlueprintCopyTerrain;

	internal static ConfigEntry<bool> IgnoreStructuralIntegrity;

	internal static ConfigEntry<bool> BuildInNoBuildZones;

	internal static ConfigEntry<bool> NoBuildCost;

	internal static ConfigEntry<bool> NoCraftCost;

	internal static ConfigEntry<bool> ExtraSnapPoints;

	internal static ConfigEntry<bool> SnapTargetEnabled;

	internal static ConfigEntry<KeyboardShortcut> SnapTargetKey;

	internal static ConfigEntry<bool> StationRangeEnabled;

	internal static ConfigEntry<float> StationBuildRange;

	internal static ConfigEntry<bool> FeedFromContainers;

	internal static ConfigEntry<bool> FeedCookingStations;

	internal static ConfigEntry<float> HoldFillRate;

	internal static ConfigEntry<bool> ProtectRareWood;

	internal static ConfigEntry<bool> UpgradeNeverBreak;

	internal static ConfigEntry<bool> UpgradeAlwaysSucceed;

	internal static ConfigEntry<bool> NoRoofNeeded;

	internal static ConfigEntry<bool> NoFoodDecay;

	internal static ConfigEntry<float> FoodMinStrength;

	internal static ConfigEntry<float> FoodTimerSpeed;

	internal static ConfigEntry<float> MeadCooldown;

	internal static ConfigEntry<float> MeadDuration;

	internal static ConfigEntry<bool> KeepWeaponsInWater;

	internal static ConfigEntry<bool> AutoEquipShield;

	internal static ConfigEntry<float> GuardianPowerCooldown;

	internal static ConfigEntry<bool> NoRainDamage;

	internal static ConfigEntry<float> FishingReelSpeed;

	internal static ConfigEntry<bool> FishingInstant;

	internal static ConfigEntry<int> CookingReserve;

	internal static ConfigEntry<bool> AutoCooking;

	internal static ConfigEntry<float> TamingTime;

	internal static ConfigEntry<float> TamedBuildDamage;

	internal static ConfigEntry<bool> TeleportPets;

	internal static ConfigEntry<bool> CommandAllTamed;

	internal static ConfigEntry<float> TeleportPetRange;

	internal static ConfigEntry<bool> EquipWhileRunning;

	internal static ConfigEntry<bool> ReloadWhileRunning;

	internal static ConfigEntry<bool> AlwaysRunEnabled;

	internal static ConfigEntry<KeyboardShortcut> AlwaysRunKey;

	internal static ConfigEntry<float> StaminaCost;

	internal static ConfigEntry<float> EitrCost;

	internal static ConfigEntry<float> BuildStaminaRate;

	internal static ConfigEntry<bool> TeleportMapEnabled;

	internal static ConfigEntry<bool> PortalMapEnabled;

	internal static ConfigEntry<bool> PortalMapRestrictItems;

	internal static ConfigEntry<KeyboardShortcut> TeleportMapKey;

	internal static ConfigEntry<float> TeleportMapHoldSeconds;

	internal static ConfigEntry<float> TeleportMapCooldown;

	internal static ConfigEntry<bool> TeleportMapBlockInCombat;

	internal static ConfigEntry<bool> LootMultiplierEnabled;

	internal static ConfigEntry<float> LootMultiplier;

	internal static ConfigEntry<bool> InstantLootDrop;

	internal static ConfigEntry<bool> ResourceMultiplier;

	internal static ConfigEntry<float> AutoPickupRange;

	internal static ConfigEntry<bool> FloatingItems;

	internal static ConfigEntry<float> DaylightPercent;

	internal static ConfigEntry<bool> FreezeTime;

	internal static ConfigEntry<float> FreezeTimeHour;

	internal static ConfigEntry<bool> ShowUsedIn;

	internal static ConfigEntry<float> FogDensity;

	internal static ConfigEntry<bool> AllowAchievements;

	internal static ConfigEntry<bool> VeinMineOre;

	internal static ConfigEntry<bool> AutoEat;

	internal static ConfigEntry<float> AutoEatPercent;

	internal static ConfigEntry<KeyboardShortcut> AutoEatKey;

	internal static ConfigEntry<float> AreaRepairRadius;

	internal static ConfigEntry<bool> ShowTameInfo;

	internal static ConfigEntry<bool> ShowChestSlots;

	internal static ConfigEntry<bool> SlotLockEnabled;

	internal static ConfigEntry<KeyboardShortcut> SlotLockKey;

	internal static ConfigEntry<KeyboardShortcut> RestockKey;

	internal static ConfigEntry<bool> QualityColors;

	internal static ConfigEntry<bool> DurabilityColors;

	internal static ConfigEntry<bool> HotbarAmmoCount;

	internal static ConfigEntry<float> StaminaRegenPercent;

	internal static ConfigEntry<float> StaminaRegenDelayPercent;

	internal static ConfigEntry<bool> InfiniteFireFuel;

	internal static ConfigEntry<bool> MassHarvest;

	internal static ConfigEntry<float> MassHarvestRadius;

	internal static ConfigEntry<bool> NoDamageFlash;

	internal static ConfigEntry<float> CameraShakePercent;

	internal static ConfigEntry<bool> SleepAnyBed;

	internal static ConfigEntry<bool> SkipIntro;

	internal static ConfigEntry<bool> AutoDoors;

	internal static ConfigEntry<bool> PassThroughTamed;

	internal static ConfigEntry<float> TerrainToolRadius;

	internal static ConfigEntry<float> PathSpeedPercent;

	internal static ConfigEntry<float> SwimSpeedPercent;

	internal static ConfigEntry<float> SwimStaminaPercent;

	internal static ConfigEntry<bool> AutoPinOres;

	internal static ConfigEntry<bool> AutoPinPickables;

	internal static ConfigEntry<float> AutoPinRadius;

	internal static ConfigEntry<string> AutoPinSkip;

	internal static ConfigEntry<bool> VeinMineStone;

	internal static ConfigEntry<bool> TreeFellLogs;

	internal static ConfigEntry<bool> RecycleEnabled;

	internal static ConfigEntry<KeyboardShortcut> RecycleKey;

	internal static ConfigEntry<float> RecycleRate;

	internal static ConfigEntry<float> RecycleHoldSeconds;

	internal static ConfigEntry<bool> WeatherEnabled;

	internal static ConfigEntry<float> WeatherIntensity;

	internal static ConfigEntry<bool> KeepSailWind;

	internal static ConfigEntry<float> BoatSpeed;

	internal static ConfigEntry<float> DungeonPinRange;

	internal static ConfigEntry<int> DungeonPinMax;

	internal static ConfigEntry<float> ExploreRadius;

	internal static ConfigEntry<int> DungeonPinRarity;

	internal static ConfigEntry<KeyboardShortcut> ToggleWindowKey;

	internal static ConfigEntry<float> WindowOpacity;

	internal static ConfigEntry<bool> UiAutoScale;

	internal static ConfigEntry<float> UiScalePercent;

	internal static ConfigEntry<bool> ShowCategoryList;

	internal static ConfigEntry<float> WindowWidth;

	internal static ConfigEntry<float> WindowHeight;

	internal static ConfigEntry<float> WindowX;

	internal static ConfigEntry<float> WindowY;

	private Harmony _harmony;

	private void Awake()
	{
		Log = base.Logger;
		KeepInventory = base.Config.Bind("1. Death", "KeepInventory", defaultValue: false, "Keep your inventory and equipment when you die. No tombstone is created.");
		KeepSkills = base.Config.Bind("1. Death", "KeepSkills", defaultValue: false, "Skill levels are not reduced on death.");
		KeepFood = base.Config.Bind("1. Death", "KeepFood", defaultValue: false, "Food buffs survive death.");
		KeepGearOnDeath = base.Config.Bind("1. Death", "KeepGearOnDeath", defaultValue: false, "On death, keep your equipped gear and hotbar (top row) and drop only the rest of your bag into the tombstone. 'Keep items' above takes priority when it is on.");
		UnrestrictedPortals = base.Config.Bind("2. Portals", "UnrestrictedPortals", defaultValue: false, "Carry ore, ingots and every other item through portals.");
		TeleportLoadSeconds = base.Config.Bind("2. Portals", "TeleportLoadSeconds", 8f, new ConfigDescription("Minimum time the loading screen stays up when you travel far by portal, home teleport or map teleport. 8 is vanilla. Once the destination has loaded you arrive as soon as this time has passed. If it has not finished loading, you wait as in vanilla. Joining someone else's game still takes about 3 seconds, so the host can send you the destination.", new AcceptableValueRange<float>(2f, 8f)));
		NoWeightLimit = base.Config.Bind("3. Weight", "NoWeightLimit", defaultValue: false, "Removes the carry limit in practice. You never become encumbered.");
		MaxCarryWeight = base.Config.Bind("3. Weight", "MaxCarryWeight", 10000f, new ConfigDescription("Base carry weight while NoWeightLimit is on (vanilla 300). Megingjord and other effects add on top of it.", new AcceptableValueRange<float>(300f, 100000f)));
		CraftFromContainers = base.Config.Bind("4. Craft from Containers", "CraftFromContainers", defaultValue: false, "Materials in nearby chests count as if they were in your inventory. Applies to crafting, building, upgrading and repairing.");
		CraftRange = base.Config.Bind("4. Craft from Containers", "CraftRange", 20f, new ConfigDescription("Radius in metres searched for chests to draw materials from.", new AcceptableValueRange<float>(5f, 200f)));
		ShowHaveCount = base.Config.Bind("4. Craft from Containers", "ShowHaveCount", defaultValue: false, "Shows the required amount and how many you have next to each material in the crafting and building menus (for example 10/50). With Craft from Containers on, nearby chests are counted too.");
		QuickStackEnabled = base.Config.Bind("5. Quick Stack", "QuickStackEnabled", defaultValue: false, "Hotkeys to dump items into nearby chests and to sort your inventory.");
		QuickStackRange = base.Config.Bind("5. Quick Stack", "QuickStackRange", 20f, new ConfigDescription("Radius in metres searched for chests to stack into.", new AcceptableValueRange<float>(5f, 200f)));
		QuickStackKey = base.Config.Bind("5. Quick Stack", "QuickStackKey", new KeyboardShortcut(KeyCode.P), "Hotkey that moves items into nearby chests that already hold that item type.");
		SortKey = base.Config.Bind("5. Quick Stack", "SortKey", new KeyboardShortcut(KeyCode.O), "Hotkey that sorts your inventory by type and name.");
		ProtectHotbar = base.Config.Bind("5. Quick Stack", "ProtectHotbar", defaultValue: true, "Leave the vanilla hotbar (top row) out of stacking and sorting.");
		RestockKey = base.Config.Bind("5. Quick Stack", "RestockKey", KeyboardShortcut.Empty, "Key that tops up partial stacks on your hotbar (top row), in locked slots and your equipped arrows from nearby chests. Leave it empty to turn it off. Uses the search radius above.");
		InfiniteDurability = base.Config.Bind("6. Durability", "InfiniteDurability", defaultValue: false, "Weapons, tools and armour never wear down. Gear that is already worn is restored.");
		DurabilityLossRate = base.Config.Bind("6. Durability", "DurabilityLossRate", 0f, new ConfigDescription("Percentage of durability actually lost. 0 means no wear, 100 is vanilla. Gear that is already worn is only restored at 0.", new AcceptableValueRange<float>(0f, 100f)));
		AutoRepair = base.Config.Bind("6. Durability", "AutoRepair", defaultValue: false, "Opening a crafting station repairs everything it can repair at once.");
		BuildCameraEnabled = base.Config.Bind("7. Build Camera", "BuildCameraEnabled", defaultValue: false, "With the hammer equipped, a hotkey detaches the camera so you can fly it freely.");
		BuildCameraKey = base.Config.Bind("7. Build Camera", "BuildCameraKey", new KeyboardShortcut(KeyCode.B), "Hotkey that toggles the build camera.");
		BuildCameraSpeed = base.Config.Bind("7. Build Camera", "BuildCameraSpeed", 10f, new ConfigDescription("Camera movement speed.", new AcceptableValueRange<float>(2f, 40f)));
		BuildCameraFastMultiplier = base.Config.Bind("7. Build Camera", "BuildCameraFastMultiplier", 3f, new ConfigDescription("Speed multiplier while Shift is held.", new AcceptableValueRange<float>(1f, 10f)));
		BuildCameraSensitivity = base.Config.Bind("7. Build Camera", "BuildCameraSensitivity", 3f, new ConfigDescription("Mouse sensitivity.", new AcceptableValueRange<float>(0.5f, 10f)));
		BuildCameraPlaceDistance = base.Config.Bind("7. Build Camera", "BuildCameraPlaceDistance", 30f, new ConfigDescription("Maximum build distance while the build camera is active, and how far the camera may drift. Reverts to the vanilla value (5) when switched off.", new AcceptableValueRange<float>(10f, 60f)));
		ArcheryTweaks = base.Config.Bind("8. Archery", "ArcheryTweaks", defaultValue: false, "Adjusts the trajectory of projectiles you fire. Enemy projectiles are untouched.");
		ProjectileGravity = base.Config.Bind("8. Archery", "ProjectileGravity", 0.5f, new ConfigDescription("How much arrows drop. 1 is vanilla, 0 is a perfectly straight line.", new AcceptableValueRange<float>(0f, 1f)));
		ProjectileVelocity = base.Config.Bind("8. Archery", "ProjectileVelocity", 1.5f, new ConfigDescription("Arrow speed multiplier. Higher means a flatter arc. 1 is vanilla.", new AcceptableValueRange<float>(1f, 4f)));
		InventoryRows = base.Config.Bind("9. Inventory", "InventoryRows", defaultValue: false, "Adds inventory rows. Width stays at 8 because the hotbar is bound to keys 1-8.");
		InventoryRowCount = base.Config.Bind("9. Inventory", "InventoryRowCount", 8, new ConfigDescription("Number of inventory rows. Vanilla is 4 (32 slots). Rows bought from Haldor are added on top (up to 9). This uses the game's own inventory size system, so the extra rows survive removing the mod.", new AcceptableValueRange<int>(4, 9)));
		ShowUsedIn = base.Config.Bind("9. Inventory", "ShowUsedIn", defaultValue: false, "Shows what an item can be crafted into in its inventory tooltip. Only recipes you already know are listed, and building pieces are left out.");
		SlotLockEnabled = base.Config.Bind("9. Inventory", "SlotLockEnabled", defaultValue: false, "Point at a slot in your inventory and press the key below to lock it. Quick stack, sort, the chest's Place stacks and recycle leave locked slots alone. Locks are saved with your character.");
		SlotLockKey = base.Config.Bind("9. Inventory", "SlotLockKey", new KeyboardShortcut(KeyCode.Mouse2), "Key to lock and unlock a slot. The default is the middle mouse button.");
		ShowChestSlots = base.Config.Bind("9. Inventory", "ShowChestSlots", defaultValue: false, "Shows how many slots are used out of the total next to a chest's name when you look at it.");
		BigStacks = base.Config.Bind("9. Inventory", "BigStacks", defaultValue: false, "Allows larger stacks. Weapons and armour are untouched, since stacking them would flatten durability and quality.");
		MaxStackSize = base.Config.Bind("9. Inventory", "MaxStackSize", 999, new ConfigDescription("Maximum stack size. Vanilla varies per item, for example 50 wood and 50 stone.", new AcceptableValueRange<int>(50, 9999)));
		TeleportHomeEnabled = base.Config.Bind("10. Teleport Home", "TeleportHomeEnabled", defaultValue: false, "Hotkey that teleports you to the bed you last slept in.");
		TeleportHomeKey = base.Config.Bind("10. Teleport Home", "TeleportHomeKey", new KeyboardShortcut(KeyCode.H), "Hotkey for teleporting home.");
		TeleportChannelSeconds = base.Config.Bind("10. Teleport Home", "TeleportChannelSeconds", 0f, new ConfigDescription("Seconds you must stand still before it fires. 0 is instant.", new AcceptableValueRange<float>(0f, 10f)));
		TeleportBlockInCombat = base.Config.Bind("10. Teleport Home", "TeleportBlockInCombat", defaultValue: false, "Blocks the teleport if you took damage in the last 5 seconds.");
		TeleportCooldown = base.Config.Bind("10. Teleport Home", "TeleportCooldown", 0f, new ConfigDescription("Cooldown in seconds. 0 means none, up to 7200 (2 hours). The last use is saved on your character in world time, so restarting the game does not reset it.", new AcceptableValueRange<float>(0f, 7200f)));
		TeleportPlayerEnabled = base.Config.Bind("11. Teleport to Player", "TeleportPlayerEnabled", defaultValue: false, "Opens a list of online players and teleports to the one you pick. They must have map position sharing enabled, otherwise the server never sends their coordinates.");
		TeleportPlayerKey = base.Config.Bind("11. Teleport to Player", "TeleportPlayerKey", new KeyboardShortcut(KeyCode.G), "Hotkey that opens and closes the player list.");
		TeleportPlayerCooldown = base.Config.Bind("11. Teleport to Player", "TeleportPlayerCooldown", 0f, new ConfigDescription("Cooldown in seconds. 0 means none, up to 7200 (2 hours). The last use is saved on your character in world time, so restarting the game does not reset it.", new AcceptableValueRange<float>(0f, 7200f)));
		QuickSlotsEnabled = base.Config.Bind("12. Quick Slots", "QuickSlotsEnabled", defaultValue: false, "Turns a row of your inventory into quick-use slots. Hold the modifier and press a number key to use the item without opening the inventory.");
		QuickSlotRowFromBottom = base.Config.Bind("12. Quick Slots", "QuickSlotRowFromBottom", 1, new ConfigDescription("Which row to use, counted from the bottom. 1 is the bottom row.", new AcceptableValueRange<int>(1, 5)));
		QuickSlotModifier = base.Config.Bind("12. Quick Slots", "QuickSlotModifier", new KeyboardShortcut(KeyCode.LeftAlt), "Modifier held together with the number keys, so quick slots do not clash with the vanilla hotbar.");
		QuickSlotKeys[0] = base.Config.Bind("12. Quick Slots", "QuickSlotKey1", KeyboardShortcut.Empty, "Key that uses this quick slot on its own, no modifier. Leave empty to use only modifier + number. Pick a key the game does not use.");
		QuickSlotKeys[1] = base.Config.Bind("12. Quick Slots", "QuickSlotKey2", KeyboardShortcut.Empty, "Key that uses this quick slot on its own, no modifier. Leave empty to use only modifier + number. Pick a key the game does not use.");
		QuickSlotKeys[2] = base.Config.Bind("12. Quick Slots", "QuickSlotKey3", KeyboardShortcut.Empty, "Key that uses this quick slot on its own, no modifier. Leave empty to use only modifier + number. Pick a key the game does not use.");
		QuickSlotKeys[3] = base.Config.Bind("12. Quick Slots", "QuickSlotKey4", KeyboardShortcut.Empty, "Key that uses this quick slot on its own, no modifier. Leave empty to use only modifier + number. Pick a key the game does not use.");
		QuickSlotKeys[4] = base.Config.Bind("12. Quick Slots", "QuickSlotKey5", KeyboardShortcut.Empty, "Key that uses this quick slot on its own, no modifier. Leave empty to use only modifier + number. Pick a key the game does not use.");
		QuickSlotKeys[5] = base.Config.Bind("12. Quick Slots", "QuickSlotKey6", KeyboardShortcut.Empty, "Key that uses this quick slot on its own, no modifier. Leave empty to use only modifier + number. Pick a key the game does not use.");
		QuickSlotKeys[6] = base.Config.Bind("12. Quick Slots", "QuickSlotKey7", KeyboardShortcut.Empty, "Key that uses this quick slot on its own, no modifier. Leave empty to use only modifier + number. Pick a key the game does not use.");
		QuickSlotKeys[7] = base.Config.Bind("12. Quick Slots", "QuickSlotKey8", KeyboardShortcut.Empty, "Key that uses this quick slot on its own, no modifier. Leave empty to use only modifier + number. Pick a key the game does not use.");
		ShowQuickSlotBar = base.Config.Bind("12. Quick Slots", "ShowQuickSlotBar", defaultValue: true, "Draw an on-screen bar showing the quick slots.");
		QuickSlotBarX = base.Config.Bind("12. Quick Slots", "QuickSlotBarX", 0.5f, new ConfigDescription("Horizontal position of the bar. 0 is the left edge, 1 the right.", new AcceptableValueRange<float>(0f, 1f)));
		QuickSlotBarY = base.Config.Bind("12. Quick Slots", "QuickSlotBarY", 0.88f, new ConfigDescription("Vertical position of the bar. 0 is the top edge, 1 the bottom.", new AcceptableValueRange<float>(0f, 1f)));
		QuickSlotBarSize = base.Config.Bind("12. Quick Slots", "QuickSlotBarSize", 48f, new ConfigDescription("Size of one slot in pixels.", new AcceptableValueRange<float>(28f, 80f)));
		QuickSlotBarOpacity = base.Config.Bind("12. Quick Slots", "QuickSlotBarOpacity", 0.55f, new ConfigDescription("Opacity of the slot backgrounds on the on-screen bar. 0 shows only the icons, 1 is fully black.", new AcceptableValueRange<float>(0f, 1f)));
		QuickSlotBarHideInInventory = base.Config.Bind("12. Quick Slots", "QuickSlotBarHideInInventory", defaultValue: false, "Hides the on-screen quick slot bar while the inventory is open. The quick slot row inside the inventory stays visible.");
		EquipmentRowEnabled = base.Config.Bind("13. Equipment Area", "EquipmentRowEnabled", defaultValue: false, "Reserves rows near the bottom for worn gear. Equipped items move there automatically and picked-up loot never lands there. Items stay in the normal inventory, so nothing is lost if the mod is removed.");
		EquipmentRowFromBottom = base.Config.Bind("13. Equipment Area", "EquipmentRowFromBottom", 2, new ConfigDescription("First reserved row, counted from the bottom. 1 is the bottom row, 2 the one above it. Same counting as the quick slots.", new AcceptableValueRange<int>(1, 8)));
		EquipmentRowCount = base.Config.Bind("13. Equipment Area", "EquipmentRowCount", 1, new ConfigDescription("How many rows to reserve, counting upwards from the first. One row is 8 slots, usually enough.", new AcceptableValueRange<int>(1, 3)));
		SkillGainRate = base.Config.Bind("14. Skills", "SkillGainRate", 1f, new ConfigDescription("Skill experience multiplier. 1 is vanilla. Applies to every skill. The level cap stays at 100.", new AcceptableValueRange<float>(0.1f, 20f)));
		Skills.SkillType[] types = SkillRates.Types;
		for (int i = 0; i < types.Length; i++)
		{
			Skills.SkillType key = types[i];
			SkillRates.Rates[key] = base.Config.Bind("14. Skills", "Rate" + key, 1f, new ConfigDescription("XP rate for this skill. It multiplies the overall rate above. 1 leaves it as is, 0 stops this skill from rising any further.", new AcceptableValueRange<float>(0f, 10f)));
		}
		PlayerNameplateDistance = base.Config.Bind("15. Nameplates", "PlayerNameplateDistance", 10f, new ConfigDescription("How far away player nameplates stay visible, in metres. Vanilla is 10. Enemy health bars keep their vanilla range.", new AcceptableValueRange<float>(10f, 500f)));
		HighlightRows = base.Config.Bind("16. Slot Colors", "HighlightRows", defaultValue: false, "Tints the quick slot row and the equipment rows so you can tell them apart at a glance.");
		QuickSlotTint = base.Config.Bind("16. Slot Colors", "QuickSlotTint", "#4AA3FF40", "Quick slot row colour as #RRGGBBAA. The last two digits are opacity.");
		EquipmentTint = base.Config.Bind("16. Slot Colors", "EquipmentTint", "#FFD24A40", "Equipment row colour as #RRGGBBAA. The last two digits are opacity.");
		QualityColors = base.Config.Bind("16. Slot Colors", "QualityColors", defaultValue: false, "Colors the quality number in your inventory by level (2 green, 3 blue, 4 purple, 5 orange).");
		DurabilityColors = base.Config.Bind("16. Slot Colors", "DurabilityColors", defaultValue: false, "Colors durability bars green, yellow or red by how much is left. Applies to the inventory and the hotbar.");
		HotbarAmmoCount = base.Config.Bind("16. Slot Colors", "HotbarAmmoCount", defaultValue: false, "Shows how many arrows or bolts you carry on the bow and crossbow slots of the hotbar.");
		PassiveGuardianPower = base.Config.Bind("17. Forsaken Power", "PassiveGuardianPower", defaultValue: false, "Every Forsaken power you have claimed stays active. No activation key and no cooldown. A power is remembered the first time you select it at the sacrificial stones.");
		GuardianPowerCooldown = base.Config.Bind("17. Forsaken Power", "GuardianPowerCooldown", 100f, new ConfigDescription("Time (%) before a Forsaken Power can be used again. 100 is vanilla (20 min), 50 is half, 0 lets you use it again right away. For when 'Always active' is off.", new AcceptableValueRange<float>(0f, 100f)));
		BlueprintEnabled = base.Config.Bind("18. Blueprint", "BlueprintEnabled", defaultValue: false, "Copies everything around you and rebuilds it elsewhere. Chest contents, sign text and other saved state come along.");
		BlueprintCopyKey = base.Config.Bind("18. Blueprint", "BlueprintCopyKey", new KeyboardShortcut(KeyCode.F7), "Opens the selection window, using where you stand as the anchor.");
		BlueprintPasteKey = base.Config.Bind("18. Blueprint", "BlueprintPasteKey", new KeyboardShortcut(KeyCode.F8), "Places the copied build at your position. A confirmation window opens first.");
		BlueprintRadius = base.Config.Bind("18. Blueprint", "BlueprintRadius", 30f, new ConfigDescription("Horizontal radius in metres. A radius of 30 covers 60 metres across.", new AcceptableValueRange<float>(5f, 100f)));
		BlueprintUp = base.Config.Bind("18. Blueprint", "BlueprintUp", 30f, new ConfigDescription("How far above the anchor to include, in metres. Raise it if roofs get cut off.", new AcceptableValueRange<float>(5f, 100f)));
		BlueprintDown = base.Config.Bind("18. Blueprint", "BlueprintDown", 15f, new ConfigDescription("How far below the anchor to include, in metres. Raise it if you have a cellar.", new AcceptableValueRange<float>(5f, 100f)));
		BlueprintPiecesPerFrame = base.Config.Bind("18. Blueprint", "BlueprintPiecesPerFrame", 20, new ConfigDescription("Pieces created per frame. Lower is slower but smoother.", new AcceptableValueRange<int>(1, 200)));
		BlueprintNoCollapse = base.Config.Bind("18. Blueprint", "BlueprintNoCollapse", defaultValue: true, "Stops pasted builds from collapsing for lack of support, even if the new ground does not match. Buildings you placed yourself are unaffected.");
		BlueprintCopyTerrain = base.Config.Bind("18. Blueprint", "BlueprintCopyTerrain", defaultValue: true, "Copies the levelled terrain as well, reshaping the ground at the new spot to match the old one.");
		NoRainDamage = base.Config.Bind("19. Building", "NoRainDamage", defaultValue: false, "Buildings without a roof no longer wear down in the rain. Collapsing for lack of support is handled by the structural integrity option.");
		IgnoreStructuralIntegrity = base.Config.Bind("19. Building", "IgnoreStructuralIntegrity", defaultValue: false, "Ignores structural integrity so you can build anywhere without supports. WARNING: switching this back off collapses anything that cannot stand on its own.");
		BuildInNoBuildZones = base.Config.Bind("19. Building", "BuildInNoBuildZones", defaultValue: false, "Lets you place and remove pieces and edit terrain where building is blocked ('A mystical force in this area stops you'), such as around the traders. Other players' wards still apply. Only affects the player who turns it on.");
		NoBuildCost = base.Config.Bind("19. Building", "NoBuildCost", defaultValue: false, "Build pieces without materials, like the 'No Build Cost' world modifier. You still need to know the recipe and be near a workbench. While on, removed pieces give back no materials. Only affects the player who turns it on.");
		NoCraftCost = base.Config.Bind("19. Building", "NoCraftCost", defaultValue: false, "Craft and upgrade items without materials. You still need to know the recipe and have the right station level. Only affects the player who turns it on.");
		AreaRepairRadius = base.Config.Bind("19. Building", "AreaRepairRadius", 0f, new ConfigDescription("When you repair a piece with the hammer, damaged pieces within this radius (m) are repaired too. 0 is vanilla, only the piece you aim at. It does not matter who built them. As in vanilla, the piece's crafting station must be nearby, and pieces inside other players' wards are skipped. Stamina and hammer durability are used once per swing.", new AcceptableValueRange<float>(0f, 30f)));
		TerrainToolRadius = base.Config.Bind("19. Building", "TerrainToolRadius", 100f, new ConfigDescription("Work radius of tools that reshape the ground, like the hoe and cultivator (%). 100 is vanilla, 200 is twice as wide. Digging with a pickaxe is unchanged. In multiplayer the player who owns that ground decides.", new AcceptableValueRange<float>(50f, 300f)));
		TerrainToolRadius.SettingChanged += delegate
		{
			TerrainRadius.Apply();
		};
		PathSpeedPercent = base.Config.Bind("44. Movement", "PathSpeedPercent", 100f, new ConfigDescription("Walking and running speed on dirt paths, paved roads and building floors (%). 100 is vanilla. Only affects your own character.", new AcceptableValueRange<float>(100f, 200f)));
		SwimSpeedPercent = base.Config.Bind("44. Movement", "SwimSpeedPercent", 100f, new ConfigDescription("Swimming speed (%). 100 is vanilla. Only affects your own character.", new AcceptableValueRange<float>(100f, 300f)));
		SwimStaminaPercent = base.Config.Bind("44. Movement", "SwimStaminaPercent", 100f, new ConfigDescription("Stamina used while swimming (%). 100 is vanilla, 0 uses none. Only affects your own character.", new AcceptableValueRange<float>(0f, 100f)));
		WalkSpeedPercent = base.Config.Bind("44. Movement", "WalkSpeedPercent", 100f, new ConfigDescription("Speed when moving normally (not sprinting) and in walk mode (%). 100 is vanilla. Only affects your own character.", new AcceptableValueRange<float>(50f, 200f)));
		RunSpeedPercent = base.Config.Bind("44. Movement", "RunSpeedPercent", 100f, new ConfigDescription("Sprint speed (%). 100 is vanilla. The Run skill bonus (up to +25%) still applies on top, so go below 100 if a high skill makes you too fast. Only affects your own character.", new AcceptableValueRange<float>(50f, 200f)));
		SneakSpeedPercent = base.Config.Bind("44. Movement", "SneakSpeedPercent", 100f, new ConfigDescription("Sneaking speed (%). 100 is vanilla. The slow walk when over the weight limit stays as it is. Only affects your own character.", new AcceptableValueRange<float>(50f, 200f)));
		JumpHeightPercent = base.Config.Bind("44. Movement", "JumpHeightPercent", 100f, new ConfigDescription("Jump height (%). 100 is vanilla. The Jump skill bonus still applies on top, so go below 100 if a high skill makes you jump too high. Only affects your own character.", new AcceptableValueRange<float>(25f, 200f)));
		RunStaminaPercent = base.Config.Bind("44. Movement", "RunStaminaPercent", 100f, new ConfigDescription("Stamina used while sprinting (%). 100 is vanilla, 0 uses none. Multiplies separately from the stamina cost in 29. Stamina. Only affects your own character.", new AcceptableValueRange<float>(0f, 200f)));
		SneakStaminaPercent = base.Config.Bind("44. Movement", "SneakStaminaPercent", 100f, new ConfigDescription("Stamina used while sneaking (%). 100 is vanilla, 0 uses none. Multiplies separately from the stamina cost in 29. Stamina. Only affects your own character.", new AcceptableValueRange<float>(0f, 200f)));
		JumpStaminaPercent = base.Config.Bind("44. Movement", "JumpStaminaPercent", 100f, new ConfigDescription("Stamina used per jump (%). 100 is vanilla, 0 uses none. Multiplies separately from the stamina cost in 29. Stamina. Only affects your own character.", new AcceptableValueRange<float>(0f, 200f)));
		ExtraSnapPoints = base.Config.Bind("19. Building", "ExtraSnapPoints", defaultValue: false, "Adds snap points to the middle of poles and beams, the middle of wall and floor edges, and the base of furniture. They also show up in the points you pick with Q/E.");
		SnapTargetEnabled = base.Config.Bind("19. Building", "SnapTargetEnabled", defaultValue: false, "While building, press the key to pick a snap point on the piece you are looking at, and the piece you place attaches there from any distance. Looking elsewhere or cycling past the last point goes back to automatic.");
		SnapTargetKey = base.Config.Bind("19. Building", "SnapTargetKey", new KeyboardShortcut(KeyCode.Z), "Key that moves to the next snap point on the piece you are looking at.");
		BuildTilt = base.Config.Bind("19. Building", "BuildTilt", defaultValue: false, "Hold a modifier key and scroll to tilt pieces forward or sideways. One step is 22.5 degrees.");
		TiltKeyX = base.Config.Bind("19. Building", "TiltKeyX", new KeyboardShortcut(KeyCode.LeftControl), "Hold and scroll to tilt forward or back.");
		TiltKeyZ = base.Config.Bind("19. Building", "TiltKeyZ", new KeyboardShortcut(KeyCode.LeftAlt), "Hold and scroll to tilt sideways.");
		TiltResetKey = base.Config.Bind("19. Building", "TiltResetKey", new KeyboardShortcut(KeyCode.K), "Resets the tilt to zero.");
		StationRangeEnabled = base.Config.Bind("20. Station Range", "StationRangeEnabled", defaultValue: false, "Sets the build radius of workbenches, forges and other stations. The area that blocks monster spawns grows with it.");
		StationBuildRange = base.Config.Bind("20. Station Range", "StationBuildRange", 50f, new ConfigDescription("Station build radius in metres. The vanilla value is 10.", new AcceptableValueRange<float>(10f, 100f)));
		FeedFromContainers = base.Config.Bind("21. Feed Stations", "FeedFromContainers", defaultValue: false, "Kilns, smelters, cooking stations, fermenters, ballistae and shield generators pull their fuel and input from nearby chests when you have none on you. Uses the search radius from section 4.");
		FeedCookingStations = base.Config.Bind("21. Feed Stations", "FeedCookingStations", defaultValue: true, "Cooking stations, iron cooking stations and ovens also take food and fuel from nearby chests. Turn it off and only what you carry goes on them, handy when you keep raw meat in chests for recipes.");
		HoldFillRate = base.Config.Bind("21. Feed Stations", "HoldFillRate", 5f, new ConfigDescription("How many items per second go into kilns, smelters, windmills, spinning wheels, ovens, fires and similar stations while you hold E. 5 is vanilla. Faster filling applies to stations your game owns; stations owned by another player fill at vanilla speed so they cannot overfill.", new AcceptableValueRange<float>(5f, 20f)));
		ProtectRareWood = base.Config.Bind("21. Feed Stations", "ProtectRareWood", defaultValue: true, "When pulling from chests, keep fine wood, core wood, yggdrasil wood and blackwood out of kilns and other stations. What you carry yourself works as in vanilla.");
		MeleeAimAngle = base.Config.Bind("22. Melee", "MeleeAimAngle", 0f, new ConfigDescription("How far (degrees) melee attacks follow where you look up or down. 0 is vanilla, where swings and stabs always go straight ahead. Helps hit enemies a little below or above you on slopes. Only affects your own attacks.", new AcceptableValueRange<float>(0f, 90f)));
		ConvergeAim = base.Config.Bind("8. Archery", "ConvergeAim", defaultValue: false, "Makes arrows land on the crosshair. Vanilla fires parallel to the camera from the bow, so shots always land slightly low.");
		NoProjectileSpread = base.Config.Bind("8. Archery", "NoProjectileSpread", defaultValue: false, "Your arrows and magic fly straight to where you aim, with no random spread. Multi-shot magic like ice shards lands on one spot.");
		UpgradeNeverBreak = base.Config.Bind("24. Reforging", "UpgradeNeverBreak", defaultValue: false, "A failed reforge no longer destroys the item. It drops a level instead.");
		UpgradeAlwaysSucceed = base.Config.Bind("24. Reforging", "UpgradeAlwaysSucceed", defaultValue: false, "Reforging always succeeds. Failure is removed entirely.");
		WindowOpacity = base.Config.Bind("0. Menu", "WindowOpacity", 0.8f, new ConfigDescription("Opacity of the settings window background. 1 is fully opaque.", new AcceptableValueRange<float>(0.3f, 1f)));
		UiAutoScale = base.Config.Bind("0. Menu", "UiAutoScale", defaultValue: true, "On screens bigger than 1080p, windows and text grow to match. On 4K they are twice as big.");
		UiScalePercent = base.Config.Bind("0. Menu", "UiScalePercent", 100f, new ConfigDescription("Window and text size (%). Applied on top of the automatic scaling.", new AcceptableValueRange<float>(50f, 300f)));
		ShowCategoryList = base.Config.Bind("0. Menu", "ShowCategoryList", defaultValue: true, "Adds a list of categories to the right side of the settings window. Click one to jump straight to it. The window gets wider by that much.");
		WindowWidth = base.Config.Bind("0. Menu", "WindowWidth", 560f, new ConfigDescription("Width of the settings window, not counting the category list on the right. Dragging the bottom-right corner of the window changes it too.", new AcceptableValueRange<float>(380f, 1600f)));
		WindowHeight = base.Config.Bind("0. Menu", "WindowHeight", 640f, new ConfigDescription("Height of the settings window. Dragging the bottom-right corner of the window changes it too.", new AcceptableValueRange<float>(300f, 1400f)));
		WindowX = base.Config.Bind("0. Menu", "WindowX", 80f, "Horizontal position of the settings window. Dragging it by the title bar saves this automatically.");
		WindowY = base.Config.Bind("0. Menu", "WindowY", 80f, "Vertical position of the settings window. Dragging it by the title bar saves this automatically.");
		NoRoofNeeded = base.Config.Bind("25. Shelter", "NoRoofNeeded", defaultValue: false, "Workbenches, forges, smelters and fermenters no longer require shelter. Other requirements such as fire are unchanged.");
		RecycleEnabled = base.Config.Bind("26. Recycle", "RecycleEnabled", defaultValue: false, "Put the cursor on an item in your inventory and hold the key to turn it back into materials. You get back exactly what crafting and upgrading it consumed.");
		RecycleKey = base.Config.Bind("26. Recycle", "RecycleKey", new KeyboardShortcut(KeyCode.R), "Key to break an item down. Only works while the inventory is open. Hold Shift as well to break down the whole stack.");
		RecycleRate = base.Config.Bind("26. Recycle", "RecycleRate", 100f, new ConfigDescription("How much of the materials you get back (%). 100 returns everything that went in. Above 100, crafting and recycling over and over multiplies your materials.", new AcceptableValueRange<float>(10f, 300f)));
		RecycleHoldSeconds = base.Config.Bind("26. Recycle", "RecycleHoldSeconds", 0.5f, new ConfigDescription("How long the key has to be held before the item is broken down, in seconds. This is what keeps you from destroying something by a stray keypress.", new AcceptableValueRange<float>(0.1f, 3f)));
		LootMultiplierEnabled = base.Config.Bind("27. Loot", "LootMultiplierEnabled", defaultValue: false, "Multiplies how much enemies drop by the value below. What they drop does not change, only how many.");
		LootMultiplier = base.Config.Bind("27. Loot", "LootMultiplier", 2f, new ConfigDescription("Loot amount multiplier. Capped at 200 of any one item.", new AcceptableValueRange<float>(1f, 10f)));
		InstantLootDrop = base.Config.Bind("27. Loot", "InstantLootDrop", defaultValue: false, "Loot drops the moment an enemy dies, where it died. In vanilla you have to wait for the corpse to rot away. The corpse still stays.");
		ResourceMultiplier = base.Config.Bind("27. Loot", "ResourceMultiplier", defaultValue: false, "The same multiplier is applied to ore, wood and anything else you break open. Chests and foraged plants are included.");
		AutoPickupRange = base.Config.Bind("27. Loot", "AutoPickupRange", 2f, new ConfigDescription("How far away items are picked up automatically (m). 2 is vanilla.", new AcceptableValueRange<float>(1f, 20f)));
		FloatingItems = base.Config.Bind("27. Loot", "FloatingItems", defaultValue: false, "Dropped items float on water like wood instead of sinking. Applies to items that appear or load after turning it on.");
		PortalMapEnabled = base.Config.Bind("28. Map Teleport", "PortalMapEnabled", defaultValue: false, "Enter a portal and click another portal pin to travel. This mode suspends free map teleport. Multiplayer servers also require the same mod version.");
		PortalMapRestrictItems = base.Config.Bind("28. Map Teleport", "PortalMapRestrictItems", defaultValue: true, "Apply departure portal type and world cargo rules to portal map travel, overriding Unrestricted Portals for this check. Turning this off bypasses cargo restrictions only.");
		TeleportMapEnabled = base.Config.Bind("28. Map Teleport", "TeleportMapEnabled", defaultValue: false, "Open the map, put the cursor where you want to go and hold the key to travel there. Places you have not explored are refused.");
		TeleportMapKey = base.Config.Bind("28. Map Teleport", "TeleportMapKey", new KeyboardShortcut(KeyCode.T), "Key for map teleport. Only works while the large map is open.");
		TeleportMapHoldSeconds = base.Config.Bind("28. Map Teleport", "TeleportMapHoldSeconds", 0.8f, new ConfigDescription("How long the key has to be held before you travel, in seconds. This is what stops you from flying off to a spot you misclicked.", new AcceptableValueRange<float>(0.1f, 3f)));
		TeleportMapCooldown = base.Config.Bind("28. Map Teleport", "TeleportMapCooldown", 0f, new ConfigDescription("Cooldown in seconds. 0 means none, up to 7200 (2 hours). The last use is saved on your character in world time, so restarting the game does not reset it.", new AcceptableValueRange<float>(0f, 7200f)));
		TeleportMapBlockInCombat = base.Config.Bind("28. Map Teleport", "TeleportMapBlockInCombat", defaultValue: false, "Blocks travel if you took damage in the last 5 seconds.");
		NoFoodDecay = base.Config.Bind("33. Food", "NoFoodDecay", defaultValue: false, "Food keeps its full health and stamina bonus for its whole duration instead of fading out. The timer is unchanged, so food still runs out when it normally would.");
		FoodTimerSpeed = base.Config.Bind("33. Food", "FoodTimerSpeed", 100f, new ConfigDescription("How fast food time runs out (%). 100 is vanilla, 50 lasts twice as long, 0 never runs out. Below 100 you can also swap food when all slots are full; the one with the least time left is replaced.", new AcceptableValueRange<float>(0f, 100f)));
		MeadCooldown = base.Config.Bind("33. Food", "MeadCooldown", 100f, new ConfigDescription("Time (%) until you can drink another mead. 100 is vanilla, 50 is half, 0 lets you drink again right away. How long mead effects such as resistances last is unchanged.", new AcceptableValueRange<float>(0f, 100f)));
		MeadDuration = base.Config.Bind("33. Food", "MeadDuration", 100f, new ConfigDescription("How long mead effects last (%). 100 is vanilla, 200 lasts twice as long. Covers resistance, speed, lingering regen meads and the like. Meads that refill health, stamina or eitr right away are unchanged. You cannot drink the same mead while its effect is still on, so lower the mead cooldown if you want to drink again early.", new AcceptableValueRange<float>(100f, 1000f)));
		AutoEat = base.Config.Bind("33. Food", "AutoEat", defaultValue: false, "When a food you have eaten runs down to the level below, the same food from your inventory is eaten again. Only the foods you are already eating are topped up; empty slots are not filled with new food.");
		AutoEatPercent = base.Config.Bind("33. Food", "AutoEatPercent", 50f, new ConfigDescription("Eat again once the time left drops below this (%). The game only lets you eat the same food again below half, so 50 is the earliest.", new AcceptableValueRange<float>(1f, 50f)));
		AutoEatKey = base.Config.Bind("33. Food", "AutoEatKey", KeyboardShortcut.Empty, "Key to turn auto eat on and off. Leave it empty to use only the switch above.");
		FoodMinStrength = base.Config.Bind("33. Food", "FoodMinStrength", 100f, new ConfigDescription("Lowest strength food may decay to, as a percentage. 100 keeps it at full for the whole duration, 50 lets it fall to half, 0 is vanilla.", new AcceptableValueRange<float>(0f, 100f)));
		StaminaCost = base.Config.Bind("29. Stamina", "StaminaCost", 100f, new ConfigDescription("Stamina cost (%). 100 is vanilla, 50 is half, 0 never drains. Covers running, jumping, attacking, dodging, gathering and crafting.", new AcceptableValueRange<float>(0f, 100f)));
		EitrCost = base.Config.Bind("29. Stamina", "EitrCost", 100f, new ConfigDescription("Eitr (%) used by staffs and other magic. 100 is vanilla, 50 is half, 0 lets you cast without any eitr.", new AcceptableValueRange<float>(0f, 100f)));
		StaminaRegenPercent = base.Config.Bind("29. Stamina", "StaminaRegenPercent", 100f, new ConfigDescription("How fast stamina refills (%). 100 is vanilla, 200 is twice as fast. Only affects your own character.", new AcceptableValueRange<float>(100f, 500f)));
		StaminaRegenDelayPercent = base.Config.Bind("29. Stamina", "StaminaRegenDelayPercent", 100f, new ConfigDescription("How long stamina waits before it starts refilling after you use it (%). 100 is vanilla, 0 refills right away.", new AcceptableValueRange<float>(0f, 100f)));
		BuildStaminaRate = base.Config.Bind("29. Stamina", "BuildStaminaRate", 100f, new ConfigDescription("Stamina (%) used by the hammer, hoe and cultivator when building, removing and shaping terrain. 100 is vanilla, 0 costs nothing. Works separately from the stamina cost above.", new AcceptableValueRange<float>(0f, 100f)));
		AlwaysRunEnabled = base.Config.Bind("30. Always Run", "AlwaysRunEnabled", defaultValue: false, "You run without holding Shift. Sneaking and the walk toggle are left alone.");
		AlwaysRunKey = base.Config.Bind("30. Always Run", "AlwaysRunKey", new KeyboardShortcut(KeyCode.J), "Key that turns always run on and off.");
		EquipWhileRunning = base.Config.Bind("31. Weapon Swap", "EquipWhileRunning", defaultValue: false, "Weapons swap while you are running. Vanilla wipes the equip queue every frame you run, so a swap only goes through once you stop or swing. Other queued actions such as reloading are left alone.");
		ReloadWhileRunning = base.Config.Bind("31. Weapon Swap", "ReloadWhileRunning", defaultValue: false, "Crossbows keep reloading while you run. In vanilla, running cancels the reload.");
		KeepWeaponsInWater = base.Config.Bind("31. Weapon Swap", "KeepWeaponsInWater", defaultValue: false, "Weapons and shields stay in your hands while swimming. You still cannot attack in water, as in vanilla.");
		AutoEquipShield = base.Config.Bind("31. Weapon Swap", "AutoEquipShield", defaultValue: false, "When you equip a one-handed weapon with nothing in your left hand, the shield with the best block power in your bag is equipped too.");
		FishingReelSpeed = base.Config.Bind("40. Fishing", "FishingReelSpeed", 100f, new ConfigDescription("How fast you reel in the line (%). 100 is vanilla, 200 is twice as fast.", new AcceptableValueRange<float>(100f, 500f)));
		FishingInstant = base.Config.Bind("40. Fishing", "FishingInstant", defaultValue: false, "Fish are hooked the moment they bite and landed the moment they are hooked. No reeling and no stamina needed.");
		TeleportPets = base.Config.Bind("32. Pets", "TeleportPets", defaultValue: false, "Tamed animals you told to follow travel with you through portals and map teleports. Ones told to stay are left where they are.");
		CommandAllTamed = base.Config.Bind("32. Pets", "CommandAllTamed", defaultValue: false, "Press E on any tamed animal, not only wolves, to switch between follow and stay: boars, lox, moose, hens, asksvin and tamed animals from other mods. This replaces petting them. Summons work as in vanilla.");
		TamingTime = base.Config.Bind("32. Pets", "TamingTime", 100f, new ConfigDescription("Time (%) it takes to tame an animal. 100 is vanilla, 50 is twice as fast, 10 is ten times as fast.", new AcceptableValueRange<float>(5f, 100f)));
		TamedBuildDamage = base.Config.Bind("32. Pets", "TamedBuildDamage", 100f, new ConfigDescription("How much damage tamed animals and summons deal to buildings (%). 100 is vanilla, 0 means none. Lox chip away at walls just by running into them. In multiplayer it applies when the building's owner has the mod.", new AcceptableValueRange<float>(0f, 100f)));
		ShowTameInfo = base.Config.Bind("32. Pets", "ShowTameInfo", defaultValue: false, "Shows how long a tamed or taming animal stays fed, how long until it is tamed, and how long until a young one grows up, when you look at it. Warm eggs show how long until they hatch.");
		TeleportPetRange = base.Config.Bind("32. Pets", "TeleportPetRange", 20f, new ConfigDescription("How far to look for animals to bring along, in metres. Anything further away is left behind.", new AcceptableValueRange<float>(5f, 100f)));
		ProductionSpeed = base.Config.Bind("36. Production", "ProductionSpeed", 1f, new ConfigDescription("Speed multiplier for smelters, kilns, blast furnaces, windmills, spinning wheels, eitr refineries, fermenters, beehives, sap extractors and cooking stations. 1 is vanilla. Fuel per product stays the same.", new AcceptableValueRange<float>(1f, 10f)));
		ProductionCapacity = base.Config.Bind("36. Production", "ProductionCapacity", 1f, new ConfigDescription("Multiplier for how much ore, fuel and honey they hold. 1 is vanilla.", new AcceptableValueRange<float>(1f, 10f)));
		AutoDeposit = base.Config.Bind("36. Production", "AutoDeposit", defaultValue: false, "Puts finished products (coal, bars, flour, thread, honey, sap, meads, cooked food from cooking stations) into nearby chests instead of dropping them. Chests that already hold the item are filled first. If nothing fits, they drop as usual.");
		AutoFuel = base.Config.Bind("36. Production", "AutoFuel", defaultValue: false, "Refuels lit fires (campfires, hearths, torches and so on) and ovens that are baking with wood, resin and other fuel from nearby chests.");
		AutoLoadInputs = base.Config.Bind("36. Production", "AutoLoadInputs", defaultValue: false, "Loads wood into kilns, ore into smelters and blast furnaces, flax into spinning wheels, barley into windmills, soft tissue into eitr refineries, raw meat into lit cooking stations and mead bases into fermenters from nearby chests. Rare wood is skipped while rare wood protection is on. Also puts ice into frigid kilns.");
		InputReserve = base.Config.Bind("36. Production", "InputReserve", 50, new ConfigDescription("When loading, leave at least this many of each item in nearby chests, so the kiln does not burn all your wood.", new AcceptableValueRange<int>(0, 1000)));
		FuelReserve = base.Config.Bind("36. Production", "FuelReserve", 0, new ConfigDescription("When refueling smelters, keeps at least this many of each fuel in nearby chests. This covers coal and sap. Sap is also used for food and meads. 0 uses everything.", new AcceptableValueRange<int>(0, 1000)));
		AutoCooking = base.Config.Bind("36. Production", "AutoCooking", defaultValue: true, "Cooking stations and ovens are included in the automation above (loading, collecting and fuel). Turn off to cook by hand.");
		CookingReserve = base.Config.Bind("36. Production", "CookingReserve", 0, new ConfigDescription("When loading cooking stations and ovens, keep at least this many of each raw item in nearby chests. 0 uses them all.", new AcceptableValueRange<int>(0, 1000)));
		AutoFuelSmelters = base.Config.Bind("36. Production", "AutoFuelSmelters", defaultValue: false, "Refuels smelters and blast furnaces that have ore in them with coal and other fuel from nearby chests.");
		ProductionChestRange = base.Config.Bind("36. Production", "ProductionChestRange", 10f, new ConfigDescription("Chest range (m) for auto deposit and refuel, measured from the station.", new AcceptableValueRange<float>(2f, 200f)));
		InfiniteFireFuel = base.Config.Bind("36. Production", "InfiniteFireFuel", defaultValue: false, "Campfires, hearths, torches and other fires keep burning without fuel. In multiplayer the player who owns that fire decides.");
		ShowProductionTime = base.Config.Bind("36. Production", "ShowProductionTime", defaultValue: false, "Shows how long until the next product and until everything is done when you look at smelters, kilns, blast furnaces, windmills, spinning wheels, eitr refineries, fermenters, beehives and sap extractors. Cooking stations and ovens show when the food is done and when it burns.");
		PlantEverything = base.Config.Bind("37. Planting", "PlantEverything", defaultValue: false, "Lets you plant raspberry, blueberry and cloudberry bushes, mushrooms, thistle, dandelions and more with the cultivator. They are normal pickables and grow back after picking. Planted ones can be removed with the hammer, like other pieces.");
		CropsAnyBiome = base.Config.Bind("37. Planting", "CropsAnyBiome", defaultValue: false, "Seeds and saplings grow outside their own biome. In vanilla, barley or flax planted in the Meadows disappears when it is due to grow. Cultivated ground, sunlight, space, and the cold and heat of mountains and the Ashlands still apply. In multiplayer the player who owns that area decides.");
		PickableRegrowPercent = base.Config.Bind("37. Planting", "PickableRegrowPercent", 100f, new ConfigDescription("How long picked berries, mushrooms, flowers and the like take to grow back (%). 100 is vanilla, 50 is half, 200 is double. Applies to wild and planted ones. In multiplayer the player who owns that area decides.", new AcceptableValueRange<float>(10f, 300f)));
		ShowRegrowTime = base.Config.Bind("37. Planting", "ShowRegrowTime", defaultValue: false, "Shows how long until a picked bush grows back, and how long a planted crop or sapling still needs to grow, when you look at it. Mushrooms and flowers disappear completely when picked, so there is nothing to look at.");
		MassHarvest = base.Config.Bind("37. Planting", "MassHarvest", defaultValue: false, "Holding Shift while picking something also picks every matching one around you. Works for crops, berries and mushrooms. Replanting also applies if it is on.");
		MassHarvestRadius = base.Config.Bind("37. Planting", "MassHarvestRadius", 8f, new ConfigDescription("Radius for picking everything at once (m).", new AcceptableValueRange<float>(2f, 20f)));
		ReplantCrops = base.Config.Bind("37. Planting", "ReplantCrops", defaultValue: false, "Harvesting a grown crop on cultivated ground plants the same crop again in its place. You need a cultivator in your inventory, and seeds are used just as when planting with the cultivator. Nothing is planted without seeds. Wild ones are not replanted.");
		MapShare = base.Config.Bind("38. Map Sharing", "MapShare", defaultValue: false, "Automatically shares the explored map with other players. They need this mod too.");
		ShowClock = base.Config.Bind("39. Display", "ShowClock", defaultValue: false, "Shows the in-game day and time at the top of the screen.");
		ClockX = base.Config.Bind("39. Display", "ClockX", 0.5f, new ConfigDescription("Horizontal position of the clock. 0 is the left edge, 0.5 the middle, 1 the right edge.", new AcceptableValueRange<float>(0f, 1f)));
		ClockY = base.Config.Bind("39. Display", "ClockY", 0f, new ConfigDescription("Vertical position of the clock. 0 is the top edge, 1 the bottom edge.", new AcceptableValueRange<float>(0f, 1f)));
		ClockSize = base.Config.Bind("39. Display", "ClockSize", 100f, new ConfigDescription("Clock text size (%). 100 is the current size.", new AcceptableValueRange<float>(50f, 200f)));
		CameraFov = base.Config.Bind("39. Display", "CameraFov", 65f, new ConfigDescription("Field of view. 65 is vanilla.", new AcceptableValueRange<float>(40f, 120f)));
		CameraMaxDistance = base.Config.Bind("39. Display", "CameraMaxDistance", 6f, new ConfigDescription("How far the camera can zoom out from your character (m). 6 is vanilla.", new AcceptableValueRange<float>(2f, 30f)));
		WispRange = base.Config.Bind("39. Display", "WispRange", 100f, new ConfigDescription("How far the Wisplight clears mist (%). 100 is vanilla, 200 is double. Only affects your own screen.", new AcceptableValueRange<float>(50f, 500f)));
		WispRange.SettingChanged += delegate
		{
			WispLight.ApplyAll();
		};
		NoDamageFlash = base.Config.Bind("39. Display", "NoDamageFlash", defaultValue: false, "Stops the red screen flash when you get hit.");
		CameraShakePercent = base.Config.Bind("39. Display", "CameraShakePercent", 100f, new ConfigDescription("Strength of camera shake (%). 100 is vanilla, 0 turns it off.", new AcceptableValueRange<float>(0f, 100f)));
		SleepAnyBed = base.Config.Bind("45. Comfort", "SleepAnyBed", defaultValue: false, "Lets you sleep in other players' beds with E. In your own beds that are not your spawn point, Shift+E sleeps without moving your spawn point. When you can sleep (night, roof, fire, no enemies) works as in vanilla.");
		SkipIntro = base.Config.Bind("45. Comfort", "SkipIntro", defaultValue: false, "Skips the Valkyrie intro for new characters and puts you straight at the starting point.");
		AutoDoors = base.Config.Bind("45. Comfort", "AutoDoors", defaultValue: false, "Doors built by players open as you walk toward them and close once you have moved away. Only doors you opened are closed, and not while someone else is next to them. Doors that need a key and dungeon doors are unchanged.");
		RestedDelay = base.Config.Bind("45. Comfort", "RestedDelay", 20f, new ConfigDescription("How long you have to be resting (near a fire, under a roof) before the Rested buff starts, in seconds. 20 is vanilla. Only affects your own character.", new AcceptableValueRange<float>(0f, 20f)));
		PassThroughTamed = base.Config.Bind("45. Comfort", "PassThroughTamed", defaultValue: false, "You no longer bump into or get stuck on tamed animals and summons (skeletons, spirit summons). Tamed animals from other mods count too. Attacks and arrows hit as before. Only affects your own character.");
		WeatherEnabled = base.Config.Bind("35. Weather", "WeatherEnabled", defaultValue: false, "Leans the weather toward calm or rough. It only chooses among the weather each area already has, so mountains stay snowy and cold even when calm. Raids and boss fights keep their own weather.");
		WeatherIntensity = base.Config.Bind("35. Weather", "WeatherIntensity", 50f, new ConfigDescription("0 gives only the calmest weather an area has, 100 only the roughest. 50 is vanilla.", new AcceptableValueRange<float>(0f, 100f)));
		FogDensity = base.Config.Bind("35. Weather", "FogDensity", 100f, new ConfigDescription("Fog density (%). 100 is vanilla, 50 is half, 0 removes fog. Works separately from the weather settings above and only changes your own screen. The mist in the Mistlands is not affected.", new AcceptableValueRange<float>(0f, 200f)));
		DaylightPercent = base.Config.Bind("35. Weather", "DaylightPercent", 70f, new ConfigDescription("Share of the 30-minute day that is daylight (%). 70 is vanilla (21 min day, 9 min night), 80 gives a 24 min day and a 6 min night. The day length and day counter stay the same, and sleeping wakes you at the new dawn. In multiplayer, everyone should use the same value.", new AcceptableValueRange<float>(30f, 90f)));
		FreezeTime = base.Config.Bind("35. Weather", "FreezeTime", defaultValue: false, "Stops the time of day at the hour below. Only the sun and day and night stop. Days, crops, fermenters and smelters keep going. Stopped at night, monsters spawn as they do at night. Only applies to your own game, so in multiplayer others still see the real time.");
		FreezeTimeHour = base.Config.Bind("35. Weather", "FreezeTimeHour", 12f, new ConfigDescription("Hour to stop at (0-24). 6 is sunrise, 12 is noon, 18 is sunset, 0 is midnight.", new AcceptableValueRange<float>(0f, 24f)));
		AllowAchievements = base.Config.Bind("41. Achievements", "AllowAchievements", defaultValue: false, "Lets you earn achievements again on characters that used console cheats (devcommands) or on worlds changed with commands. Works the same as the game's hidden command yesiuseddevcommandsbutiwantmyachievementsanyway.");
		VeinMineOre = base.Config.Bind("42. Mining", "VeinMineOre", defaultValue: false, "Breaking one piece of an ore deposit with a pickaxe breaks the rest of it too. Covers anything that drops ore or scrap, like copper and silver deposits, muddy scrap piles and meteorites. Your pickaxe must be able to mine that deposit. Tin and obsidian are a single piece to begin with, so they are unchanged. In multiplayer only the player mining needs this mod.");
		VeinMineStone = base.Config.Bind("42. Mining", "VeinMineStone", defaultValue: false, "Breaking one piece of a large rock with a pickaxe breaks the rest of it too. Covers things that do not drop ore, like stone, black marble, ice and Leviathan barnacles. Small rocks are a single piece to begin with, so they are unchanged. In multiplayer only the player mining needs this mod.");
		TreeFellLogs = base.Config.Bind("42. Mining", "TreeFellLogs", defaultValue: false, "When you fell a tree with an axe, the fallen log keeps splitting on its own until it is all wood. Logs that split several times, like oak, are covered too. The amount of wood and the axe tier needed are the same as in vanilla, and other standing trees are left alone. In multiplayer only the player chopping needs this mod.");
		MultiCraftAmount = base.Config.Bind("43. Crafting", "MultiCraftAmount", 5, new ConfigDescription("How many you make at once when you hold Shift while crafting. 5 is vanilla.", new AcceptableValueRange<int>(2, 50)));
		KeepSailWind = base.Config.Bind("35. Weather", "KeepSailWind", defaultValue: true, "Keeps the wind at its vanilla strength whatever the weather. Calm weather also has weak wind, so turning this off can slow sailing down.");
		BoatSpeed = base.Config.Bind("34. Sailing", "BoatSpeed", 100f, new ConfigDescription("Top speed of boats (%). 100 is vanilla, 200 is twice as fast and speeds up twice as quickly. Works for both sail and paddling, and the turning circle stays the same. The faster you go, the harder rocks hit. In multiplayer the boat owner's value is used, so everyone should use the same value.", new AcceptableValueRange<float>(100f, 300f)));
		DungeonPinRange = base.Config.Bind("23. Map", "DungeonPinRange", 2000f, new ConfigDescription("Radius to search for dungeons and landmarks, in metres. 0 sweeps the whole map.", new AcceptableValueRange<float>(0f, 10000f)));
		DungeonPinRarity = base.Config.Bind("23. Map", "DungeonPinRarity", 30, new ConfigDescription("Skip any kind of place the world has more than this many of. Use it to drop the common dungeons like burial chambers and sunken crypts and keep only the rare ones. 0 shows everything.", new AcceptableValueRange<int>(0, 500)));
		DungeonPinMax = base.Config.Bind("23. Map", "DungeonPinMax", 200, new ConfigDescription("Most pins to place in one go. The nearest places are filled in first.", new AcceptableValueRange<int>(10, 1000)));
		ExploreRadius = base.Config.Bind("23. Map", "ExploreRadius", 100f, new ConfigDescription("How far the map is revealed around you while exploring (%). 100 is vanilla, 300 reveals three times as far. Revealed areas stay revealed.", new AcceptableValueRange<float>(100f, 1000f)));
		AutoPinOres = base.Config.Bind("23. Map", "AutoPinOres", defaultValue: false, "Pins ore deposits you come near on the map, like copper, tin, silver, obsidian, scrap piles and meteorites. The pin is removed once the deposit is mined out.");
		AutoPinPickables = base.Config.Bind("23. Map", "AutoPinPickables", defaultValue: false, "Pins things that grow back, like raspberries, blueberries, cloudberries, mushrooms and thistle, on the map when you come near. Nearby ones share one pin. Things you planted yourself are not pinned.");
		AutoPinRadius = base.Config.Bind("23. Map", "AutoPinRadius", 30f, new ConfigDescription("How close you need to be for the automatic pins (m).", new AcceptableValueRange<float>(10f, 40f)));
		AutoPinSkip = base.Config.Bind("23. Map", "AutoPinSkip", "", "Things the automatic pins leave out. Pick them under 'Choose what to pin' in the settings window (F1). Written as name tokens ($item_dandelion and so on), separated by commas. Pins already placed for them are removed too.");
		ToggleWindowKey = base.Config.Bind("0. Menu", "ToggleWindowKey", new KeyboardShortcut(KeyCode.F1), "Hotkey that opens and closes the settings window.");
		AutoPinDungeons = base.Config.Bind("23. Map", "AutoPinDungeons", defaultValue: false, "Automatically records nearby ground-level cave and dungeon entrances. Uses the automatic pin range without the manual reveal button's rarity filter.");
		AutoPinPortals = base.Config.Bind("23. Map", "AutoPinPortals", defaultValue: false, "Shows portals in explored areas with their tags. These temporary pins update when portals are renamed or removed and do not replace your own pins.");
		AutoPinMistlands = base.Config.Bind("23. Map", "AutoPinMistlands", defaultValue: false, "Shows nearby ancient roots, soft tissue and black marble while the area is loaded, using the automatic pin range. Dungeon and landmark markers are available separately.");
		ChestSizeEnabled = base.Config.Bind("9. Inventory", "ChestSizeEnabled", defaultValue: false, "Adjust chest rows separately for each chest type. Width and item positions stay unchanged; occupied rows are kept when reducing the size or disabling this option.");
		ChestRows = base.Config.Bind("9. Inventory", "ChestRows", "", "Chest row overrides, managed by the in-game menu. 0 or an omitted chest type uses its original size.");
		ReturnAllBuildMaterials = base.Config.Bind("19. Building", "ReturnAllBuildMaterials", defaultValue: false, "Hammer dismantling also returns building ingredients normally marked non-recoverable, such as resin. Free building, planted pickables and feasts retain their original safeguards. In multiplayer the owner of the building needs the option enabled.");
		AutomationNoInput = base.Config.Bind("36. Production", "AutomationNoInput", "", "Station types excluded from automatic input, managed by the in-game menu. Global automation switches still apply.");
		AutomationNoFuel = base.Config.Bind("36. Production", "AutomationNoFuel", "", "Station types excluded from automatic refuelling, managed by the in-game menu. Global automation switches still apply.");
		AutomationNoOutput = base.Config.Bind("36. Production", "AutomationNoOutput", "", "Station types excluded from automatic collection, managed by the in-game menu. Global automation switches still apply.");
		MigrateSections();
		MigrateStamina();
		Loc.Init();
		_harmony = new Harmony(PluginGuid);
		PatchEach();
		Log.LogInfo($"{PluginName} v{ReleaseVersion} loaded.");
	}

	private void PatchEach()
	{
		int num = 0;
		Type[] typesFromAssembly = AccessTools.GetTypesFromAssembly(typeof(AllInOnePlugin).Assembly);
		foreach (Type type in PatchOrder.ForRegistration(typesFromAssembly))
		{
			try
			{
				_harmony.CreateClassProcessor(type).Patch();
			}
			catch (Exception ex)
			{
				num++;
				Log.LogWarning("Patch failed: " + type.Name + " - " + (ex.InnerException ?? ex).Message);
			}
		}
		if (num > 0)
		{
			Log.LogWarning(num + " patches failed. Only those features are off, the rest works.");
		}
	}

	private void Update()
	{
		Loc.Poll();
		PetTeleport.Poll();
		ConfigWindow.HandleInput();
		BuildCamera.HandleInput();
		AllInOne.BuildTilt.HandleInput();
		AllInOne.PlantEverything.Poll();
		AllInOne.MapShare.Poll();
		AllInOne.AutoRepair.Poll();
		LootTweaksPickup.Apply();
		VeinMine.Poll();
		TreeFell.Poll();
		CropReplant.Poll();
		Movement.ApplySwim();
		Movement.ApplyLand();
		Movement.ApplyRegen();
		SlotLock.HandleInput();
		Restock.HandleInput();
		Restock.Poll();
		AllInOne.AutoDoors.Poll();
		AllInOne.PassThroughTamed.Poll();
		MapPins.Poll();
		AutoPins.Poll();
		DungeonPins.Poll();
		PortalMap.Poll();
		PortalPins.Poll();
		MistlandsPins.Poll();
		ChestSizes.Poll();
		MultiCraft.Apply();
		SnapPoints.HandleInput();
		TeleportHome.HandleInput();
		PlayerListWindow.HandleInput();
		QuickSlots.HandleInput();
		BlueprintTool.HandleInput();
		BlueprintTool.UpdatePaste();
		BlueprintTool.UpdatePreview();
		QuickStack.HandleInput();
		QuickStack.Poll();
		Recycle.HandleInput();
		TeleportMap.HandleInput();
		AlwaysRun.HandleInput();
		AllInOne.AutoEat.HandleInput();
		AllInOne.AutoEat.Poll();
		Durability.Enforce();
		SkillGain.Enforce();
		GuardianPower.Enforce();
		InventorySize.EnforceRows();
		InventorySize.EnforceStackSize();
		UpgradeSafety.Enforce();
		Durability.TopUp();
	}

	private void MigrateSections()
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>
		{
			{ "4. Craft From Containers", "4. Craft from Containers" },
			{ "11. Teleport To Player", "11. Teleport to Player" },
			{ "13. Equipment Rows", "13. Equipment Area" },
			{ "17. Forsaken Powers", "17. Forsaken Power" },
			{ "18. Blueprints", "18. Blueprint" },
			{ "22. Reforging", "24. Reforging" },
			{ "23. Shelter", "25. Shelter" },
			{ "24. Recycle", "26. Recycle" },
			{ "26. Map Teleport", "28. Map Teleport" },
			{ "27. Stamina", "29. Stamina" },
			{ "28. Always Run", "30. Always Run" },
			{ "29. Weapon Swap", "31. Weapon Swap" },
			{ "30. Pets", "32. Pets" },
			{ "25. Loot", "27. Loot" },
			{ "32. Map Markers", "23. Map" },
			{ "33. Weather", "35. Weather" },
			{ "31. Food", "33. Food" },
			{ "34. Production", "36. Production" },
			{ "35. Planting", "37. Planting" },
			{ "36. Map Sharing", "38. Map Sharing" },
			{ "37. Display", "39. Display" },
			{ "38. Fishing", "40. Fishing" },
			{ "39. Achievements", "41. Achievements" },
			{ "40. Sailing", "34. Sailing" },
			{ "41. Melee", "22. Melee" }
		};
		try
		{
			PropertyInfo propertyInfo = AccessTools.Property(typeof(ConfigFile), "OrphanedEntries");
			Dictionary<ConfigDefinition, string> dictionary2 = ((propertyInfo == null) ? null : (propertyInfo.GetValue(base.Config, null) as Dictionary<ConfigDefinition, string>));
			if (dictionary2 == null || dictionary2.Count == 0)
			{
				return;
			}
			int num = 0;
			foreach (ConfigDefinition item in new List<ConfigDefinition>(dictionary2.Keys))
			{
				if (dictionary.TryGetValue(item.Section, out var value))
				{
					ConfigDefinition key = new ConfigDefinition(value, item.Key);
					string text = dictionary2[item];
					dictionary2.Remove(item);
					if (base.Config.ContainsKey(key))
					{
						base.Config[key].SetSerializedValue(text);
					}
					else
					{
						dictionary2[key] = text;
					}
					num++;
				}
			}
			if (num != 0)
			{
				base.Config.Save();
				Log.LogInfo("Config sections renamed: moved " + num + " settings");
			}
		}
		catch (Exception ex)
		{
			Log.LogWarning("Config section migration skipped: " + ex.Message);
		}
	}

	private void MigrateStamina()
	{
		try
		{
			PropertyInfo propertyInfo = AccessTools.Property(typeof(ConfigFile), "OrphanedEntries");
			Dictionary<ConfigDefinition, string> dictionary = ((propertyInfo == null) ? null : (propertyInfo.GetValue(base.Config, null) as Dictionary<ConfigDefinition, string>));
			if (dictionary == null)
			{
				return;
			}
			ConfigDefinition key = new ConfigDefinition("29. Stamina", "InfiniteStamina");
			ConfigDefinition key2 = new ConfigDefinition("29. Stamina", "StaminaCostRate");
			if (dictionary.TryGetValue(key, out var value))
			{
				float result = 0f;
				if (dictionary.TryGetValue(key2, out var value2))
				{
					float.TryParse(value2, NumberStyles.Float, CultureInfo.InvariantCulture, out result);
				}
				bool flag = value != null && value.Trim().ToLowerInvariant() == "true";
				StaminaCost.Value = (flag ? Mathf.Clamp(result, 0f, 100f) : 100f);
				dictionary.Remove(key);
				dictionary.Remove(key2);
				base.Config.Save();
				Log.LogInfo("Stamina cost migrated: " + StaminaCost.Value);
			}
		}
		catch (Exception ex)
		{
			Log.LogWarning("Stamina migration skipped: " + ex.Message);
		}
	}

	private void OnGUI()
	{
		QuickSlots.Draw();
		UiScale.Begin();
		try
		{
			BlueprintTool.Draw();
			ConfigWindow.Draw();
			PlayerListWindow.Draw();
			Recycle.Draw();
			TeleportMap.Draw();
			PortalMap.Draw();
			DisplayTweaks.DrawClock();
		}
		finally
		{
			UiScale.End();
		}
	}

	private void OnDestroy()
	{
		PortalMap.Cancel(closeMap: true);
		if (_harmony != null)
		{
			_harmony.UnpatchSelf();
		}
	}
}
