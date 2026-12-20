using Common;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using EpicLoot.Abilities;
using EpicLoot.Adventure;
using EpicLoot.Adventure.Feature;
using EpicLoot.Biomes;
using EpicLoot.Crafting;
using EpicLoot.CraftingV2;
using EpicLoot.GatedItemType;
using EpicLoot.LegendarySystem;
using EpicLoot.Magic;
using EpicLoot.MagicItemEffects.Shards;
using EpicLoot.ShardStones;
using EpicLoot.Transformation;
using EpicLoot_UnityLib;
using GUIFramework;
using HarmonyLib;
using Jotunn.Managers;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace EpicLoot;

public static class TerminalManager
{
	[HarmonyPatch(typeof(Terminal), "tabCycle")]
	private static class Terminal_TabCycle_Patch
	{
		private static void Prefix(Terminal __instance, bool usePrefix, ref string word, ref List<string> options)
		{
			if (!usePrefix && TryGetCaretArgument(__instance, out var word2, out var options2))
			{
				word = word2;
				options = options2;
			}
		}
	}

	[HarmonyPatch(typeof(Terminal), "updateSearch")]
	private static class Terminal_UpdateSearch_Patch
	{
		private static void Prefix(Terminal __instance, bool usePrefix, ref string word, ref List<string> options)
		{
			if (!usePrefix && TryGetCaretArgument(__instance, out var word2, out var options2))
			{
				word = word2;
				options = options2;
			}
		}
	}

	[HarmonyPatch(typeof(Terminal), "InitTerminal")]
	public static class Register_Commands
	{
		public static void Postfix()
		{
			new Command("magicitem", "spawn magic item: [rarity] [item] [amount] [effect count]", SpawnMagicItem, GetSpawnMagicItemOptions, false, "mi");
			new Command("magicitemwitheffect", "spawn magic item with effects: [effect|effect,effect,...] [item]", SpawnMagicItemWithEffect, GetSpawnMagicItemWithEffectOptions, false, "mieffect");
			new Command("magicunique", "spawn a unique or set piece: [uniqueID] [item|random] [rarity|random]", SpawnSetItem, GetSetItemOptions, false, "magicsetitem", "miunique");
			new Command("magicitemset", "spawn every piece of a set: [setID] [rarity|random]", SpawnMagicItemSet, GetMagicItemSetOptions, false, "miset");
			new Command("checkstackquality", "show list of items that have a max stack size over 1 and max quality over 1", CheckStackQuality, null, false);
			new Command("magicmats", "spawn all magic materials with half stack", SpawnMagicCraftingMaterials, null, false);
			new Command("magicshards", "spawn all shardstones: [rarity] (random valid rarity per shard if omitted)", SpawnMagicShards, GetMagicShardOptions, false);
			new Command("runestone", "spawn etched runestones: <rarity> <effect> <value> [amount: 1-100]", SpawnRunestone, GetRunestoneOptions, false);
			new Command("alwaysdrop", "toggle always drop", ToggleAlwaysDrop, null, false);
			new Command("cheatgating", "toggle cheat gating", ToggleCheatGating, null, false);
			new Command("cheatsockets", "forces the provided number of sockets to always roll onto drops", CheatSockets, null, false);
			new Command("cheateffectrarity", "force rare effects to roll: [0-3] [all|first] (0 = off)", CheatEffectRarity, GetCheatEffectRarityOptions, false, "cheatrarity");
			new Command("settint", "preview an armor tint on yourself: <#rrggbb> [strength] [value] | shift <hue> <sat> <value> | demo [seconds] | off", SetTint, GetSetTintOptions, false);
			new Command("testtreasuremap", "spawns treasure chests and adds to adventure map", TestTreasureMap, null, false, "testtm");
			new Command("resettreasuremap", "removes all active treasure maps", ResetTreasureMap, null, false, "resettm");
			new Command("debugtreasuremap", "toggle treasure map debug mode", DebugTreasureMap, null, false, "debugtm");
			new Command("resetbounties", "removes active bounties", ResetBounties, null, false);
			new Command("testbountynames", "print randomly generated bounty names: [amount]", TestBountyNames, null, false);
			new Command("resetadventure", "clear player adventure data", ResetAdventure, null, false);
			new Command("adventureindex", "print or rebuild the world biome index: [biome|rebuild]", AdventureIndexInfo, null, false);
			new Command("bounties", "print available bounties: [interval]", PrintAvailableBounties, null, false);
			new Command("biomes", "print biome progression order, boss keys and status", PrintBiomes, null, false);
			new Command("knowbiome", "mark a biome as discovered by the local player: [biome]", KnowBiome, GetKnowBiomeOptions, false);
			new Command("biomekills", "gradual unlock kill counts: [set <biome> <kills> | roll <item|type> [count]]", BiomeKills, GetBiomeKillsOptions, false);
			new Command("playerbounties", "print player available bounties", PrintPlayerAvailableBounties, null, false);
			new Command("gotomerchant", "teleport to merchant: [merchant]", GoToMerchant, GetGoToOptions, false, "gotom");
			new Command("globalkeys", "print active global keys", PrintGlobalKeys, null, false);
			new Command("lootres", "print loot resolution: [creature] [level] [itemIndex]", PrintLootResolution, GetLootResolutionOptions, false);
			new Command("lootpreview", "print what a creature's or chest's loot tables roll per level after star scaling: [object] [maxLevel]", PrintLootPreview, GetLootPreviewOptions, false);
			new Command("creaturesort", "give creatures without a loot table one from itemsorter.json's rules: [dry|all] (dry/all preview only)", RunCreatureSort, GetCreatureSortOptions, false);
			new Command("resetcooldowns", "reset ability cooldowns", ResetAbilityCooldowns, null, false);
			new Command("hexen", "become a Hexen (JotunWitch): [off|scale] (toggle at 0.6 if omitted)", Hexen, GetHexenOptions, false);
			new Command("debugluck", "print players luck factor in console", DebugLuck, null, false);
			new Command("tooltipdebug", "write inventory item tooltips to disk: [details]", DebugTooltip, null, false);
			new Command("tooltipdebugvanilla", "write inventory item tooltips to disk, without magic effects: [details]", DebugVanillaTooltip, null, false);
			new Command("lucktest", "rolls an example loot table with the sepcified luck eg: lucktest Greydwarf 1.0", TestLuck, GetTestLuckOptions, false);
			new Command("fishlucktest", "samples the lucky fishing treasure roll: [effectValue] [samples]", TestFishingLuck, null, false);
			new Command("printconfig", "prints out the Epic Loot current configuration of the specified type", PrintConfig, GetPrintConfigOptions, false);
			new Command("magicapi", "exercise the public API: version | query | providers | events | roll [rarity] | create | tooltip | tooltipoverride | tooltipedit", ApiDiagnostics, GetApiDiagnosticsOptions, false);
			new Command("el-help", "print available epic loot commands", Help, null, true);
		}
	}

	private static Action<ItemDrop.ItemData, string> _apiChangeLogger;

	private static Action<ItemDrop.ItemData> _apiLootLogger;

	private const string ApiDebugId = "epicloot.debug";

	private static readonly List<string> ApiSubcommands = new List<string>(11)
	{
		"version", "query", "providers", "events", "roll", "create", "table", "noloot", "tooltip", "tooltipoverride",
		"tooltipedit"
	};

	private static readonly List<string> ApiTableOptions = new List<string>(9) { "level=", "luck=", "rolls=", "bonus", "drop", "noitems", "noshards", "nounidentified", "nomaterials" };

	private static readonly Dictionary<string, Func<Character, bool>> ApiNoLootFilters = new Dictionary<string, Func<Character, bool>>();

	private static readonly Dictionary<string, string> merchants = new Dictionary<string, string>
	{
		["haldor"] = "Vendor_BlackForest",
		["witch"] = "BogWitch_Camp",
		["hildir"] = "Hildir_camp"
	};

	private static readonly List<string> ConfigNames = new List<string>(15)
	{
		"loottable", "abilities", "adventuredata", "biomedata", "enchantcosts", "enchantingupgrades", "iteminfo", "itemnames", "itemsorter", "legendaries",
		"magiceffects", "materialconversion", "recipes", "shardstones", "shardstoneconversions"
	};

	private static readonly ArmorTintInfo[] DemoTints = new ArmorTintInfo[15]
	{
		new ArmorTintInfo
		{
			Color = "#3FA34D"
		},
		new ArmorTintInfo
		{
			Color = "#2E7D32",
			Value = -0.1f
		},
		new ArmorTintInfo
		{
			Color = "#9CCC65",
			Strength = 0.7f
		},
		new ArmorTintInfo
		{
			Color = "#4FC3F7"
		},
		new ArmorTintInfo
		{
			Color = "#1E5BB8"
		},
		new ArmorTintInfo
		{
			Color = "#E6F4FF",
			Strength = 0.5f,
			Value = 0.1f
		},
		new ArmorTintInfo
		{
			Color = "#FF7A2A"
		},
		new ArmorTintInfo
		{
			Color = "#C62828"
		},
		new ArmorTintInfo
		{
			Color = "#B388FF"
		},
		new ArmorTintInfo
		{
			Color = "#6A1B9A"
		},
		new ArmorTintInfo
		{
			Color = "#00E5FF"
		},
		new ArmorTintInfo
		{
			Color = "#FFD54F"
		},
		new ArmorTintInfo
		{
			Color = "#B8860B",
			Strength = 0.8f
		},
		new ArmorTintInfo
		{
			Color = "#9E9E9E",
			Value = -0.15f
		},
		new ArmorTintInfo
		{
			Color = "#4A2C5A",
			Value = -0.1f
		}
	};

	private static Coroutine _tintDemo;

	private const int FISH_LUCK_COL_1 = 200;

	private const int FISH_LUCK_COL_2 = 300;

	private const int FISH_LUCK_COL_3 = 420;

	private const int LUCK_TEST_COL_1 = 140;

	private const int LUCK_TEST_COL_2 = 230;

	private const int LUCK_TEST_COL_3 = 320;

	private const int LUCK_TEST_COL_4 = 410;

	private const int LUCK_TEST_COL_5 = 500;

	private const int LUCK_TEST_COL_6 = 590;

	internal static readonly Dictionary<string, Command> _commands = new Dictionary<string, Command>();

	private const string HEX_SoftBlue = "#60A5FA";

	private const string HEX_Green = "#34D399";

	private const string HEX_Amber = "#FBBF24";

	private const string HEX_Red = "#F87171";

	private const float ITEM_NAME_REFRESH_INTERVAL = 60f;

	private const float CREATURE_NAME_REFRESH_INTERVAL = 600f;

	private static readonly List<string> _tempAllItemNames = new List<string>();

	private static float lastAllItemNameTime;

	private static readonly List<string> _tempAllCreatureNames = new List<string>();

	private static float lastCreatureNameTime;

