using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne;

// Only the original standalone plugins are import sources. Resolve their names before
// binding, then use the destination's actual type, constraints and current storage key.
internal static class LegacyModuleConfig
{
	private sealed class Source(string name)
	{
		internal readonly string Name = name;
		internal readonly ConfigDefinition Marker = new("AllInOne.Migrations", name);
		internal readonly List<string> Skipped = new();
		internal int Imported, Kept;
	}

	private static readonly Dictionary<ConfigDefinition, (Source File, string Label, string Raw)> pending = new();
	private static readonly List<Source> files = new();
	private static IDictionary<ConfigDefinition, string> saved;
	private static readonly PropertyInfo Orphans = typeof(ConfigFile).GetProperty("OrphanedEntries",
		BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

	// These two sections contained only text overrides. Other sections still have
	// display options, so retire only the specific text key there.
	private static bool RetiredText(ConfigDefinition id) => id.Section switch
	{
		"Storage.Stack.Localization" or "Movement.Surfaces.Strings" => true,
		"Crafting.Containers.General" => id.Key == "PulledMessage",
		"Crafting.Reclaim.InventoryRecycle" => id.Key == "TrashedSlotTooltip",
		"Crafting.Encyclopedia" => id.Key == "TabName",
		"Movement.Surfaces.Hud" => id.Key == "StatusText",
		"Display.Interface.Info.Clock" => id.Key == "TimeFuzzyWords",
		"Display.Interface.Chat.InworldText" => id.Key == "PingText",
		_ => id.Key == "CustomEffectName" && ConfigSchema.InGroup(id.Section, "Inventory.Backpacks")
	};

	internal static void Begin(ConfigFile file)
	{
		files.Clear();
		pending.Clear();
		saved = Orphans?.GetValue(file) as IDictionary<ConfigDefinition, string>;
		if (saved == null)
		{
			AllInOnePlugin.Log.LogWarning(string.Format("Could not import settings for {0}. Keeping pack settings. {1}",
				Path.GetFileName(file.ConfigFilePath), "ConfigFile.OrphanedEntries"));
			return;
		}
		// BepInEx writes unbound keys back to disk.
		foreach (var id in new List<ConfigDefinition>(saved.Keys))
			if (RetiredText(id)) saved.Remove(id);

		const string ships = "Sailing - Ships";
		saved.Remove(Settings.Definition(ships, "ShowCrewHud"));
		saved.Remove(Settings.Definition(ships, "ShowTailwindBadge"));
		saved.Remove(new ConfigDefinition("Crafting.Containers.General", "IsDebug"));
		saved.Remove(new ConfigDefinition("Storage.Stack.Debugging", "ShowDebugLogs"));
		saved.Remove(new ConfigDefinition("Storage.Stack.Debugging", "DebugSeverity"));
		saved.Remove(new ConfigDefinition("Inventory.Slots.General", "LoggingEnabled"));
		saved.Remove(new ConfigDefinition("Inventory.Slots.General", "LoggingDebugEnabled"));
		saved.Remove(new ConfigDefinition("Inventory.Backpacks.LogOutputConfiguration", "LoggingEnabled"));
		saved.Remove(new ConfigDefinition("Inventory.Backpacks.LogOutputConfiguration", "LogLevel"));
		saved.Remove(new ConfigDefinition("Crafting.Reclaim.ZDebug", "DebugAlwaysDumpAnalysisContext"));
		saved.Remove(new ConfigDefinition("Crafting.Reclaim.ZDebug", "DebugAllowSpammyLogs"));
		saved.Remove(new ConfigDefinition("Crafting.Batch.Pins.Debug", "EnableDebugLogging"));
		saved.Remove(new ConfigDefinition("Building.Snapping.Global", "Verbosity"));
		saved.Remove(new ConfigDefinition("Building.Camera.General", "VerboseLogging"));
		saved.Remove(new ConfigDefinition("Building.Prefabs.General", "Verbosity"));
		saved.Remove(new ConfigDefinition("Skills.Debug", "LogSkillXPEvents"));
		saved.Remove(new ConfigDefinition("Skills.Debug", "LogCompatibility"));
		saved.Remove(new ConfigDefinition("Skills.ClientConfig", "EnableDebugMode"));
		saved.Remove(new ConfigDefinition("Combat.Bows.Other", "SetDebugLogLevel"));
		saved.Remove(new ConfigDefinition("Teleport.Transit.General", "EnableTeleportDiagnostics"));
		saved.Remove(new ConfigDefinition("Teleport.Transport.General", "EnableCreatureTeleportDiagnostics"));
		saved.Remove(new ConfigDefinition("Teleport.Transport.General", "LogSkippedAnimals"));
		saved.Remove(new ConfigDefinition("Teleport.Transport.General", "ProfileCreatureTransport"));
		saved.Remove(new ConfigDefinition("Teleport.Transport.Portal", "Diagnostics"));
		saved.Remove(new ConfigDefinition("Teleport.Transport.Carts", "Diagnostics"));
		saved.Remove(new ConfigDefinition("Teleport.Transport.Boats", "Diagnostics"));
		saved.Remove(new ConfigDefinition("Teleport.Transport.Boats", "LogDestination"));
		saved.Remove(new ConfigDefinition("Sailing.Upgrades.General", "LoggingEnabled"));
		saved.Remove(new ConfigDefinition("Farming.Planting.General", "EnableDebugMessages"));
		saved.Remove(new ConfigDefinition("World.Patches.Fixes.Performance", "PerformanceDiagnostics"));
		// Remove only retired tuning keys. BepInEx otherwise persists every
		// unbound value, including those that no longer appear in the menu.
		foreach (var key in new[]
		{
			"CreatureLevelLootControlCopyTheMapOnlyWhenItsLevelCirclesAreShown",
			"BaseGameDistanceCheckWithoutGarbage",
			"BaseGameFreeUnusedPathFindingTilesSoonerNearTheLinkLimit",
			"BaseGameThrottleStaticObjectGroundChecks", "BaseGameFloatingObjectsSentLessOften",
			"BaseGameCreatureWalkAndTurnSpeedsSentLessOften", "BaseGameWorldSaveWithoutTheFullCopy",
			"HearthBelowReuseDigPreviewFit", "ServerDevcommandsReusePermissionSectionName",
			"JotunnReuseGamepadButtonNames", "CreatureLevelLootControlMinimapLevelTextAFewTimesPerSecond",
			"CreatureLevelLootControlAskTheServerForTheTimeLessOften", "HearthBelowSkipIdleZoneSorting",
			"BaseGameReadTheTranslationTableOnce", "BaseGameBiomeMapOnAllCPUCores"
		}) saved.Remove(new ConfigDefinition("World.Patches.Fixes", key));
		foreach (var key in new[]
		{
			"StaticObjectGroundCheckInterval", "FloatingObjectSyncStepCm"
		}) saved.Remove(new ConfigDefinition("World.Patches.BaseGame", key));
		saved.Remove(new ConfigDefinition("World.Patches.CreatureLevelLootControl", "MinimapLevelRefreshSeconds"));
		foreach (var key in new[]
		{
			"AsyncTerrainCollisionBaking", "ParallelTerrainVertexColors", "ParallelWorldLoading",
			"ReuseVegetationSamples", "ReuseZDOReads", "ReuseActiveAreaBounds", "ReuseMistPositions",
			"IndexZoneOccupancy", "IndexLocationZones", "ReuseZDOFieldTable", "AdaptiveWorkCeiling",
			"FilterDistantAICandidates", "ObjectUnloadTimeBudget", "MergePathTileUpdates",
			"SelectCollisionHeight", "PruneSupportPairs", "ParallelTerrainSampling", "ParallelSaveSnapshot",
			"ReuseSceneSectors", "ReuseSpawnQueries", "GroupSupportCallbacks", "IndexObjectDB",
			"FixPortalDestinationSendDelay", "FixHourlyServerFreeze", "AssetUnloadMaxDelay",
			"ObjectUnloadFrameBudget", "QueuedTerrainRebuildBudget", "SceneCreationLimit",
			"SceneCreationBudget", "SpawnBurstDivisor", "GrassRebuildBudget", "DistantTerrainRebuildBudget",
			"ObjectUnloadSweepInterval", "ZoneGenerationFrameBudget", "ZoneGenerationCooldownTicks",
			"LocationSpawnBudget"
		}) saved.Remove(new ConfigDefinition("World.Patches.Fixes.Performance", key));
		foreach (var key in new[]
		{
			"DisplayWorkBudget", "LightFlickerDistance"
		}) saved.Remove(new ConfigDefinition("World.Patches.ClientConfig", key));
		saved.Remove(new ConfigDefinition("Network.General", "ReportPatchConflicts"));
		saved.Remove(new ConfigDefinition("Taming.General", "DebugOutput"));
		saved.Remove(new ConfigDefinition("Farming.Flora.General", "EnableDebugMessages"));
		saved.Remove(new ConfigDefinition("Display.Interface.General", "LoggingEnabled"));
		saved.Remove(new ConfigDefinition("Achievements.General", "EnableDebugMode"));

		var directory = Path.GetDirectoryName(file.ConfigFilePath);
		Read("Azumatt.HearthBelow", "HearthBelow");
		Read("local.valheim.drypits", "DryPits");
		Read("org.bepinex.plugins.network", "Network");
		// The performance plugin takes precedence for the shared pathfinding option.
		Read("valheimmods.ValPerfPatcher", "CommunityPatch");
		Read("MidnightsFX.ValheimCommunityPatch", "CommunityPatch");
		Read("ishid4.mods.betterarchery", "BetterArchery");
		Read("Azumatt.Hooked", "Hooked");
		Read("MidnightsFX.ImpactfulSkills", "ImpactfulSkills");
		Read("balrond.astafaraios.BalrondExtraSkills", "BalrondExtraSkills");
		Read("shudnal.LongshipUpgrades", "LongshipUpgrades");
		Read("vapok.mods.adventurebackpacks", "AdventureBackpacks");
		Read("shudnal.ExtraSlots", "ExtraSlots");
		Read("shudnal.MyLittleUI", "LittleUI");
		Read("com.maxsch.valheim.vnei", "Encyclopedia");
		Read("net.mtnewton.itemstacks", "ItemStacks");
		Read("aedenthorn.CraftFromContainers", "Containers");
		Read("blacks7ar.LazyVikings", "Automation");
		Read("muindor.DeathTweaks", "DeathTweaks");
		Read("dethkube.Valheim.FortifySkillsReborn", "FortifySkillsReborn");
		Read("com.skarif.fastswap", "FastSwap");
		Read("Azumatt.AAABuildMenu", "BuildMenu");
		Read("goldenrevolver.quick_stack_store", "Stack");
		Read("Azumatt.Recycle_N_Reclaim", "Reclaim");
		Read("meldurson.LetMeTameYou", "Tame");
		Read("Azumatt.AzuAreaRepair", "AreaRepair");
		Read("Azumatt.AzuAntiArthriticCrafting", "BatchCraft");
		Read("Azumatt.BuildCameraCHE", "Camera");
		Read("nex.SpeedyPaths", "Paths");
		Read("blacks7ar.WieldEquipmentWhileSwimming", "Swimming");
		Read("blacks7ar.VikingsDoSwim", "Diving");
		Read("MidnightsFX.AchievementEnabler", "Achievements");
		Read("advize.PlantEasily", "Planting");
		Read("advize.PlantEverything", "Flora");
		Read("Searica.Valheim.ExtraSnapPointsMadeEasy", "Snaps");
		Read("Searica.Valheim.TerrainTools", "Terrain");
		Read("com.Kadrio.RecipePinner", "BatchCraft - Pins");
		Read("com.maxsch.valheim.HammerTime", "HammerTime");
		Read("ZenDragon.ZenRedecorate", "Redecorate");
		Read("neobotics.valheim_mod.hudcompass", "HUDCompass");
		Read("Azumatt.PetPantry", "PetPantry");
		Read("odinplus.TeleportCreatures", "TeleportCreatures");
		Read("elg.QuickTeleport", "Transit");
		Read("com.fabenejr.vikingoarsmen", "Rowing");
		Read("com.dfg.shipsense", "ShipSense");
		Read("com.kalellmodding.BoatAnchor", "BoatAnchor");
		Read("Searica.Valheim.MoreVanillaBuildPrefabs", "MorePrefabs");
		Read("Azumatt.AzuAutoStore", "AutoStore");
		Read("ZenDragon.ZenDistributor", "Distributor");
		// A dedicated plugin's setting wins over a broader plugin's shared default.
		Read("cdev.equipmentslots", "EquipmentSlots");
		Read("charmingbeaver.valheim.storagemaster", "StorageMaster");
		Read("com.zellds.smartcraftstorage", "SmartCraftStorage");
		Read("leka2.unbound", "Unbound");
		ReadTameList(directory);

		// The old toggle only raised the base limit. Never turn on unlimited
		// carrying when importing an existing AllInOne or Unbound configuration.
		var oldWeight = Settings.Definition("3. Weight", "NoWeightLimit");
		var customWeight = Settings.Definition("3. Weight", "CustomCarryWeightEnabled");
		Seed<bool>("3. Weight", "NoWeightLimit", null, oldWeight);
		if (saved.TryGetValue(oldWeight, out var weight))
		{
			if (!saved.ContainsKey(customWeight)) saved[customWeight] = weight;
			saved.Remove(oldWeight);
		}

		// Only the ground collection pause still uses the old distance setting.
		var oldRange = Settings.Definition("Logistics", "Warehouse range");
		var pauseRange = Settings.Definition("Logistics", "Pause range");
		if (saved.TryGetValue(oldRange, out var meters))
		{
			if (!saved.ContainsKey(pauseRange)) saved[pauseRange] = meters;
			saved.Remove(oldRange);
		}

		// BepInEx persisted the old false default even when the player never opened F1.
		// Only reset complete, generated sections once. Keep partial user overrides.
		const string storage = "Logistics - Nearby Storage";
		var marker = new ConfigDefinition("AllInOne.Migrations", "NearbyStorageAutoShow");
		if (!saved.ContainsKey(marker))
		{
			var show = Settings.Definition(storage, "Auto show");
			if (saved.ContainsKey(Settings.Definition(storage, "Open key")) &&
				saved.ContainsKey(Settings.Definition(storage, "Unload key")) &&
				saved.TryGetValue(show, out var raw) && bool.TryParse(raw, out var active) && !active)
				saved.Remove(show);
			saved[marker] = "1";
		}

		// Adopt km/h once for generated ship settings. Preserve partial overrides and later choices.
		var speedMarker = new ConfigDefinition("AllInOne.Migrations", "ShipSpeedUnitKmh");
		if (!saved.ContainsKey(speedMarker))
		{
			var unit = Settings.Definition(ships, "SpeedUnit");
			if (saved.ContainsKey(Settings.Definition(ships, "ShipHud")) &&
				saved.ContainsKey(Settings.Definition(ships, "ShowSpeed")) &&
				saved.TryGetValue(unit, out var speedUnit) && speedUnit == "Knots")
				saved[unit] = "KilometersPerHour";
			saved[speedMarker] = "1";
		}

		// The old notification master and per-player toggle used to be ANDed.
		// Fold an explicit local opt-out into the remaining toggle once, before binding.
		const string notifications = "ImpactfulSkills - Notifications";
		const string master = "EnableUnlockMessages";
		var old = Settings.Definition(notifications, master);
		var current = Settings.Definition("ImpactfulSkills - Client config", "ShowUnlockMessages");
		bool keepCurrent = saved.ContainsKey(current) && !saved.ContainsKey(old);
		Seed<bool>(notifications, master, null, old);
		if (saved.TryGetValue(old, out var previous) && bool.TryParse(previous, out var enabled))
		{
			if (!enabled && !keepCurrent) saved[current] = "false";
			saved.Remove(old);
		}

		void Read(string id, string module)
		{
			var source = new Source(id + ".cfg");
			var path = Path.Combine(directory, source.Name);
			if (saved.ContainsKey(source.Marker) || !File.Exists(path)) return;
			try
			{
				var legacy = new ConfigFile(path, false) { SaveOnConfigSet = false };
				if (Orphans.GetValue(legacy) is not IDictionary<ConfigDefinition, string> entries || entries.Count == 0)
					throw new InvalidDataException();
				files.Add(source);
				foreach (var row in entries)
				{
					string label = $"[{row.Key.Section}] {row.Key.Key}";
					foreach (var (mapped, raw) in LegacyNames.Resolve(module, row.Key, entries))
					{
						if (mapped != null && RetiredText(Settings.Definition(mapped.Section, mapped.Key))) continue;
						if (mapped == null || pending.ContainsKey(mapped)) source.Skipped.Add(label);
						else pending.Add(mapped, (source, label, raw));
					}
				}
			}
			catch (Exception error) { Failed(source, error); }
		}
	}

	private static void ReadTameList(string directory)
	{
		var source = new Source("LetMeTameYou_*.yml");
		if (saved.ContainsKey(source.Marker) || HasValue("Tame - General", "Creature Overrides")) return;
		try
		{
			var rules = LegacyTameList.Read(directory);
			if (rules == null) return;
			var id = new ConfigDefinition("Tame - General", "Creature Overrides");
			pending.Add(id, (source, id.Key, TomlTypeConverter.ConvertToString(rules, typeof(string))));
			files.Add(source);
		}
		catch (Exception error) { Failed(source, error); }
	}

	private static void Failed(Source source, Exception error) =>
		AllInOnePlugin.Log.LogWarning(string.Format("Could not import settings for {0}. Keeping pack settings. {1}",
			source.Name, error.GetType().Name));

	internal static void Seed<T>(string section, string key, AcceptableValueBase range, ConfigDefinition target)
	{
		if (saved == null) return;
		if ((section, key) is ("0. Menu", "TopicFilter") or ("BuildMenu - Display", "Default Sort Mode") &&
			range is AcceptableValueList<string> list && saved.TryGetValue(target, out string choice))
			saved[target] = Loc.TranslateChoice(choice, list.AcceptableValues);
		if (pending.Count == 0) return;
		var id = new ConfigDefinition(section, key);
		if (!pending.TryGetValue(id, out var record)) return;
		pending.Remove(id);
		if (saved.ContainsKey(target))
		{
			record.File.Kept++;
			return;
		}
		try
		{
			string raw = record.Raw;
			if (typeof(T) == typeof(bool))
			{
				if (raw.Equals("On", StringComparison.OrdinalIgnoreCase)) raw = "true";
				if (raw.Equals("Off", StringComparison.OrdinalIgnoreCase)) raw = "false";
				if (!bool.TryParse(raw, out _)) throw new FormatException();
			}
			if (typeof(T).IsEnum && key is "LeaveOne" or "Leave One" && bool.TryParse(raw, out bool leave))
				raw = leave ? "On" : "Off";
			if (range is AcceptableValueList<string> choices && section == "BuildMenu - Display")
				raw = Loc.TranslateChoice(raw, choices.AcceptableValues);
			object value = TomlTypeConverter.ConvertToValue(raw, typeof(T));
			if (value == null || range != null && !range.IsValid(value) ||
				value is float f && !WorldRange.Finite(f) ||
				value is double d && !WorldRange.Finite(d) ||
				typeof(T).IsEnum && !typeof(T).IsDefined(typeof(FlagsAttribute), false) && !Enum.IsDefined(typeof(T), value) ||
				value is KeyboardShortcut shortcut && shortcut.MainKey == KeyCode.None &&
				raw.Length != 0 && !raw.Equals("None", StringComparison.OrdinalIgnoreCase))
				throw new FormatException();
			saved.Add(target, raw);
			record.File.Imported++;
		}
		catch (Exception) { record.File.Skipped.Add(record.Label); }
	}

	internal static bool HasValue(string section, string key)
	{
		var id = Settings.Definition(section, key);
		if (saved == null || !saved.TryGetValue(id, out var value)) return false;
		if (!string.IsNullOrWhiteSpace(value)) return true;
		saved.Remove(id); // An interrupted import is retried at startup.
		return false;
	}

	internal static void End()
	{
		foreach (var row in pending.Values) row.File.Skipped.Add(row.Label);
		foreach (var source in files)
		{
			// ConfigFile persists these unbound markers together with the bound values.
			// A user's later deletion/reset of an individual key must not trigger import.
			saved[source.Marker] = "1";
			AllInOnePlugin.Log.LogInfo(string.Format("Imported {1} settings from {0}, kept {2} existing settings and skipped {3} entries.", source.Name,
				source.Imported, source.Kept, source.Skipped.Count));
			if (source.Skipped.Count != 0)
				AllInOnePlugin.Log.LogWarning(string.Format("Some entries in {0} were unrecognized, conflicted or invalid. Check the original file. {1}", source.Name, string.Join(", ", source.Skipped)));
		}
		files.Clear();
		pending.Clear();
		saved = null;
	}
}