	private static void ResetAbilityCooldowns(Terminal.ConsoleEventArgs args)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null)
		{
			if (localPlayer.TryGetComponent<AbilityController>(out var component))
			{
				foreach (Ability currentAbility in component.CurrentAbilities)
				{
					currentAbility.ResetCooldown();
				}
				args.Context.PrintInfo("> Abilities reset");
			}
			else
			{
				args.Context.PrintWarning("> Local player ability controller is not available");
			}
		}
		else
		{
			args.Context.PrintWarning("> Local player is not available");
		}
	}

	private static void TestTreasureMap(Terminal.ConsoleEventArgs args)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null))
		{
			int count = args.TryParameterInt(1);
			Heightmap.Biome biome = BiomeDataManager.Resolve(args.GetString(2));
			AdventureDataManager.CheatNumberOfBounties = args.TryParameterInt(3, -1);
			AdventureSaveData adventureSaveData = localPlayer.GetAdventureSaveData();
			localPlayer.StartCoroutine(TestTreasureMapCoroutine(adventureSaveData, biome, localPlayer, count));
		}
	}

	private static IEnumerator TestTreasureMapCoroutine(AdventureSaveData saveData, Heightmap.Biome biome, Player player, int count)
	{
		Heightmap.Biome[] biomes = (from x in AdventureDataManager.Config.TreasureMap.BiomeInfo
			where x.Cost > 0
			select x.GetBiome() into x
			where x != Heightmap.Biome.None
			select x).Distinct().ToArray();
		if (biome == Heightmap.Biome.None && biomes.Length == 0)
		{
			Console.instance.PrintInfo("> No treasure map biomes are configured");
			yield break;
		}
		saveData.DebugMode = true;
		int startInterval = ((saveData.TreasureMaps.Count == 0) ? (-1) : (saveData.TreasureMaps.Min((TreasureMapChestInfo x) => x.Interval) - 1));
		int i = 0;
		while (i < count)
		{
			saveData.IntervalOverride = startInterval - (i + 1);
			Heightmap.Biome biome2 = ((biome == Heightmap.Biome.None) ? biomes[UnityEngine.Random.Range(0, biomes.Length)] : biome);
			yield return AdventureDataManager.TreasureMaps.SpawnTreasureChest(biome2, player, 0, OnTreasureChestSpawnComplete);
			int num = i + 1;
			i = num;
		}
		saveData.DebugMode = false;
		AdventureDataManager.CheatNumberOfBounties = -1;
	}

	private static void OnTreasureChestSpawnComplete(int price, bool success, Vector3 spawnPoint)
	{
		string text = "> Failed to spawn treasure map chest";
		if (success)
		{
			text = $"> Spawning Treasure Map Chest at <{spawnPoint.x:0.#}, {spawnPoint.z:0.#}> (height:{spawnPoint.y:0.#})";
		}
		Console.instance.PrintInfo(text);
		EpicLoot.LogWarning(text);
	}

	private static void ResetTreasureMap(Terminal.ConsoleEventArgs args)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null))
		{
			AdventureSaveData adventureSaveData = localPlayer.GetAdventureSaveData();
			adventureSaveData.TreasureMaps.Clear();
			adventureSaveData.NumberOfTreasureMapsOrBountiesStarted = 0;
			ResetMinimap();
			args.Context.PrintInfo("> Treasure Maps removed");
		}
	}

	private static void ResetMinimap()
	{
		MinimapController.AddPinJobToQueue(new PinJob
		{
			Task = MinimapPinQueueTask.RefreshAll
		});
	}

	private static void DebugTreasureMap(Terminal.ConsoleEventArgs args)
	{
		MinimapController.DebugMode = !MinimapController.DebugMode;
		args.Context.PrintInfo($"> Treasure Map Debug Mode: {MinimapController.DebugMode}");
	}

	private static void ResetBounties(Terminal.ConsoleEventArgs args)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null))
		{
			localPlayer.GetAdventureSaveData().Bounties.Clear();
			ResetMinimap();
			args.Context.PrintInfo("> Bounties removed");
		}
	}

	private static void TestBountyNames(Terminal.ConsoleEventArgs args)
	{
		System.Random random = new System.Random();
		int num = args.TryParameterInt(1, 10);
		for (int i = 0; i < num; i++)
		{
			string msg = BountiesAdventureFeature.GenerateTargetName(random);
			args.Context.PrintInfo(msg);
		}
	}

	private static void ResetAdventure(Terminal.ConsoleEventArgs args)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null))
		{
			localPlayer.GetComponent<AdventureComponent>().SaveData = new AdventureSaveDataList();
			ResetMinimap();
			args.Context.PrintInfo("> Cleared adventure data");
		}
	}

	private static void AdventureIndexInfo(Terminal.ConsoleEventArgs args)
	{
		if (args.Length > 1 && args[1].Equals("rebuild", StringComparison.OrdinalIgnoreCase))
		{
			WorldBiomeIndex.Reset();
			WorldBiomeIndex.EnsureBuilt();
			args.Context.PrintInfo("> Rebuilding world biome index...");
			return;
		}
		WorldBiomeIndex.EnsureBuilt();
		string text = ((args.Length > 1) ? args[1] : string.Empty);
		Heightmap.Biome filterBiome = Heightmap.Biome.None;
		if (!string.IsNullOrEmpty(text) && !BiomeDataManager.TryResolve(text, out filterBiome))
		{
			args.Context.PrintInfo("> Unknown biome '" + text + "'");
			return;
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("World extent: " + WorldExtent.Describe());
		stringBuilder.AppendLine("Biome index: " + WorldBiomeIndex.Describe());
		if (WorldBiomeIndex.State != BiomeIndexState.Ready)
		{
			stringBuilder.AppendLine("(index not ready; run again in a moment)");
			args.Context.PrintInfo(stringBuilder.ToString());
			return;
		}
		foreach (Heightmap.Biome item in from x in WorldBiomeIndex.IndexedBiomes
			where filterBiome == Heightmap.Biome.None || x == filterBiome
			orderby (!BiomeDataManager.IsKnown(x)) ? int.MaxValue : BiomeDataManager.GetOrder(x), BiomeDataManager.GetName(x)
			select x)
		{
			BountyLocationEarlyCache.GetRadiusBand(item, out var min, out var max);
			int num = WorldBiomeIndex.CountCellsInBand(item, min, max);
			string text2 = ((num == 0) ? "  <-- NOTHING IN BAND" : string.Empty);
			string text3 = (BiomeDataManager.IsKnown(item) ? string.Empty : " [not in biomedata.json]");
			string text4 = (WorldBiomeIndex.IsOpenWater(item) ? " [open water]" : string.Empty);
			stringBuilder.AppendLine(BiomeDataManager.GetName(item) + text3 + text4 + ": " + $"{WorldBiomeIndex.CountCells(item)} cells, " + $"{num} in band {min:0}-{max:0}m{text2}");
			if (!string.IsNullOrEmpty(text))
			{
				stringBuilder.AppendLine("    " + WorldBiomeIndex.DescribeRejections(item, min, max));
			}
		}
		args.Context.PrintInfo(stringBuilder.ToString());
	}

	private static void PrintAvailableBounties(Terminal.ConsoleEventArgs args)
	{
		int num = args.TryParameterInt(1, AdventureDataManager.Bounties.GetCurrentInterval());
		List<BountiesAdventureFeature.BountyFilterNote> list = new List<BountiesAdventureFeature.BountyFilterNote>();
		List<BountyInfo> availableBounties = AdventureDataManager.Bounties.GetAvailableBounties(num, removeAcceptedBounties: false, list);
		if (availableBounties.Count <= 0)
		{
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.AppendLine($"Bounties for Interval {num}: (None)");
			int valueOrDefault = (AdventureDataManager.Config?.Bounties?.Targets?.Count).GetValueOrDefault();
			stringBuilder.AppendLine($"{valueOrDefault} target(s) configured, {list.Count} filtered out:");
			foreach (var item in from x in list
				group x by new
				{
					Reason = x.Reason,
					Biome = ((x.Biome == Heightmap.Biome.None) ? x.ConfiguredBiome : BiomeDataManager.GetName(x.Biome))
				} into g
				orderby g.Key.Biome
				select g)
			{
				stringBuilder.AppendLine($"  {item.Key.Biome,-14} {item.Count(),3} target(s) - {item.Key.Reason}" + "   [" + string.Join(", ", from x in item.Take(4)
					select x.TargetID) + ((item.Count() > 4) ? ", ..." : "") + "]");
			}
			if (valueOrDefault > 0 && list.Count == 0)
			{
				stringBuilder.AppendLine("  nothing was filtered - the roll itself produced no bounties.");
			}
			HashSet<Heightmap.Biome> configuredBiomes = (AdventureDataManager.Config?.Bounties?.Targets ?? new List<BountyTargetConfig>()).Select((BountyTargetConfig x) => x.GetBiome()).ToHashSet();
			List<string> list2 = (from d in BiomeDataManager.BiomesInOrder
				where !configuredBiomes.Contains(d.Biome)
				select d.Name).ToList();
			if (list2.Count > 0)
			{
				stringBuilder.AppendLine("Biomes with no bounty targets configured at all: " + string.Join(", ", list2));
			}
			stringBuilder.AppendLine("Run 'biomes' to see which biomes the player has actually discovered.");
			args.Context.PrintInfo(stringBuilder.ToString());
		}
		else
		{
			StringBuilder stringBuilder2 = new StringBuilder();
			stringBuilder2.AppendLine($"Bounties for Interval {num}:");
			for (int num2 = 0; num2 < availableBounties.Count; num2++)
			{
				BountyInfo bountyInfo = availableBounties[num2];
				stringBuilder2.AppendLine($"{num2} - {bountyInfo.Interval}, {bountyInfo.Biome}, " + $"{bountyInfo.TargetName}, ID={bountyInfo.ID}, state={bountyInfo.State}");
			}
			args.Context.PrintInfo(stringBuilder2.ToString());
		}
	}

	private static void PrintPlayerAvailableBounties(Terminal.ConsoleEventArgs args)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return;
		}
		List<BountyInfo> bounties = localPlayer.GetAdventureSaveData().Bounties;
		if (bounties.Count <= 0)
		{
			args.Context.PrintInfo("Player Bounties:: (None)");
			return;
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("Player Bounties:");
		for (int i = 0; i < bounties.Count; i++)
		{
			BountyInfo bountyInfo = bounties[i];
			stringBuilder.AppendLine($"{i} - {bountyInfo.Interval}, {bountyInfo.Biome}, " + $"{bountyInfo.TargetName}, ID={bountyInfo.ID}, state={bountyInfo.State}");
		}
		args.Context.PrintInfo(stringBuilder.ToString());
	}

	private static List<string> GetApiDiagnosticsOptions(string[] args)
	{
		int num = args.Length;
		if (num < 4)
		{
			switch (num)
			{
			case 2:
				return ApiSubcommands;
			case 3:
				if (args[1] == "table" || args[1] == "noloot")
				{
					return LootRoller.LootTables.Keys.OrderBy((string x) => x).ToList();
				}
				if (args[1] == "tooltipoverride" || args[1] == "tooltipedit")
				{
					return new List<string>(2) { "on", "off" };
				}
				if (args[1] == "create")
				{
					string item = "rune";
					List<string> validMagicItemNames = GetValidMagicItemNames();
					List<string> list = new List<string>(1 + validMagicItemNames.Count);
					list.Add(item);
					list.AddRange(validMagicItemNames);
					return list;
				}
				break;
			}
		}
		else
		{
			if (args[1] == "table")
			{
				return ApiTableOptions;
			}
			if (num == 4)
			{
				if (args[1] == "create")
				{
					return (from x in Enumerable.Range(0, Rarities.Count)
						select x.ToString()).ToList();
				}
			}
			else if (args[1] == "create")
			{
				List<string> list2 = new List<string>();
				list2.AddRange(MagicItemEffectDefinitions.AllDefinitions.Keys);
				list2.AddRange(UniqueLegendaryHelper.AllSets.Keys.Select((string x) => "set=" + x));
				list2.AddRange(UniqueLegendaryHelper.AllUniques.Keys.Select((string x) => "unique=" + x));
				return list2;
			}
		}
		return new List<string>();
	}

	private static void ApiDiagnostics(Terminal.ConsoleEventArgs args)
	{
		switch ((args.Length >= 2) ? args[1].ToLowerInvariant() : "help")
		{
		case "version":
			ApiPrintVersion();
			return;
		case "query":
			ApiPrintQuery();
			return;
		case "providers":
			ApiPrintProviders();
			return;
		case "events":
			ApiToggleEventLogging();
			return;
		case "roll":
			ApiRollOnHeldItem(args);
			return;
		case "create":
			ApiCreateItem(args);
			return;
		case "table":
			ApiRollLootTable(args);
			return;
		case "noloot":
			ApiToggleCreatureLoot(args);
			return;
		case "tooltip":
			ApiPrintTooltipData(args);
			return;
		case "tooltipoverride":
			ApiSetTooltipOverride(args);
			return;
		case "tooltipedit":
			ApiToggleTooltipEditor(args);
			return;
		}
		Console.instance.Print("> magicapi version   - api version, plugin version, endpoint count");
		Console.instance.Print("> magicapi query     - run every read-only endpoint against the held item");
		Console.instance.Print("> magicapi providers - list registered inventory/equipment/sacrifice providers");
		Console.instance.Print("> magicapi events    - toggle a logging listener for change and loot events");
		Console.instance.Print("> magicapi roll <rarity> - TryMakeMagicItem on the held item");
		Console.instance.Print("> magicapi create <prefab|rune> <rarity> [Effect[=value] ...] [set=<SetID>] [unique=<LegendaryID>] - CreateMagicItem into your inventory");
		Console.instance.Print("> magicapi table <table> [level=N] [luck=F] [rolls=N] [bonus] [drop] [noitems] [noshards] [nounidentified] [nomaterials] - RollLootTable (or DropLootTable), results to the log");
		Console.instance.Print("> magicapi noloot [prefab] - toggle Epic Loot drops for the nearest creature, or a filter for a prefab");
		Console.instance.Print("> magicapi tooltip [details] - write the held item's tooltip data, and its text without Epic Loot, to the log");
		Console.instance.Print("> magicapi tooltipoverride on|off - claim the item tooltip as a test plugin");
		Console.instance.Print("> magicapi tooltipedit on|off - a test tooltip editor (adds a line, drops the first effect)");
	}

	private static void ApiPrintVersion()
	{
		Console.instance.Print($"> API version: {API.GetApiVersion()}");
		Console.instance.Print("> Plugin version: " + API.GetPluginVersion() + " (" + API.GetPluginId() + ")");
		Console.instance.Print($"> Endpoints: {API.GetEndpointNames().Count}");
		Console.instance.Print($"> Rarities: {API.GetRarityCount()}");
		for (int i = 0; i < API.GetRarityCount(); i++)
		{
			Console.instance.Print($">   [{i}] {API.GetRarityDisplayNameByIndex(i)} {API.GetRarityColorByIndex(i)}");
		}
	}

	private static ItemDrop.ItemData ApiGetHeldItem()
	{
		ItemDrop.ItemData itemData = Player.m_localPlayer?.GetInventory()?.GetEquippedItems()?.FirstOrDefault();
		if (itemData == null)
		{
			Console.instance.Print("> Equip an item first.");
		}
		return itemData;
	}

	private static void ApiPrintQuery()
	{
		ItemDrop.ItemData itemData = ApiGetHeldItem();
		if (itemData != null)
		{
			Console.instance.Print("> " + itemData.m_shared.m_name);
			Console.instance.Print($">   IsMagicItem            {API.IsMagicItem(itemData)}");
			int rarity = -1;
			bool flag = API.TryGetRarity(itemData, ref rarity);
			Console.instance.Print(string.Format(">   TryGetRarity           {0} ({1})", flag, flag ? rarity.ToString() : "n/a"));
			Console.instance.Print(">   GetItemRarityColor     " + API.GetItemRarityColor(itemData));
			Console.instance.Print($">   IsEpicLootItem         {API.IsEpicLootItem(itemData)}");
			Console.instance.Print($">   IsShardStone           {API.IsShardStone(itemData)}");
			Console.instance.Print($">   IsRunestone            {API.IsRunestone(itemData)}");
			Console.instance.Print($">   IsMagicCraftingMaterial{API.IsMagicCraftingMaterial(itemData)}");
			Console.instance.Print($">   IsUnidentified         {API.IsUnidentified(itemData)}");
			Console.instance.Print($">   CanBeMagicItem         {API.CanBeMagicItem(itemData)}");
			Console.instance.Print($">   Effect types known     {API.GetAllMagicEffectTypes().Count}");
			Console.instance.Print(">   EnchantCosts(Magic)    " + API.GetEnchantCostsJson(itemData, 0));
			Console.instance.Print(">   SacrificeProducts      " + API.GetSacrificeProductsJson(itemData));
			Console.instance.Print(">   MagicItemJson          " + (API.GetMagicItemJson(itemData) ?? "<none>"));
		}
	}

	private static void ApiPrintProviders()
	{
		foreach (KeyValuePair<string, List<string>> registeredProvider in API.GetRegisteredProviders())
		{
			string text = ((registeredProvider.Value.Count == 0) ? "<none>" : string.Join(", ", registeredProvider.Value));
			Console.instance.Print("> " + registeredProvider.Key + ": " + text);
		}
	}

	private static void ApiToggleEventLogging()
	{
		if (_apiChangeLogger != null)
		{
			API.RemoveMagicItemChangedListener(_apiChangeLogger);
			API.RemoveLootGeneratedListener(_apiLootLogger);
			_apiChangeLogger = null;
			_apiLootLogger = null;
			Console.instance.Print("> API event logging OFF");
			return;
		}
		_apiChangeLogger = (ItemDrop.ItemData item, string reason) =>
		{
			EpicLoot.LogForce("[magicapi] MagicItemChanged: " + item?.m_shared?.m_name + " reason=" + reason);
		};
		_apiLootLogger = (ItemDrop.ItemData item) =>
		{
			EpicLoot.LogForce("[magicapi] LootGenerated: " + item?.m_shared?.m_name);
		};
		API.AddMagicItemChangedListener(_apiChangeLogger);
		API.AddLootGeneratedListener(_apiLootLogger);
		Console.instance.Print("> API event logging ON (writes to the BepInEx log)");
	}

	private static void ApiPrintTooltipData(Terminal.ConsoleEventArgs args)
	{
		ItemDrop.ItemData itemData = ApiGetHeldItem();
		if (itemData != null)
		{
			bool includeDetails = args.Length >= 3 && args[2].Equals("details", StringComparison.OrdinalIgnoreCase);
			string itemTooltipData = API.GetItemTooltipData(itemData, 0, includeDetails, localize: true);
			EpicLoot.LogForce("[magicapi] GetItemTooltipData(" + itemData.m_shared.m_name + "): " + itemTooltipData);
			EpicLoot.LogForce("[magicapi] GetItemTooltipWithoutEpicLoot(" + itemData.m_shared.m_name + "): " + API.GetItemTooltipWithoutEpicLoot(itemData, 0, crafting: false, -1f, -1));
			Console.instance.Print("> " + itemData.m_shared.m_name + ": tooltip data and the text without Epic Loot written to the BepInEx log");
		}
	}

	private static void ApiSetTooltipOverride(Terminal.ConsoleEventArgs args)
	{
		bool flag = args.Length < 3 || !args[2].Equals("off", StringComparison.OrdinalIgnoreCase);
		API.SetTooltipOverride("epicloot.debug", flag);
		Console.instance.Print(string.Format("> Tooltip override as '{0}': {1} (overridden: {2})", "epicloot.debug", flag ? "ON" : "OFF", API.IsTooltipOverridden()));
	}

	private static void ApiToggleTooltipEditor(Terminal.ConsoleEventArgs args)
	{
		if (args.Length >= 3 && args[2].Equals("off", StringComparison.OrdinalIgnoreCase))
		{
			Console.instance.Print(string.Format("> Test tooltip editor removed: {0}", API.RemoveTooltipEditor("epicloot.debug")));
			return;
		}
		bool flag = API.AddTooltipEditor("epicloot.debug", (ItemDrop.ItemData _, string json) =>
		{
			JObject jObject = JObject.Parse(json);
			JArray obj = jObject["Effects"] as JArray;
			if (obj != null)
			{
				obj.FirstOrDefault()?.Remove();
			}
			JArray jArray = (jObject["Extra"] as JArray) ?? new JArray();
			jArray.Add(new JObject
			{
				["Anchor"] = "End",
				["Text"] = "<color=#7fff7f>magicapi tooltip editor</color>"
			});
			jObject["Extra"] = jArray;
			return jObject.ToString();
		});
		Console.instance.Print($"> Test tooltip editor added: {flag}");
	}

	private static void ApiRollOnHeldItem(Terminal.ConsoleEventArgs args)
	{
		ItemDrop.ItemData itemData = ApiGetHeldItem();
		if (itemData != null)
		{
			int num = ((args.Length >= 3 && int.TryParse(args[2], out var result)) ? result : 0);
			bool flag = API.TryMakeMagicItem(itemData, num, 0f, null);
			Console.instance.Print($"> TryMakeMagicItem({itemData.m_shared.m_name}, rarity {num}) = {flag}");
			if (flag)
			{
				Console.instance.Print("> " + API.GetMagicItemJson(itemData));
			}
		}
	}

	private static void ApiCreateItem(Terminal.ConsoleEventArgs args)
	{
		if (args.Length < 4)
		{
			Console.instance.Print("> Usage: magicapi create <prefab|rune> <rarity> [Effect[=value] ...] [set=<SetID>] [unique=<LegendaryID>]");
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			Console.instance.Print("> Enter a world with a player first.");
			return;
		}
		bool flag = args[2].Equals("rune", StringComparison.OrdinalIgnoreCase);
		MagicItemRequest magicItemRequest = new MagicItemRequest
		{
			Prefab = (flag ? null : args[2]),
			Runestone = flag,
			Rarity = (int.TryParse(args[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? result : (-1)),
			Effects = new List<RequestedEffect>()
		};
		for (int i = 4; i < args.Length; i++)
		{
			string[] array = args[i].Split(new char[1] { '=' }, 2);
			string text = ((array.Length > 1) ? array[1] : null);
			if (array[0].Equals("set", StringComparison.OrdinalIgnoreCase))
			{
				magicItemRequest.SetID = text;
				continue;
			}
			if (array[0].Equals("unique", StringComparison.OrdinalIgnoreCase))
			{
				magicItemRequest.LegendaryID = text;
				continue;
			}
			if (text == null)
			{
				magicItemRequest.Effects.Add(new RequestedEffect
				{
					EffectType = array[0]
				});
				continue;
			}
			if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var result2))
			{
				magicItemRequest.Effects.Add(new RequestedEffect
				{
					EffectType = array[0],
					EffectValue = result2
				});
				continue;
			}
			Console.instance.Print("> '" + text + "' is not a number. Use a period for decimals.");
			return;
		}
		string requestJson = JsonConvert.SerializeObject(magicItemRequest, new JsonSerializerSettings
		{
			NullValueHandling = NullValueHandling.Ignore
		});
		string error = null;
		ItemDrop.ItemData itemData = API.CreateMagicItem(requestJson, ref error);
		if (itemData == null)
		{
			Console.instance.Print("> CreateMagicItem failed: " + error);
			return;
		}
		Console.instance.Print("> Created " + itemData.m_dropPrefab.name + ": " + API.GetMagicItemJson(itemData));
		if (!localPlayer.GetInventory().AddItem(itemData))
		{
			Vector3 position = localPlayer.transform.position + localPlayer.transform.forward * 2f + Vector3.up;
			ItemDrop.DropItem(itemData, itemData.m_stack, position, Quaternion.identity);
			Console.instance.Print("> Inventory full: dropped it at your feet.");
		}
	}

	private static void ApiRollLootTable(Terminal.ConsoleEventArgs args)
	{
		if (args.Length < 3)
		{
			Console.instance.Print("> Usage: magicapi table <table> [level=N] [luck=F] [rolls=N] [bonus] [drop] [noitems] [noshards] [nounidentified] [nomaterials]");
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			Console.instance.Print("> Enter a world with a player first.");
			return;
		}
		LootTableRequest lootTableRequest = new LootTableRequest
		{
			Table = args[2]
		};
		bool flag = false;
		for (int i = 3; i < args.Length; i++)
		{
			string[] array = args[i].Split(new char[1] { '=' }, 2);
			string s = ((array.Length > 1) ? array[1] : null);
			switch (array[0].ToLowerInvariant())
			{
			case "level":
			{
				if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2))
				{
					lootTableRequest.Level = result2;
					continue;
				}
				break;
			}
			case "rolls":
			{
				if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result3))
				{
					lootTableRequest.Rolls = result3;
					continue;
				}
				break;
			}
			case "luck":
			{
				if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
				{
					lootTableRequest.Luck = result;
					continue;
				}
				break;
			}
			case "bonus":
				lootTableRequest.BonusRolls = true;
				continue;
			case "drop":
				flag = true;
				continue;
			case "noitems":
				lootTableRequest.NoItems = true;
				continue;
			case "noshards":
				lootTableRequest.NoShards = true;
				continue;
			case "nounidentified":
				lootTableRequest.NoUnidentified = true;
				continue;
			case "nomaterials":
				lootTableRequest.NoMaterials = true;
				continue;
			}
			Console.instance.Print("> Unknown option '" + args[i] + "'. Numbers use a period for decimals.");
			return;
		}
		string text = JsonConvert.SerializeObject(lootTableRequest, new JsonSerializerSettings
		{
			NullValueHandling = NullValueHandling.Ignore
		});
		Vector3 position = localPlayer.transform.position + localPlayer.transform.forward * 2f + Vector3.up;
		string error = null;
		List<ItemDrop.ItemData> list = ((!flag) ? API.RollLootTable(text, position, ref error) : API.DropLootTable(text, position, ref error)?.Select((GameObject x) => (!(x != null) || !x.TryGetComponent<ItemDrop>(out var component)) ? null : component.m_itemData).Where((ItemDrop.ItemData x) => x != null).ToList());
		string text2 = (flag ? "DropLootTable" : "RollLootTable");
		if (list == null)
		{
			EpicLoot.LogForce("[magicapi] " + text2 + "(" + text + ") refused: " + error);
			Console.instance.Print("> " + text2 + " refused: " + error);
			return;
		}
		EpicLoot.LogForce($"[magicapi] {text2}({text}): {list.Count} result(s)");
		Console.instance.Print($"> {text2}: {list.Count} result(s), listed in the BepInEx log");
		foreach (ItemDrop.ItemData item in list)
		{
			MagicItem magicItem = item.GetMagicItem();
			string arg;
			if (magicItem == null)
			{
				arg = "";
			}
			else
			{
				arg = (magicItem.IsUnidentified ? $" {magicItem.Rarity} unidentified" : string.Format(" {0} [{1}]", magicItem.Rarity, string.Join(", ", magicItem.Effects.Select((MagicItemEffect x) => x.EffectType))));
			}
			EpicLoot.LogForce("[magicapi]   " + ((item.m_dropPrefab != null) ? item.m_dropPrefab.name : item.m_shared.m_name) + " " + $"x{item.m_stack}{arg}");
		}
	}

	private static void ApiToggleCreatureLoot(Terminal.ConsoleEventArgs args)
	{
		if (args.Length >= 3)
		{
			string prefab = args[2];
			if (ApiNoLootFilters.TryGetValue(prefab, out var value))
			{
				API.RemoveCreatureLootFilter(value);
				ApiNoLootFilters.Remove(prefab);
				EpicLoot.LogForce("[magicapi] Creature loot filter for " + prefab + " removed");
				Console.instance.Print("> Filter removed: Epic Loot drops are back on for " + prefab + ".");
				return;
			}
			Func<Character, bool> func = (Character character2) => EpicLoot.GetCharacterCleanName(character2) != prefab;
			API.AddCreatureLootFilter(func);
			ApiNoLootFilters[prefab] = func;
			EpicLoot.LogForce("[magicapi] Creature loot filter for " + prefab + " added");
			Console.instance.Print("> Filter added: Epic Loot adds no loot to " + prefab + ".");
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			Console.instance.Print("> Enter a world with a player first.");
			return;
		}
		Character character = null;
		float num = 10f;
		foreach (Character allCharacter in Character.GetAllCharacters())
		{
			if (!(allCharacter == null) && !allCharacter.IsPlayer())
			{
				float num2 = Vector3.Distance(allCharacter.transform.position, localPlayer.transform.position);
				if (num2 <= num)
				{
					character = allCharacter;
					num = num2;
				}
			}
		}
		if (character == null)
		{
			Console.instance.Print("> No creature within 10 m.");
			return;
		}
		bool flag = !API.IsCreatureLootEnabled(character);
		bool flag2 = API.SetCreatureLootEnabled(character, flag);
		string characterCleanName = EpicLoot.GetCharacterCleanName(character);
		EpicLoot.LogForce($"[magicapi] SetCreatureLootEnabled({characterCleanName}, {flag}) = {flag2}");
		Console.instance.Print(flag2 ? ("> Epic Loot drops " + (flag ? "on" : "off") + " for " + characterCleanName + ".") : ("> Could not change " + characterCleanName + ": see the BepInEx log."));
	}

	private static void BiomeKills(Terminal.ConsoleEventArgs args)
	{
		if (Player.m_localPlayer == null)
		{
			args.Context.PrintInfo("> No local player");
			return;
		}
		string text = args.GetString(1).ToLowerInvariant();
		if (!(text == "set"))
		{
			if (!(text == "roll"))
			{
				foreach (string item in GradualUnlock.Describe())
				{
					args.Context.PrintInfo(item);
				}
				return;
			}
			RollGatedItem(args);
		}
		else
		{
			SetBiomeKills(args);
		}
	}

	private static void SetBiomeKills(Terminal.ConsoleEventArgs args)
	{
		string text = args.GetString(2);
		if (!BiomeDataManager.TryResolve(text, out var biome) || !BiomeDataManager.IsKnown(biome))
		{
			args.Context.PrintInfo("> Unknown biome '" + text + "'. Use 'biomes' to list them.");
			return;
		}
		int count = args.TryParameterInt(3, 0);
		GradualUnlock.SetKills(biome, count);
		args.Context.PrintInfo($"> {BiomeDataManager.GetName(biome)} kills set to {GradualUnlock.GetKills(biome)}");
	}

	private static void RollGatedItem(Terminal.ConsoleEventArgs args)
	{
		string text = args.GetString(2);
		if (string.IsNullOrEmpty(text))
		{
			args.Context.PrintInfo("> biomekills roll <item|type> [count]");
			return;
		}
		int num = Math.Max(1, args.TryParameterInt(3, 200));
		GatedItemTypeMode gatedItemTypeMode = EpicLoot.GetGatedItemTypeMode();
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		for (int i = 0; i < num; i++)
		{
			string key = GatedItemTypeHelper.GetGatedItemNameFromItemOrType(text, gatedItemTypeMode) ?? "(nothing)";
			dictionary.TryGetValue(key, out var value);
			dictionary[key] = value + 1;
		}
		args.Context.PrintInfo($"> {text} x{num} under {gatedItemTypeMode}:");
		foreach (KeyValuePair<string, int> item in dictionary.OrderByDescending((KeyValuePair<string, int> x) => x.Value))
		{
			args.Context.PrintInfo($"    {item.Key} ({TierName(item.Key)}): {item.Value} ({(float)item.Value / (float)num:0.#%})");
		}
	}

	private static string TierName(string itemName)
	{
		if (!GatedItemTypeHelper.AllItemsWithDetails.TryGetValue(itemName, out var value) || value.RequiredBosses == null || value.RequiredBosses.Count == 0)
		{
			return "ungated";
		}
		Heightmap.Biome firstBiomeForBossKey = BiomeDataManager.GetFirstBiomeForBossKey(value.RequiredBosses[0]);
		if (firstBiomeForBossKey != Heightmap.Biome.None)
		{
			return BiomeDataManager.GetName(firstBiomeForBossKey);
		}
		return "ungated";
	}

	private static List<string> GetBiomeKillsOptions(string[] args)
	{
		switch (args.Length)
		{
		case 2:
			return new List<string>(2) { "set", "roll" };
		case 3:
			if (args[1] == "set")
			{
				return BiomeDataManager.BiomesInOrder.Select((BiomeDefinition x) => x.Name).ToList();
			}
			if (args[1] == "roll")
			{
				return GatedItemTypeHelper.ItemsByTypeAndBoss.Keys.ToList();
			}
			break;
		}
		return new List<string>();
	}

	private static void PrintBiomes(Terminal.ConsoleEventArgs args)
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("Biomes in progression order (biomedata.json):");
		foreach (BiomeDefinition item in BiomeDataManager.BiomesInOrder)
		{
			string text = ((item.BossDefeatedKeys.Count == 0) ? "(ungated)" : string.Join(", ", item.BossDefeatedKeys));
			string text2 = (BiomeDataManager.HasAllBossKeys(item.Biome) ? "defeated" : "not defeated");
			string text3 = (BiomeDataManager.IsDiscoveredBy(Player.m_localPlayer, item.Biome) ? "known" : "not known");
			string text4;
			if (item.IsLegacy)
			{
				text4 = ", legacy Bounties.Bosses";
			}
			else
			{
				text4 = (item.IsVanilla ? "" : ", custom");
			}
			string text5 = Localization.instance.Localize(BiomeDataManager.GetLocalizationToken(item.Biome));
			stringBuilder.AppendLine($"{item.Index} - {item.Name} (id {(int)item.Biome}{text4}): " + "keys " + text + ", " + text2 + ", " + text3 + ", color " + item.Color + ", shown as \"" + text5 + "\"");
		}
		Player localPlayer = Player.m_localPlayer;
		stringBuilder.AppendLine();
		if (localPlayer == null)
		{
			stringBuilder.AppendLine("Player.m_knownBiome: no local player");
		}
		else
		{
			stringBuilder.AppendLine($"Player.m_knownBiome holds {localPlayer.m_knownBiome.Count} entry(s):");
			foreach (string item2 in localPlayer.m_knownBiome)
			{
				stringBuilder.AppendLine("    \"" + item2 + "\"");
			}
			stringBuilder.AppendLine("Looked up as:");
			foreach (BiomeDefinition item3 in BiomeDataManager.BiomesInOrder)
			{
				string biomeName = BiomeSector.GetBiomeName(item3.Biome);
				string arg = ((Localization.instance == null) ? "(no Localization)" : Localization.instance.Localize(biomeName));
				stringBuilder.AppendLine($"    {item3.Name,-14} token \"{biomeName}\" -> localized \"{arg}\"");
			}
		}
		args.Context.PrintInfo(stringBuilder.ToString());
	}

	private static void KnowBiome(Terminal.ConsoleEventArgs args)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			args.Context.PrintInfo("> No local player");
			return;
		}
		string text = args.GetString(1);
		if (!BiomeDataManager.TryResolve(text, out var biome) || biome == Heightmap.Biome.None)
		{
			args.Context.PrintInfo("> Unknown biome '" + text + "'. Use 'biomes' to list them.");
			return;
		}
		BiomeDataManager.MarkDiscoveredBy(localPlayer, biome);
		args.Context.PrintInfo("> " + BiomeDataManager.GetName(biome) + " is now a known biome");
	}

	private static List<string> GetKnowBiomeOptions(string[] args)
	{
		if (args.Length == 2)
		{
			return BiomeDataManager.BiomesInOrder.Select((BiomeDefinition x) => x.Name).ToList();
		}
		return new List<string>();
	}

	private static void CheatEffectRarity(Terminal.ConsoleEventArgs args)
	{
		if (args.Length >= 2 && int.TryParse(args[1], out var result))
		{
			LootRoller.CheatEffectRarityTier = Mathf.Clamp(result, 0, 3);
		}
		LootRoller.CheatEffectRarityFirstOnly = args.Length >= 3 && args[2].Equals("first", StringComparison.OrdinalIgnoreCase);
		if (LootRoller.CheatEffectRarityTier <= 0)
		{
			Console.instance.Print("> Effect rarity cheat off; effects roll on their normal SelectionWeight");
			PrintTierBreakdown();
			return;
		}
		string arg = (LootRoller.CheatEffectRarityFirstOnly ? "the first effect" : "every effect");
		Console.instance.Print($"> Forcing {arg} to be at least {LootRoller.CheatEffectRarityTier} star" + ((LootRoller.CheatEffectRarityTier == 1) ? "" : "s") + " (" + DescribeTierPool() + ")");
		PrintTierBreakdown();
	}

	private static void PrintTierBreakdown()
	{
		Dictionary<int, int> dictionary = MagicItemEffectDefinitions.AllDefinitions.Values.GroupBy(MagicEffectRarity.GetTier).ToDictionary((IGrouping<int, MagicItemEffectDefinition> g) => g.Key, (IGrouping<int, MagicItemEffectDefinition> g) => g.Count());
		Console.instance.Print($"> anchor (median rollable SelectionWeight) = {MagicEffectRarity.GetAnchorWeight()}");
		for (int num = 3; num >= 1; num--)
		{
			dictionary.TryGetValue(num, out var value);
			Console.instance.Print($">   {num} star: {value} effects");
		}
		dictionary.TryGetValue(0, out var value2);
		Console.instance.Print($">   unstarred: {value2} (includes every NoRoll and deprecated effect)");
	}

	private static string DescribeTierPool()
	{
		int num = Enumerable.Count(MagicItemEffectDefinitions.AllDefinitions.Values, (MagicItemEffectDefinition x) => MagicEffectRarity.GetTier(x) >= LootRoller.CheatEffectRarityTier);
		if (num != 0)
		{
			return $"{num} of {MagicItemEffectDefinitions.AllDefinitions.Count} effects qualify";
		}
		return "no effect in the loaded config qualifies, rolls will fall back to normal weights";
	}

	private static List<string> GetCheatEffectRarityOptions(string[] args)
	{
		return args.Length switch
		{
			2 => new List<string>(4) { "0", "1", "2", "3" },
			3 => new List<string>(2) { "all", "first" },
			_ => new List<string>(),
		};
	}

	private static void CheatSockets(Terminal.ConsoleEventArgs args)
	{
		int value = ((args.Length >= 2 && int.TryParse(args[1], out var result)) ? result : (-1));
		value = (LootRoller.CheatSocketCount = Mathf.Clamp(value, -1, 6));
		Console.instance.Print($"> Cheat socket count set to {value} (-1 = roll from the SocketCounts table in loottables.json)");
	}

	private static void RunCreatureSort(Terminal.ConsoleEventArgs args)
	{
		string text = args.GetString(1).ToLowerInvariant();
		bool flag = text == "";
		if (flag && (ZNet.instance == null || !ZNet.instance.IsServer()))
		{
			args.Context.PrintError(EpicText.Word("mod_epicloot_cmd_sort_server"));
			return;
		}
		(List<CreatureDecision>, CreatureSorter.MergeResult)? tuple = CreatureSorterRunner.Run("console", flag, readAllLocations: true);
		if (!tuple.HasValue)
		{
			args.Context.PrintError(EpicText.Word(flag ? "mod_epicloot_cmd_sort_off" : "mod_epicloot_cmd_sort_world"));
			return;
		}
		var (list, mergeResult) = tuple.Value;
		args.Context.PrintInfo(EpicText.Format(flag ? "mod_epicloot_cmd_sort_apply" : "mod_epicloot_cmd_sort_preview",
			mergeResult.Added.Count, mergeResult.Updated.Count, mergeResult.Removed.Count, list.Count(d => d.Disagrees)));
		IEnumerable<CreatureDecision> decisions;
		if (!(text == "all"))
		{
			decisions = list.Where((CreatureDecision d) => d.IsCandidate || d.Disagrees);
		}
		else
		{
			IEnumerable<CreatureDecision> enumerable = list;
			decisions = enumerable;
		}
		foreach (string item in CreatureSorter.FormatReport(decisions, null, "").Split(new char[1] { '\n' }).Skip(2))
		{
			if (!string.IsNullOrWhiteSpace(item))
			{
				args.Context.PrintDebug(item.TrimEnd(new char[1] { '\r' }));
			}
		}
	}

	private static List<string> GetCreatureSortOptions(string[] args)
	{
		if (args.Length != 2)
		{
			return new List<string>();
		}
		return new List<string>(2) { "dry", "all" };
	}

	private static void GoToMerchant(Terminal.ConsoleEventArgs args)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null))
		{
			string text = args.GetString(1, "haldor");
			ZoneSystem.LocationInstance closest;
			if (!merchants.TryGetValue(text, out var value))
			{
				args.Context.PrintError("> Invalid merchant");
			}
			else if (ZoneSystem.instance.FindClosestLocation(value, localPlayer.transform.position, out closest))
			{
				args.Context.PrintInfo($"x: {closest.m_position.x}, y: {closest.m_position.y}, z: {closest.m_position.z}");
				localPlayer.TeleportTo(closest.m_position + Vector3.right * 5f, localPlayer.transform.rotation, distantTeleport: true);
			}
			else
			{
				args.Context.PrintError("> Failed to find " + text + " location");
			}
		}
	}

	private static List<string> GetGoToOptions(string[] args)
	{
		if (args.Length == 2)
		{
			return merchants.Keys.ToList();
		}
		return new List<string>();
	}

	private static void Hexen(Terminal.ConsoleEventArgs args)
	{
		Player localPlayer = Player.m_localPlayer;
		HexenForm hexenForm = ((localPlayer != null) ? localPlayer.GetComponent<HexenForm>() : null);
		if (hexenForm == null)
		{
			Console.instance.Print("> No local player to transform");
			return;
		}
		float? debugScale;
		if (args.Length < 2)
		{
			debugScale = (HexenForm.DebugScale.HasValue ? ((float?)null) : new float?(0.6f));
		}
		else if (args[1].Equals("set", StringComparison.OrdinalIgnoreCase))
		{
			debugScale = null;
		}
		else if (args[1].Equals("off", StringComparison.OrdinalIgnoreCase))
		{
			debugScale = 0f;
		}
		else
		{
			if (!float.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || result <= 0f)
			{
				Console.instance.Print("> Usage: hexen [off|set|scale] (scale is a multiplier on her native size, 1 = full Hexen; set lets the set bonus decide)");
				return;
			}
			debugScale = result;
		}
		HexenForm.DebugScale = debugScale;
		hexenForm.Refresh();
		if (!debugScale.HasValue)
		{
			Console.instance.Print(hexenForm.Active ? "> The set keeps you a Hexen" : "> Back to your own body");
			return;
		}
		if (debugScale.Value <= 0f)
		{
			Console.instance.Print("> Back to your own body, set or not");
			return;
		}
		if (!hexenForm.Active)
		{
			Console.instance.Print("> Could not become a Hexen; see the log");
			return;
		}
		Console.instance.Print("> You are a Hexen at " + debugScale.Value.ToString(CultureInfo.InvariantCulture) + "x her size");
		Console.instance.Print(">   attack: magic blast | secondary attack: lightning bolt");
		Console.instance.Print(">   jump: take off, then hold jump/crouch to rise/sink; flight drains Eitr and you sink when it runs dry");
		Console.instance.Print(">   block+jump or sneak+jump: blink in the move direction");
	}

	private static List<string> GetHexenOptions(string[] args)
	{
		if (args.Length != 2)
		{
			return new List<string>();
		}
		return new List<string>(4) { "off", "set", "0.6", "1" };
	}

	private static void PrintLootPreview(Terminal.ConsoleEventArgs args)
	{
		string text = args.GetString(1, "Greydwarf");
		int num = args.TryParameterInt(2, 4);
		if (num < 1)
		{
			num = 1;
		}
		args.Context.PrintInfo($"> lootpreview: {text} levels 1-{num}");
		foreach (string item in LootPreview.Describe(text, num))
		{
			args.Context.PrintDebug(item);
		}
	}

	private static List<string> GetLootPreviewOptions(string[] args)
	{
		if (args.Length == 2)
		{
			return GetCreatureNames();
		}
		return new List<string>();
	}

	private static void PrintLootResolution(Terminal.ConsoleEventArgs args)
	{
		string text = args.GetString(1, "Greydwarf");
		int num = args.TryParameterInt(2);
		int num2 = args.TryParameterInt(3, 0);
		List<LootTable> lootTable = LootRoller.GetLootTable(text);
		if (lootTable.Count == 0)
		{
			args.Context.PrintError("> no loot table found for '" + text + "'");
			return;
		}
		LootDrop[] lootForLevel = LootRoller.GetLootForLevel(lootTable[0], num);
		if (lootForLevel == null || lootForLevel.Length == 0)
		{
			args.Context.PrintError($"> loot table '{text}' has no entries for level {num}");
			return;
		}
		if (num2 < 0 || num2 >= lootForLevel.Length)
		{
			args.Context.PrintError("> item index is out of range, using last index");
			num2 = lootForLevel.Length - 1;
		}
		args.Context.PrintInfo($"> lootres: {text}:{num}:{num2}");
		float[] rarity = LootRoller.ResolveLootDrop(lootForLevel[num2])?.Rarity;
		if (rarity == null || rarity.Length < 1)
		{
			args.Context.PrintError("> loot resolution not defined for " + text);
			return;
		}
		string text2 = "> rarity=[ ";
		for (int i = 0; i < rarity.Length - 1; i++)
		{
			text2 += $"{rarity[i]}, ";
		}
		text2 += $"{rarity[rarity.Length - 1]} ]";
		args.Context.PrintDebug(text2);
	}

	private static List<string> GetLootResolutionOptions(string[] args)
	{
		if (args.Length == 2)
		{
			return GetCreatureNames();
		}
		return new List<string>();
	}

	private static void SpawnMagicItem(Terminal.ConsoleEventArgs args)
	{
		if (Player.m_localPlayer == null)
		{
			return;
		}
		string text = args.GetString(1, "random");
		string text2 = args.GetString(2, "random");
		int num = args.TryParameterInt(3);
		int cheatEffectCount = args.TryParameterInt(4, -1);
		args.Context.PrintInfo($"magicitem - rarity:{text}, item:{text2}, count:{num}");
		List<string> validMagicItemNames = GetValidMagicItemNames();
		LootRoller.CheatEffectCount = cheatEffectCount;
		bool cheatDisableGating = LootRoller.CheatDisableGating;
		LootRoller.CheatDisableGating = true;
		try
		{
			for (int i = 0; i < num; i++)
			{
				float[] rarityTable = GetRarityTable(text);
				string text3 = text2;
				if (text3 == "random")
				{
					text3 = new WeightedRandomCollection<string>(validMagicItemNames, (string x) => 1f).Roll();
				}
				if (ObjectDB.instance.GetItemPrefab(text3) == null)
				{
					args.Context.PrintWarning("> Could not find item: " + text3);
					break;
				}
				args.Context.PrintInfo(string.Format(">  {0} - rarity: [{1}], item: {2}", i + 1, string.Join(", ", rarityTable), text3));
				LootTable lootTable = LootTable.Simple("Console", new float[1][] { new float[2] { 1f, 1f } }, new LootDrop[1]
				{
					new LootDrop
					{
						Item = text3,
						Rarity = rarityTable,
						Weight = 1f
					}
				});
				Vector3 insideUnitSphere = UnityEngine.Random.insideUnitSphere;
				Vector3 dropPoint = Player.m_localPlayer.transform.position + Player.m_localPlayer.transform.forward * 3f + Vector3.up * 1.5f + insideUnitSphere;
				LootRoller.CheatRollingItem = true;
				LootRoller.RollLootTableAndSpawnObjects(lootTable, 1, lootTable.Object, dropPoint);
			}
		}
		finally
		{
			LootRoller.CheatRollingItem = false;
			LootRoller.CheatDisableGating = cheatDisableGating;
			LootRoller.CheatEffectCount = -1;
		}
	}

	private static List<string> GetSpawnMagicItemOptions(string[] args)
	{
		return args.Length switch
		{
			2 => (from x in Enum.GetNames(typeof(ItemRarity))
				select x.ToLowerInvariant()).ToList(),
			3 => GetValidMagicItemNames(),
			_ => new List<string>(),
		};
	}

	private static void SpawnMagicItemWithEffect(Terminal.ConsoleEventArgs args)
	{
		if (args.Length < 3)
		{
			args.Context.PrintWarning("> Specify effect and item name");
		}
		else
		{
			if (Player.m_localPlayer == null)
			{
				return;
			}
			string text = args.GetString(1);
			string text2 = args.GetString(2);
			args.Context.PrintInfo("magicitem - " + text2 + " with effect: " + text);
			MagicItemEffectDefinition magicItemEffectDefinition = null;
			string[] array = text.Split(new char[1] { ',' });
			foreach (string text3 in array)
			{
				if (!MagicItemEffectDefinitions.TryGet(text3.Trim(), out var effectDef))
				{
					args.Context.PrintWarning("> Could not find effect: " + text3);
					return;
				}
				if (magicItemEffectDefinition == null)
				{
					magicItemEffectDefinition = effectDef;
				}
			}
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(text2);
			if (itemPrefab == null || !itemPrefab.TryGetComponent<ItemDrop>(out var component))
			{
				args.Context.PrintWarning("> Could not find item: " + text2);
				return;
			}
			if (EpicLoot.CanBeMagicItem(component.m_itemData))
			{
				MagicItemEffectRequirements requirements = magicItemEffectDefinition.Requirements;
				float[] rarityTable = GetRarityTable(((requirements.AllowedRarities.Count != 0) ? requirements.AllowedRarities.First() : ItemRarity.Magic).ToString());
				LootTable lootTable = LootTable.Simple("Console", new float[1][] { new float[2] { 1f, 1f } }, new LootDrop[1]
				{
					new LootDrop
					{
						Item = itemPrefab.name,
						Rarity = rarityTable
					}
				});
				Vector3 insideUnitSphere = UnityEngine.Random.insideUnitSphere;
				Vector3 dropPoint = Player.m_localPlayer.transform.position + Player.m_localPlayer.transform.forward * 3f + Vector3.up * 1.5f + insideUnitSphere;
				bool cheatDisableGating = LootRoller.CheatDisableGating;
				LootRoller.CheatDisableGating = true;
				LootRoller.CheatRollingItem = true;
				LootRoller.CheatForceMagicEffect = true;
				LootRoller.ForcedMagicEffect = text;
				try
				{
					LootRoller.RollLootTableAndSpawnObjects(lootTable, 1, lootTable.Object, dropPoint);
					return;
				}
				finally
				{
					LootRoller.CheatForceMagicEffect = false;
					LootRoller.ForcedMagicEffect = string.Empty;
					LootRoller.CheatRollingItem = false;
					LootRoller.CheatDisableGating = cheatDisableGating;
				}
			}
			args.Context.PrintWarning("> Can't be magic item: " + text2);
		}
	}

	private static List<string> GetSpawnMagicItemWithEffectOptions(string[] args)
	{
		return args.Length switch
		{
			2 => MagicItemEffectDefinitions.AllDefinitions.Keys.ToList(),
			3 => GetValidMagicItemNames(),
			_ => new List<string>(),
		};
	}

	private static void SpawnSetItem(Terminal.ConsoleEventArgs args)
	{
		if (Player.m_localPlayer == null)
		{
			return;
		}
		if (args.Length < 2)
		{
			args.Context.PrintWarning("> Specify uniqueID, item (optional or random), rarity (optional or random)");
			return;
		}
		string text = args.GetString(1);
		string text2 = args.GetString(2);
		string rarityArg = args.GetString(3);
		if (!UniqueLegendaryHelper.TryGetLegendaryInfo(text, out var legendaryInfo))
		{
			args.Context.PrintWarning("> Could not find unique or set piece: (" + text + ")");
			return;
		}
		List<ItemRarity> rarities = UniqueLegendaryHelper.GetRarities(legendaryInfo);
		if (TryResolveSpawnRarity(args, text, rarities, rarityArg, out var rarity))
		{
			args.Context.PrintInfo($"magicunique - id:{text} rarity:{rarity}");
			SpawnLegendaryHelper(args, text, rarity, IsRandomArg(text2) ? "" : text2);
		}
	}

	private static bool IsRandomArg(string arg)
	{
		if (!string.IsNullOrEmpty(arg))
		{
			return arg.Equals("random", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	private static bool TryResolveSpawnRarity(Terminal.ConsoleEventArgs args, string id, List<ItemRarity> enabled, string rarityArg, out ItemRarity rarity)
	{
		if (IsRandomArg(rarityArg))
		{
			rarity = enabled[UnityEngine.Random.Range(0, enabled.Count)];
			return true;
		}
		if (!Enum.TryParse<ItemRarity>(rarityArg, ignoreCase: true, out rarity) || !Enum.IsDefined(typeof(ItemRarity), rarity))
		{
			args.Context.PrintWarning("> Unknown rarity: (" + rarityArg + ")");
			return false;
		}
		if (!enabled.Contains(rarity))
		{
			args.Context.PrintWarning(string.Format("> {0} does not roll at {1} (it rolls at {2}); ", id, rarity, string.Join(", ", enabled)) + "spawning it anyway.");
		}
		return true;
	}

	private static void SpawnLegendaryHelper(Terminal.ConsoleEventArgs args, string legendaryID, ItemRarity rarity, string itemId = "")
	{
		if (!UniqueLegendaryHelper.TryGetLegendaryInfo(legendaryID, out var legendaryInfo))
		{
			args.Context.PrintWarning("> Could not find unique or set piece: (" + legendaryID + ")");
			return;
		}
		if (string.IsNullOrEmpty(itemId))
		{
			MagicItem magicItem = new MagicItem
			{
				Rarity = rarity
			};
			List<ItemDrop> list = new List<ItemDrop>();
			foreach (string key in GatedItemTypeHelper.AllItemsWithDetails.Keys)
			{
				GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(key);
				if (itemPrefab == null)
				{
					continue;
				}
				ItemDrop component = itemPrefab.GetComponent<ItemDrop>();
				if (!(component == null))
				{
					ItemDrop.ItemData itemData = component.m_itemData;
					itemData.m_dropPrefab = itemPrefab;
					if (legendaryInfo.Requirements.CheckRequirements(itemData, magicItem))
					{
						list.Add(component);
					}
				}
			}
			if (list.Count == 0)
			{
				args.Context.PrintWarning($"> Could not find suitable items for: ({legendaryID}) at {rarity}");
				return;
			}
			int index = UnityEngine.Random.Range(0, list.Count);
			itemId = list.ElementAt(index).name;
		}
		if (string.IsNullOrEmpty(itemId))
		{
			args.Context.PrintWarning("> Could not find suitable item for: (" + legendaryID + ")");
			return;
		}
		LootTable lootTable = LootTable.Simple("Console", new float[1][] { new float[2] { 1f, 1f } }, new LootDrop[1]
		{
			new LootDrop
			{
				Item = itemId,
				Rarity = GetRarityTable(rarity.ToString())
			}
		});
		LootRoller.CheatForceUniqueID = legendaryID;
		LootRoller.CheatForceUniqueRarity = rarity;
		bool cheatDisableGating = LootRoller.CheatDisableGating;
		LootRoller.CheatDisableGating = true;
		Vector3 insideUnitSphere = UnityEngine.Random.insideUnitSphere;
		Vector3 dropPoint = Player.m_localPlayer.transform.position + Player.m_localPlayer.transform.forward * 3f + Vector3.up * 1.5f + insideUnitSphere;
		LootRoller.CheatRollingItem = true;
		try
		{
			LootRoller.RollLootTableAndSpawnObjects(lootTable, 1, lootTable.Object, dropPoint);
		}
		finally
		{
			LootRoller.CheatRollingItem = false;
			LootRoller.CheatForceUniqueID = null;
			LootRoller.CheatForceUniqueRarity = null;
			LootRoller.CheatDisableGating = cheatDisableGating;
		}
	}

	private static List<string> GetSetItemOptions(string[] args)
	{
		switch (args.Length)
		{
		case 2:
			return UniqueLegendaryHelper.AllUniques.Keys.OrderBy((string x) => x).ToList();
		case 3:
		{
			string item = "random";
			List<string> validLegendaryItemNames = GetValidLegendaryItemNames(args.GetString(1), GetFirstRarity(args.GetString(1)));
			List<string> list = new List<string>(1 + validLegendaryItemNames.Count);
			list.Add(item);
			list.AddRange(validLegendaryItemNames);
			return list;
		}
		case 4:
		{
			LegendaryInfo legendaryInfo;
			return GetRarityOptions(UniqueLegendaryHelper.TryGetLegendaryInfo(args.GetString(1), out legendaryInfo) ? UniqueLegendaryHelper.GetRarities(legendaryInfo) : null);
		}
		default:
			return new List<string>();
		}
	}

	private static ItemRarity GetFirstRarity(string legendaryID)
	{
		if (!UniqueLegendaryHelper.TryGetLegendaryInfo(legendaryID, out var legendaryInfo))
		{
			return ItemRarity.Legendary;
		}
		return UniqueLegendaryHelper.GetRarities(legendaryInfo)[0];
	}

	private static List<string> GetRarityOptions(List<ItemRarity> enabled)
	{
		List<string> list = new List<string>(1);
		list.Add("random");
		list.AddRange((enabled ?? Rarities.All.ToList()).Select((ItemRarity x) => x.ToString()));
		return list;
	}

	private static List<string> GetValidLegendaryItemNames(string legendaryID, ItemRarity rarity)
	{
		List<string> list = new List<string>();
		if (UniqueLegendaryHelper.TryGetLegendaryInfo(legendaryID, out var legendaryInfo))
		{
			MagicItem magicItem = new MagicItem
			{
				Rarity = rarity
			};
			for (int i = 0; i < ObjectDB.instance.m_items.Count; i++)
			{
				GameObject gameObject = ObjectDB.instance.m_items[i];
				if (!gameObject.TryGetComponent<ItemDrop>(out var component))
				{
					continue;
				}
				ItemDrop.ItemData itemData = component.m_itemData.Clone();
				if (EpicLoot.CanBeMagicItem(itemData))
				{
					itemData.m_dropPrefab = gameObject;
					if (legendaryInfo.Requirements.CheckRequirements(itemData, magicItem) && !list.Contains(gameObject.name))
					{
						list.Add(gameObject.name);
					}
				}
			}
		}
		return list;
	}

	private static void SpawnMagicItemSet(Terminal.ConsoleEventArgs args)
	{
		if (Player.m_localPlayer == null)
		{
			return;
		}
		if (args.Length < 2)
		{
			args.Context.PrintWarning("> Specify Set ID, rarity (optional or random)");
			return;
		}
		string text = args.GetString(1);
		string text2 = args.GetString(2);
		if (!UniqueLegendaryHelper.TryGetLegendarySetInfo(text, out var legendarySetInfo))
		{
			args.Context.PrintError("> Could not find set info for setID: (" + text + ")");
			return;
		}
		List<ItemRarity> rarities = UniqueLegendaryHelper.GetRarities(legendarySetInfo);
		bool flag = !string.IsNullOrEmpty(text2) && IsRandomArg(text2);
		ItemRarity rarity = rarities.Max();
		if (!string.IsNullOrEmpty(text2) && !flag && !TryResolveSpawnRarity(args, text, rarities, text2, out rarity))
		{
			return;
		}
		args.Context.PrintInfo("magicitemset - setID:" + text + " rarity:" + (flag ? "random" : rarity.ToString()));
		foreach (string item in legendarySetInfo.LegendaryIDs.Distinct())
		{
			ItemRarity rarity2 = (flag ? rarities[UnityEngine.Random.Range(0, rarities.Count)] : rarity);
			SpawnLegendaryHelper(args, item, rarity2);
		}
	}

	private static List<string> GetMagicItemSetOptions(string[] args)
	{
		LegendarySetInfo legendarySetInfo;
		return args.Length switch
		{
			2 => UniqueLegendaryHelper.AllSets.Keys.OrderBy((string x) => x).ToList(),
			3 => GetRarityOptions(UniqueLegendaryHelper.TryGetLegendarySetInfo(args.GetString(1), out legendarySetInfo) ? UniqueLegendaryHelper.GetRarities(legendarySetInfo) : null),
			_ => new List<string>(),
		};
	}

	private static void SpawnMagicCraftingMaterials(Terminal.ConsoleEventArgs args)
	{
		if (Player.m_localPlayer == null)
		{
			return;
		}
		Transform transform = Player.m_localPlayer.transform;
		string[] magicMaterials = EpicLoot.MagicMaterials;
		foreach (string arg in magicMaterials)
		{
			ItemRarity[] all = Rarities.All;
			foreach (ItemRarity itemRarity in all)
			{
				string text = $"{arg}{itemRarity}";
				GameObject prefab = PrefabManager.Instance.GetPrefab(text);
				if (prefab == null)
				{
					EpicLoot.LogWarning("magicmats: no prefab named " + text + ", skipping it.");
					continue;
				}
				ItemDrop component = UnityEngine.Object.Instantiate(prefab, transform.position + transform.forward * 2f + Vector3.up, Quaternion.identity).GetComponent<ItemDrop>();
				component.SetStack(Mathf.Max(1, component.m_itemData.m_shared.m_maxStackSize / 2));
			}
		}
	}

	private static List<string> GetMagicShardOptions(string[] args)
	{
		if (args.Length == 2)
		{
			return Enum.GetNames(typeof(ItemRarity)).ToList();
		}
		return new List<string>();
	}

	private static void SpawnMagicShards(Terminal.ConsoleEventArgs args)
	{
		if (Player.m_localPlayer == null)
		{
			return;
		}
		ItemRarity? itemRarity = null;
		if (args.Length >= 2)
		{
			if (!Enum.TryParse<ItemRarity>(args[1], ignoreCase: true, out var result))
			{
				args.Context.AddString(EpicText.Format("mod_epicloot_cmd_rarity", args[1], string.Join("/", Enum.GetNames(typeof(ItemRarity)))));
				return;
			}
			itemRarity = result;
		}
		Transform transform = Player.m_localPlayer.transform;
		int num = 0;
		foreach (ShardType value in Enum.GetValues(typeof(ShardType)))
		{
			if (value != ShardType.None)
			{
				ItemRarity itemRarity2 = (itemRarity.HasValue ? Shards.ClampToRaritySet(value, itemRarity.Value) : Shards.RandomRarityFromSet(value));
				string text = $"{value}_{itemRarity2}_ShardStone";
				GameObject prefab = PrefabManager.Instance.GetPrefab(text);
				if (((prefab != null) ? UnityEngine.Object.Instantiate(prefab, transform.position + transform.forward * 2f + Vector3.up, Quaternion.identity).GetComponent<ItemDrop>() : null) == null)
				{
					args.Context.AddString(EpicText.Format("mod_epicloot_cmd_shard", text));
				}
				else
				{
					num++;
				}
			}
		}
		args.Context.AddString(EpicText.Format("mod_epicloot_cmd_shards", num));
	}

	private static List<string> GetPrintConfigOptions(string[] args)
	{
		if (args.Length == 2)
		{
			return ConfigNames;
		}
		return new List<string>();
	}

	private static void PrintConfig(Terminal.ConsoleEventArgs args)
	{
		string text = args.GetString(1, "loottable");
		args.Context.PrintInfo("> printconfig " + text);
		if (text == null)
		{
			return;
		}
		switch (text.Length)
		{
		case 9:
			switch (text[0])
			{
			case 'l':
				if (text == "loottable")
				{
					EpicLoot.LogWarningForce(JsonConvert.SerializeObject(LootRoller.Config, Formatting.Indented));
				}
				break;
			case 'a':
				if (text == "abilities")
				{
					EpicLoot.LogWarningForce(JsonConvert.SerializeObject(AbilityDefinitions.Config, Formatting.Indented));
				}
				break;
			case 'b':
				if (text == "biomedata")
				{
					EpicLoot.LogWarningForce(JsonConvert.SerializeObject(BiomeDataManager.Config, Formatting.Indented));
				}
				break;
			case 'i':
				if (text == "itemnames")
				{
					EpicLoot.LogWarningForce(JsonConvert.SerializeObject(MagicItemNames.Config, Formatting.Indented));
				}
				break;
			}
			break;
		case 12:
			switch (text[0])
			{
			case 'e':
				if (text == "enchantcosts")
				{
					EpicLoot.LogWarningForce(JsonConvert.SerializeObject(EnchantCostsHelper.Config, Formatting.Indented));
				}
				break;
			case 'm':
				if (text == "magiceffects")
				{
					EpicLoot.LogWarningForce(JsonConvert.SerializeObject(MagicItemEffectDefinitions.AllDefinitions, Formatting.Indented));
				}
				break;
			}
			break;
		case 18:
			switch (text[0])
			{
			case 'e':
				if (text == "enchantingupgrades")
				{
					EpicLoot.LogWarningForce(JsonConvert.SerializeObject(EnchantingTableUpgrades.Config, Formatting.Indented));
				}
				break;
			case 'm':
				if (text == "materialconversion")
				{
					EpicLoot.LogWarningForce(JsonConvert.SerializeObject(MaterialConversions.Config, Formatting.Indented));
				}
				break;
			}
			break;
		case 11:
			switch (text[0])
			{
			case 'l':
				if (text == "legendaries")
				{
					EpicLoot.LogWarningForce(JsonConvert.SerializeObject(UniqueLegendaryHelper.Config, Formatting.Indented));
				}
				break;
			case 's':
				if (text == "shardstones")
				{
					EpicLoot.LogWarningForce(JsonConvert.SerializeObject(Shards.GetCFG(), Formatting.Indented));
				}
				break;
			}
			break;
		case 13:
			if (text == "adventuredata")
			{
				EpicLoot.LogWarningForce(JsonConvert.SerializeObject(AdventureDataManager.Config, Formatting.Indented));
			}
			break;
		case 8:
			if (text == "iteminfo")
			{
				EpicLoot.LogWarningForce(JsonConvert.SerializeObject(GatedItemTypeHelper.GatedConfig, Formatting.Indented));
			}
			break;
		case 7:
			if (text == "recipes")
			{
				EpicLoot.LogWarningForce(JsonConvert.SerializeObject(RecipesHelper.Config, Formatting.Indented));
			}
			break;
		case 10:
			if (text == "itemsorter")
			{
				EpicLoot.LogWarningForce(JsonConvert.SerializeObject(AutoAddEnchantableItems.Config, Formatting.Indented));
			}
			break;
		case 21:
			if (text == "shardstoneconversions")
			{
				EpicLoot.LogWarningForce(JsonConvert.SerializeObject(ShardStoneConversions.Config, Formatting.Indented));
			}
			break;
		case 14:
		case 15:
		case 16:
		case 17:
		case 19:
		case 20:
			break;
		}
	}

	private static List<string> GetRunestoneOptions(string[] args)
	{
		return args.Length switch
		{
			2 => (from name in Enum.GetNames(typeof(ItemRarity))
				select name.ToLowerInvariant()).ToList(),
			3 => MagicItemEffectDefinitions.AllDefinitions.Keys.ToList(),
			_ => new List<string>(),
		};
	}

	private static void SpawnRunestone(Terminal.ConsoleEventArgs args)
	{
		if (args.Length < 4 || args.Length > 5)
		{
			args.Context.AddString(EpicText.Word("mod_epicloot_cmd_usage"));
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			args.Context.AddString(EpicText.Word("mod_epicloot_cmd_player"));
			return;
		}
		string text = Enum.GetNames(typeof(ItemRarity)).FirstOrDefault((string name) => string.Equals(name, args[1], StringComparison.OrdinalIgnoreCase));
		if (text == null)
		{
			args.Context.AddString(EpicText.Format("mod_epicloot_cmd_rarity", args[1], string.Join("/", Enum.GetNames(typeof(ItemRarity)))));
			return;
		}
		ItemRarity itemRarity = (ItemRarity)Enum.Parse(typeof(ItemRarity), text);
		string text2 = args[2];
		if (!MagicItemEffectDefinitions.TryGet(text2, out var effectDef))
		{
			args.Context.AddString(EpicText.Format("mod_epicloot_cmd_effect", text2));
			return;
		}
		if (!float.TryParse(args[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || float.IsNaN(result) || float.IsInfinity(result))
		{
			args.Context.AddString(EpicText.Word("mod_epicloot_cmd_number"));
			return;
		}
		if (MagicItemEffectDefinitions.IsValuelessEffect(effectDef.Type) && result != 1f)
		{
			args.Context.AddString(EpicText.Format("mod_epicloot_cmd_strength", text2));
			return;
		}
		int result2 = 1;
		if (args.Length == 5 && (!int.TryParse(args[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out result2) || result2 < 1 || result2 > 100))
		{
			args.Context.AddString(EpicText.Word("mod_epicloot_cmd_amount"));
			return;
		}
		string text3 = $"EtchedRunestone{itemRarity}";
		GameObject prefab = PrefabManager.Instance.GetPrefab(text3);
		ItemDrop itemDrop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
		if (itemDrop == null || !itemDrop.m_itemData.IsRunestone())
		{
			args.Context.AddString(EpicText.Format("mod_epicloot_cmd_runestone", text3));
			return;
		}
		for (int num = 0; num < result2; num++)
		{
			ItemDrop.ItemData item = itemDrop.m_itemData.Clone();
			item.m_dropPrefab = prefab;
			item.m_stack = 1;
			MagicItem magicItem = new MagicItem
			{
				Rarity = itemRarity,
				Effects = new List<MagicItemEffect>
				{
					new MagicItemEffect(text2, result)
				}
			};
			API.WithChangeReason("Rune", () =>
			{
				item.SaveMagicItem(magicItem);
			});
			Vector3 position = localPlayer.transform.position + localPlayer.transform.forward * 2f + Vector3.up;
			ItemDrop.DropItem(item, 1, position, Quaternion.identity);
		}
		args.Context.AddString(EpicText.Format("mod_epicloot_cmd_spawn", result2, text3, text2, result.ToString("R", CultureInfo.InvariantCulture)));
	}

	private static void SetTint(Terminal.ConsoleEventArgs args)
	{
		float value;
		float value2;
		float value3;
		string color;
		if (args.Length >= 2 && args[1].Equals("off", StringComparison.OrdinalIgnoreCase))
		{
			StopTintDemo();
			SetArmorTint.SetOverride(null);
			Console.instance.Print("> Armor tint preview off; set tints apply again");
		}
		else if (args.Length >= 2 && args[1].Equals("demo", StringComparison.OrdinalIgnoreCase))
		{
			if (_tintDemo != null)
			{
				StopTintDemo();
				Console.instance.Print("> Armor tint demo stopped; the last colour stays until 'settint off'");
				return;
			}
			if (Player.m_localPlayer == null)
			{
				Console.instance.Print("> No local player");
				return;
			}
			float num = 0.5f;
			if (args.Length >= 3 && float.TryParse(args[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
			{
				num = Mathf.Max(0.1f, result);
			}
			_tintDemo = Player.m_localPlayer.StartCoroutine(TintDemo(num));
			Console.instance.Print($"> Cycling {DemoTints.Length} armor tints every {num:0.##}s; 'settint demo' again to stop");
		}
		else if (args.Length >= 5 && args[1].Equals("shift", StringComparison.OrdinalIgnoreCase) && TryParseFloat(args[2], out value) && TryParseFloat(args[3], out value2) && TryParseFloat(args[4], out value3))
		{
			Apply(new ArmorTintInfo
			{
				Hue = value,
				Saturation = value2,
				Value = value3
			});
		}
		else if (args.Length >= 2 && TryParseColor(args[1], out color))
		{
			ArmorTintInfo armorTintInfo = new ArmorTintInfo
			{
				Color = color
			};
			if (args.Length >= 3 && TryParseFloat(args[2], out var value4))
			{
				armorTintInfo.Strength = Mathf.Clamp01(value4);
			}
			if (args.Length >= 4 && TryParseFloat(args[3], out var value5))
			{
				armorTintInfo.Value = Mathf.Clamp(value5, -1f, 1f);
			}
			Apply(armorTintInfo);
		}
		else
		{
			ArmorTintInfo armorTintInfo2 = SetArmorTint.Override;
			Console.instance.Print((armorTintInfo2 == null) ? "> No armor tint preview active" : ("> Armor tint preview: " + Describe(armorTintInfo2)));
			Console.instance.Print("> usage: settint <#rrggbb> [strength 0-1] [value -1..1] | settint shift <hue> <saturation> <value> | settint demo [seconds] | settint off");
		}
	}

	private static void Apply(ArmorTintInfo tint)
	{
		StopTintDemo();
		SetArmorTint.SetOverride(tint);
		Console.instance.Print("> Armor tint preview: " + Describe(tint));
	}

	private static bool TryParseFloat(string text, out float value)
	{
		return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
	}

	private static bool TryParseColor(string text, out string color)
	{
		color = (text.StartsWith("#") ? text : ("#" + text));
		Color color2;
		return ColorUtility.TryParseHtmlString(color, out color2);
	}

	private static IEnumerator TintDemo(float interval)
	{
		int index = 0;
		while (Player.m_localPlayer != null)
		{
			ArmorTintInfo armorTintInfo = DemoTints[index];
			SetArmorTint.SetOverride(armorTintInfo);
			Console.instance.Print($"> tint {index + 1}/{DemoTints.Length}: {Describe(armorTintInfo)}");
			index = (index + 1) % DemoTints.Length;
			yield return new WaitForSeconds(interval);
		}
		_tintDemo = null;
	}

	private static void StopTintDemo()
	{
		if (_tintDemo != null && Player.m_localPlayer != null)
		{
			Player.m_localPlayer.StopCoroutine(_tintDemo);
		}
		_tintDemo = null;
	}

	private static string Describe(ArmorTintInfo tint)
	{
		List<string> list = new List<string>();
		if (!string.IsNullOrEmpty(tint.Color))
		{
			list.Add("\"Color\": \"" + tint.Color + "\"");
			if (!Mathf.Approximately(tint.Strength, 1f))
			{
				list.Add("\"Strength\": " + f(tint.Strength));
			}
		}
		if (tint.Hue != 0f)
		{
			list.Add("\"Hue\": " + f(tint.Hue));
		}
		if (tint.Saturation != 0f)
		{
			list.Add("\"Saturation\": " + f(tint.Saturation));
		}
		if (tint.Value != 0f)
		{
			list.Add("\"Value\": " + f(tint.Value));
		}
		return "{ " + string.Join(", ", list) + " }";
		static string f(float x)
		{
			return x.ToString("0.##", CultureInfo.InvariantCulture);
		}
	}

	private static List<string> GetSetTintOptions(string[] args)
	{
		return args.Length switch
		{
			2 => new List<string>(9) { "off", "demo", "shift", "#3FA34D", "#2E7D32", "#1E5BB8", "#C62828", "#6A1B9A", "#FFD54F" },
			3 => new List<string>(4) { "1", "0.8", "0.6", "0.4" },
			4 => new List<string>(4) { "0", "0.1", "-0.1", "-0.2" },
			_ => new List<string>(),
		};
	}

	private static void TestFishingLuck(Terminal.ConsoleEventArgs args)
	{
		float num = args.TryParameterFloat(1, 25f);
		int num2 = Mathf.Max(1, args.TryParameterInt(2, 10000));
		List<KeyValuePair<string, float>> list = LuckWhileFishing.ResolveTable();
		if (list.Count == 0)
		{
			args.Context.PrintError("> No fishing treasure entries resolved (is ObjectDB loaded?)");
			return;
		}
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		Dictionary<string, long> dictionary2 = new Dictionary<string, long>();
		int num3 = 0;
		for (int i = 0; i < num2; i++)
		{
			if (LuckWhileFishing.TryRollTreasure(num, out var prefabName, out var amount))
			{
				dictionary.TryGetValue(prefabName, out var value);
				dictionary[prefabName] = value + 1;
				dictionary2.TryGetValue(prefabName, out var value2);
				dictionary2[prefabName] = value2 + amount;
			}
			else
			{
				num3++;
			}
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append($"> Fishing Luck Test: value {num:0.##}, {num2} samples, triple chance {LuckWhileFishing.GetTripleChance():0.##}%\n");
		stringBuilder.Append("Item");
		stringBuilder.Append($"<pos={200}>Threshold");
		stringBuilder.Append($"<pos={300}>Share");
		stringBuilder.Append($"<pos={420}>Avg Amount\n");
		stringBuilder.Append("=========================================================================\n");
		foreach (KeyValuePair<string, float> item in list)
		{
			dictionary.TryGetValue(item.Key, out var value3);
			dictionary2.TryGetValue(item.Key, out var value4);
			stringBuilder.Append(item.Key);
			stringBuilder.Append($"<pos={200}>{item.Value:0.##}");
			stringBuilder.Append($"<pos={300}>{(float)value3 / (float)num2:0.##%}");
			stringBuilder.Append(string.Format("<pos={0}>{1}", 420, (value3 > 0) ? ((float)value4 / (float)value3).ToString("0.##") : "-"));
			stringBuilder.Append((value3 == 0) ? "   (dropped)\n" : "\n");
		}
		if (num3 > 0)
		{
			stringBuilder.Append($"\nNo treasure: {(float)num3 / (float)num2:0.##%} (floor above every entry)\n");
		}
		args.Context.PrintInfo(stringBuilder.ToString());
	}

	private static void TestLuck(Terminal.ConsoleEventArgs args)
	{
		string text = args.GetString(1, "Greydwarf");
		float num = args.TryParameterFloat(2);
		KeyValuePair<string, List<LootTable>> lootTableOrDefault = LootRoller.GetLootTableOrDefault(text);
		if (lootTableOrDefault.Value == null || lootTableOrDefault.Value.Count == 0)
		{
			args.Context.PrintError("> no loot table found for '" + text + "'");
			return;
		}
		LootDrop[] lootForLevel = LootRoller.GetLootForLevel(lootTableOrDefault.Value[0], 1);
		if (lootForLevel == null || lootForLevel.Length == 0)
		{
			args.Context.PrintError("> loot table '" + lootTableOrDefault.Key + "' has no level 1 loot");
			return;
		}
		LootDrop lootDrop = lootForLevel[0];
		lootDrop = LootRoller.ResolveLootDrop(lootDrop);
		if (lootDrop == null) return;
		if (lootDrop.Rarity == null)
		{
			lootDrop.Rarity = LootRoller.GetSingleRarityWeights(ItemRarity.Magic);
			args.Context.PrintError($"No rarity table was found for {lootTableOrDefault.Value[0]} using default: 100% Magic");
		}
		Dictionary<ItemRarity, float> rarityWeights = LootRoller.GetRarityWeights(lootDrop.Rarity, 0f);
		Dictionary<ItemRarity, float> rarityWeights2 = LootRoller.GetRarityWeights(lootDrop.Rarity, num);
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append($"> Luck Test: {lootTableOrDefault.Key}, {num}\n");
		stringBuilder.Append("Rarity");
		stringBuilder.Append($"<pos={140}>Base");
		stringBuilder.Append($"<pos={230}>%");
		stringBuilder.Append($"<pos={320}>Luck");
		stringBuilder.Append($"<pos={410}>%");
		stringBuilder.Append($"<pos={500}>Diff");
		stringBuilder.Append($"<pos={590}>Factor\n");
		stringBuilder.Append("=========================================================================\n");
		float num2 = rarityWeights.Sum((KeyValuePair<ItemRarity, float> x) => x.Value);
		float num3 = rarityWeights2.Sum((KeyValuePair<ItemRarity, float> x) => x.Value);
		for (int num4 = 0; num4 < Rarities.Count; num4++)
		{
			ItemRarity itemRarity = (ItemRarity)num4;
			string rarityColor = EpicLoot.GetRarityColor(itemRarity);
			float num5 = rarityWeights[itemRarity];
			float num6 = rarityWeights2[itemRarity];
			float num7 = num5 / num2;
			float num8 = num6 / num3;
			stringBuilder.Append($"<color={rarityColor}>{itemRarity}");
			stringBuilder.Append($"<pos={140}>{num5:0.##}");
			stringBuilder.Append($"<pos={230}>{num7:0.##%}");
			stringBuilder.Append($"<pos={320}>{num6:0.##}");
			stringBuilder.Append($"<pos={410}>{num8:0.##%}");
			stringBuilder.Append($"<pos={500}>{num8 - num7:+0.##%;-0.##%;0%}");
			stringBuilder.Append(string.Format("<pos={0}>{1}\n", 590, (num7 > 0f) ? (num8 / num7).ToString("0.##") : "0"));
			stringBuilder.Append("</color>");
		}
		args.Context.PrintInfo(stringBuilder.ToString());
	}

	private static List<string> GetTestLuckOptions(string[] args)
	{
		if (args.Length == 2)
		{
			return GetCreatureNames();
		}
		return new List<string>();
	}

	private static void ToggleAlwaysDrop(Terminal.ConsoleEventArgs args)
	{
		EpicLoot.AlwaysDropCheat = !EpicLoot.AlwaysDropCheat;
		args.Context.PrintInfo($"> Always Drop: {EpicLoot.AlwaysDropCheat}");
	}

	private static void ToggleCheatGating(Terminal.ConsoleEventArgs args)
	{
		LootRoller.CheatDisableGating = !LootRoller.CheatDisableGating;
		args.Context.PrintInfo($"> Disable gating for magic item drops: {LootRoller.CheatDisableGating}");
	}

	private static void PrintGlobalKeys(Terminal.ConsoleEventArgs args)
	{
		if (ZoneSystem.instance != null)
		{
			args.Context.PrintInfo("> Print Global Keys:");
			{
				foreach (string globalKey in ZoneSystem.instance.GetGlobalKeys())
				{
					args.Context.PrintInfo("> " + globalKey);
				}
				return;
			}
		}
		args.Context.PrintError("> ZoneSystem is not available");
	}

	private static void DebugLuck(Terminal.ConsoleEventArgs args)
	{
		List<Player> s_players = Player.s_players;
		if (s_players == null)
		{
			return;
		}
		args.Context.PrintInfo($"> DebugLuckFactor ({s_players.Count} players)");
		int num = 0;
		foreach (Player item in s_players)
		{
			args.Context.PrintInfo(string.Format("{0}: {1}: {2}", num++, item?.GetPlayerName(), ((Character)item)?.m_nview?.GetZDO()?.GetFloat("el-luck")));
		}
	}

	private static void DebugTooltip(Terminal.ConsoleEventArgs args)
	{
		WriteTooltips(args, vanilla: false);
	}

	private static void DebugVanillaTooltip(Terminal.ConsoleEventArgs args)
	{
		WriteTooltips(args, vanilla: true);
	}

	private static void WriteTooltips(Terminal.ConsoleEventArgs args, bool vanilla)
	{
		bool details = args.Length > 1 && args[1].Equals("details", StringComparison.OrdinalIgnoreCase);
		string text = GenerateTooltipTest.GenerateInventoryTooltips(vanilla, details);
		if (text == null)
		{
			args.Context.PrintError("> no local player");
		}
		else
		{
			args.Context.PrintInfo("> item tooltips written to disk at: " + text);
		}
	}

	private static void CheckStackQuality(Terminal.ConsoleEventArgs args)
	{
		args.Context.PrintInfo("CheckStackQuality");
		if (ObjectDB.instance == null)
		{
			args.Context.PrintWarning("> ObjectDB is null");
			return;
		}
		int num = 0;
		for (int i = 0; i < ObjectDB.instance.m_items.Count; i++)
		{
			if (ObjectDB.instance.m_items[i].TryGetComponent<ItemDrop>(out var component))
			{
				ItemDrop.ItemData itemData = component.m_itemData;
				if (itemData.m_shared.m_maxStackSize > 1 && itemData.m_shared.m_maxQuality > 1)
				{
					num++;
					args.Context.PrintInfo("> " + component.name);
				}
			}
		}
		if (num == 0)
		{
			args.Context.PrintError("> (none)");
		}
	}

	private static void Help(Terminal.ConsoleEventArgs args)
	{
		foreach (KeyValuePair<string, Command> command in _commands)
		{
			if (!command.Value.hideFromHelp)
			{
				args.Context.AddString("<color=#60A5FA>" + command.Key + " - " + command.Value.Description + "</color>");
			}
		}
	}

	private static bool TryGetCaretArgument(Terminal terminal, out string word, out List<string> options)
	{
		word = string.Empty;
		options = new List<string>();
		GuiInputField guiInputField = ((terminal == null) ? null : terminal.m_input);
		if (guiInputField == null)
		{
			return false;
		}
		string text = guiInputField.text;
		string[] array = text.Split(new char[1] { ' ' });
		if (array.Length < 2)
		{
			return false;
		}
		string text2 = ((terminal.m_tabPrefix == '\0') ? array[0] : array[0].Substring(1));
		if (text2.Length == 0 || !_commands.TryGetValue(text2, out var value))
		{
			return false;
		}
		int num = guiInputField.caretPosition;
		if (num < 0)
		{
			num = 0;
		}
		if (num > text.Length)
		{
			num = text.Length;
		}
		int num2 = array.Length - 1;
		int num3 = 0;
		for (int i = 0; i < array.Length; i++)
		{
			if (num <= num3 + array[i].Length)
			{
				num2 = i;
				break;
			}
			num3 += array[i].Length + 1;
		}
		word = ((num2 == 0) ? string.Empty : array[num2]);
		options = value.GetTabOptions(array, num2);
		return true;
	}

	private static List<string> GetValidMagicItemNames()
	{
		if (ObjectDB.instance == null)
		{
			return _tempAllItemNames;
		}
		if (_tempAllItemNames.Count <= 0 || Time.time - lastAllItemNameTime > 60f)
		{
			_tempAllItemNames.Clear();
			_tempAllItemNames.AddRange(from x in ObjectDB.instance.m_items
				where x.TryGetComponent<ItemDrop>(out var component) && EpicLoot.CanBeMagicItem(component.m_itemData)
				where x.name != "HelmetDverger" && x.name != "BeltStrength" && x.name != "Wishbone"
				select x.name);
			lastAllItemNameTime = Time.time;
		}
		return _tempAllItemNames;
	}

	private static List<string> GetCreatureNames()
	{
		if (ZNetScene.instance == null)
		{
			return _tempAllCreatureNames;
		}
		if (_tempAllCreatureNames.Count <= 0 || Time.time - lastCreatureNameTime > 600f)
		{
			_tempAllCreatureNames.Clear();
			_tempAllCreatureNames.AddRange(from p in ZNetScene.instance.m_prefabs
				where p.GetComponent<Character>()
				select p.name);
			lastCreatureNameTime = Time.time;
		}
		return _tempAllCreatureNames;
	}

	private static void PrintInfo(this Terminal terminal, string msg)
	{
		terminal.Print("#34D399", msg);
	}

	private static void PrintWarning(this Terminal terminal, string msg)
	{
		terminal.Print("#FBBF24", msg);
	}

	private static void PrintError(this Terminal terminal, string msg)
	{
		terminal.Print("#F87171", msg);
	}

	private static void PrintDebug(this Terminal terminal, string msg)
	{
		terminal.Print("#60A5FA", msg);
	}

	private static void Print(this Terminal terminal, string hex, string msg)
	{
		if (!(terminal == null))
		{
			terminal.AddString("<color=" + hex + ">" + msg + "</color>");
		}
	}

	private static string GetString(this Terminal.ConsoleEventArgs args, int index, string defaultValue = "")
	{
		return args.Args.GetString(index, defaultValue);
	}

	private static string GetString(this string[] args, int index, string defaultValue = "")
	{
		if (args.Length < index + 1)
		{
			return defaultValue;
		}
		return args[index];
	}

	private static float[] GetRarityTable(string rarityName)
	{
		if (Enum.TryParse<ItemRarity>(rarityName, ignoreCase: true, out var result))
		{
			return LootRoller.GetSingleRarityWeights(result);
		}
		float[] array = new float[Rarities.Count];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = 1f;
		}
		return array;
	}
}
