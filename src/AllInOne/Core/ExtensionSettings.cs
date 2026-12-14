using System;
using System.Collections.Generic;
using System.IO;

using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne;

internal static class ExtensionSettings
{
	internal static AllInOnePlugin Host { get; private set; }
	private static readonly BetterArchery.BetterArchery Bow = new();
	private static readonly AdventureBackpacks.AdventureBackpacks Bags = new();
	private static readonly LongshipUpgrades.LongshipUpgrades Ship = new();

	internal static void Initialize(AllInOnePlugin host)
	{
		Host = host;
		CommunityPatch.WorldBudget.Reset();
		WorldSpawns.Initialize();
		Bow.Initialize();
		new Hooked.HookedPlugin().Initialize();
		Ship.Initialize();
		Bags.Initialize();
		BalrondExtraSkills.BesBootstrap.Start(host, AllInOnePlugin.Log);
		new ImpactfulSkills.ImpactfulSkills().Initialize();
	}

	internal static void Tick()
	{
		Bow.Tick();
		Bags.Tick();
	}

	internal static void Shutdown()
	{
		BalrondExtraSkills.BesBootstrap.Stop();
		Ship.Shutdown();
		Bags.Shutdown();
		Bow.Shutdown();
		CommunityPatch.PackAssets.Reset();
		Host = null;
	}

	internal static bool OwnPatches(Type type) =>
		type.Namespace is "BalrondExtraSkills" or "BalrondExtraSkills.Compatibility" or "Hooked.Framework"
		|| type.Namespace?.StartsWith("Vapok.", StringComparison.Ordinal) == true;

	internal static bool ServerPatch(Type type) => type == typeof(WorldSpawns) || type == typeof(ClearWorldSpawns) || type.Namespace is
		"AllInOne.CommunityPatch" or "AllInOne.Networking" or "LongshipUpgrades" or "AdventureBackpacks.Patches" or "AdventureBackpacks.Features"
		or "ImpactfulSkills.patches" or "ImpactfulSkills.modules" or "Hooked.Fishing"
		|| type == typeof(BetterArchery.ObjectDB_Awake_Patch)
		|| type == typeof(BetterArchery.ObjectDB_CopyOtherDB_Patch)
		|| type == typeof(BetterArchery.ZNetScene_Awake_Patch)
		|| type == typeof(BetterArchery.Patches);

	internal static ConfigEntry<T> Archery<T>(string section, string key, T defaultValue, string description) =>
		Bind("BetterArchery", section, key, defaultValue, null,
			typeof(T) == typeof(KeyboardShortcut) || typeof(T) == typeof(KeyCode)
			|| key.StartsWith("Change Quiver Model", StringComparison.Ordinal)
			|| key is "Enable Crosshair" or "Enable Bow Crosshair" or "Enable Bow Zoom SFX" or "Set Debug Log Level");

	internal static ConfigEntry<T> Bind<T>(string module, string section, string key, T value, AcceptableValueBase range = null, bool local = false)
	{
		// Defaults from the pack, below user overrides and values seeded from the old files.
		object preset = (module, section, key) switch
		{
			("ImpactfulSkills", "Hauling", "EnableHauling") => false,
			("BalrondExtraSkills", "16 - BES - Sailing", "Enabled") => false,
			("BalrondExtraSkills", "17 - BES - Taming", "Enabled") => false,
			("BalrondExtraSkills", "31 - Vanilla - Wood Cutting", "Additional Chop Damage") => false,
			("BalrondExtraSkills", "31 - Vanilla - Wood Cutting", "Virtual Chop") => false,
			("BalrondExtraSkills", "31 - Vanilla - Wood Cutting", "Additional Seed Return") => false,
			("BalrondExtraSkills", "33 - Vanilla - Farming & Foraging", "Farming Enhancements") => false,
			("LongshipUpgrades", "Container", "Upgrade - Lvl 1 - Container Width") => 8,
			("LongshipUpgrades", "Container", "Upgrade - Lvl 1 - Recipe") => "ElderBark:15,Silver:4,Obsidian:8",
			("LongshipUpgrades", "Container", "Upgrade - Lvl 2 - Container Height") => 5,
			("LongshipUpgrades", "Container", "Upgrade - Lvl 2 - Recipe") => "BlackMetal:15,YggdrasilWood:15,FineWood:15",
			("LongshipUpgrades", "Hull", "Upgrade - Lvl 1 - Health") => 2250,
			("LongshipUpgrades", "Hull", "Upgrade - Lvl 1 - Recipe") => "FineWood:15,BlackMetal:8,Raspberry:2,Blueberries:2,Coal:2",
			("LongshipUpgrades", "Hull", "Upgrade - Lvl 2 - Health") => 3000,
			("LongshipUpgrades", "Hull", "Upgrade - Lvl 2 - Recipe") => "CeramicPlate:15,Tar:15,YggdrasilWood:15,IronNails:38",
			("LongshipUpgrades", "Mast", "Recipe") => "RoundLog:2,IronNails:8,FineWood:3,Raspberry:2,Blueberries:2,Coal:2",
			("LongshipUpgrades", "Lantern", "Recipe") => "SurtlingCore:2,BronzeNails:8,FineWood:5,Chain:1",
			("LongshipUpgrades", "Tent", "Recipe") => "JuteRed:2,LoxPelt:2,LinenThread:5,RoundLog:2",
			("LongshipUpgrades", "Wisp torch", "Recipe") => "YggdrasilWood:8,Wisp:4,Eitr:4",
			("LongshipUpgrades", "Turrets", "Recipe") => "BlackMetal:11,YggdrasilWood:11,MechanicalSpring:4",
			("LongshipUpgrades", "Map table", "Recipe") => "FineWood:8,Bronze:2,LeatherScraps:4,Raspberry:3",
			_ => null
		};
		if (preset is T match) value = match;
		string group = module + "." + section;
		string id = group + "." + key;
		string name = Loc.T(id + ".name");
		string help = Loc.T(id + ".help");
		string title = Loc.T(group + ".group");
		if (name == id + ".name")
		{
			name = Loc.T("extensions.custom", key);
			help = Loc.T("extensions.customHelp", key);
		}
		if (title == group + ".group") title = Loc.T("extensions.group", module, section);
		return Settings.Module(module + " - " + section, key, value, title, name, help, local, range);
	}

	// Keep config sections stable across languages. This lookup uses the original file IDs.
	internal static string BagSection(string text)
	{
		int token = text.IndexOf('$');
		if (token < 0) return text;
		string id = text.Substring(token + 1) switch
		{
			"vapok_mod_item_backpack_meadows" => "Satchel",
			"vapok_mod_item_backpack_blackforest" => "Rugged Backpack",
			"vapok_mod_item_backpack_swamp" => "Bloodbag Wetpack",
			"vapok_mod_item_backpack_mountains" => "Arctic Sherpa Pack",
			"vapok_mod_item_backpack_plains" => "Lox Hide Knappsack",
			"vapok_mod_item_backpack_mistlands" => "Explorers Wisppack",
			"vapok_mod_item_backpack_ashlands" => "Cinderward Pack",
			"vapok_mod_item_backpack_deepnorth" => "Frostbound Haversack",
			"vapok_mod_item_rugged_backpack" => "Old Rugged Backpack",
			"vapok_mod_item_arctic_backpack" => "Old Arctic Backpack",
			_ => text.Substring(token + 1)
		};
		return text.Substring(0, token) + id;
	}
}

internal static class ArcheryRecipes
{
	private const string Section = "BetterArchery - Recipes";
	private const string Filename = "BetterArcheryRecipes.json";

	internal static Common.RecipesConfig Read()
	{
		using var reader = new StreamReader(typeof(ArcheryRecipes).Assembly.GetManifestResourceStream(Filename));
		string initial = Newtonsoft.Json.Linq.JObject.Parse(reader.ReadToEnd()).ToString(Newtonsoft.Json.Formatting.None);
		if (!LegacyModuleConfig.HasValue(Section, "Rules"))
		{
			try
			{
				foreach (string path in new[] {
					Path.Combine(Path.GetDirectoryName(Settings.File.ConfigFilePath), Filename),
					Path.Combine(BepInEx.Paths.PluginPath, "BetterArchery", Filename),
					Path.Combine(BepInEx.Paths.PluginPath, "ishid4-BetterArchery", Filename) })
				{
					if (!File.Exists(path)) continue;
					initial = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(path)).ToString(Newtonsoft.Json.Formatting.None);
					break;
				}
			}
			catch (Exception error)
			{
				AllInOnePlugin.Log.LogError(Loc.T("archery.recipeError", error.Message));
				initial = "";
			}
		}
		var rules = ExtensionSettings.Bind("BetterArchery", "Recipes", "Rules", initial);
		rules.SettingChanged += (_, _) => Refresh();
		BetterArchery.BetterArchery.ConfigQuiverEnabled.SettingChanged += (_, _) => Refresh();
		BetterArchery.BetterArchery.WoodenArrowEverywhereEnabled.SettingChanged += (_, _) => Refresh();
		return Parse(rules.Value);

		void Refresh()
		{
			BetterArchery.BetterArchery.Recipes = Parse(rules.Value);
			BetterArchery.BetterArchery.TryRegisterRecipes();
		}
	}

	private static Common.RecipesConfig Parse(string raw)
	{
		try
		{
			var config = Newtonsoft.Json.JsonConvert.DeserializeObject<Common.RecipesConfig>(raw);
			var names = new HashSet<string>(StringComparer.Ordinal);
			foreach (var recipe in config.recipes)
				if (string.IsNullOrWhiteSpace(recipe.name) || !names.Add(recipe.name) || string.IsNullOrWhiteSpace(recipe.item)
					|| recipe.amount < 1 || recipe.resources.Count == 0 ||
					recipe.resources.Exists(r => string.IsNullOrWhiteSpace(r.item) || r.amount < 1))
					throw new FormatException(recipe.name);
			return config;
		}
		catch (Exception error)
		{
			AllInOnePlugin.Log.LogError(Loc.T("archery.recipeError", error.Message));
			return new Common.RecipesConfig();
		}
	}
}

internal static class ArcheryAudio
{
	internal static void Load(Dictionary<string, Dictionary<string, AudioClip>> sounds)
	{
		if (Settings.Dedicated || sounds.Count > 0) return;
		foreach (string group in new[] { "inhale", "exhale" })
		{
			var clips = sounds[group] = new Dictionary<string, AudioClip>();
			for (int i = 1; i <= 3; ++i)
			{
				string name = group + "_" + i;
				using var stream = typeof(ArcheryAudio).Assembly.GetManifestResourceStream(name + ".wav");
				using var reader = new BinaryReader(stream);
				stream.Position = 12;
				while (stream.Length - stream.Position >= 8)
				{
					int chunk = reader.ReadInt32();
					int size = reader.ReadInt32();
					if (size < 0 || size > stream.Length - stream.Position) break;
					if (chunk != 0x61746164) { stream.Position += size + (size & 1); continue; }
					var samples = new float[size / 2];
					for (int j = 0; j < samples.Length; ++j) samples[j] = reader.ReadInt16() / 32768f;
					var clip = (AudioClip)typeof(AudioClip).GetMethod("Create", new[] { typeof(string), typeof(int), typeof(int), typeof(int), typeof(bool) }).Invoke(null, new object[] { name, samples.Length, 1, 44100, false });
					typeof(AudioClip).GetMethod("SetData", new[] { typeof(float[]), typeof(int) }).Invoke(clip, new object[] { samples, 0 });
					clips[name] = clip;
					break;
				}
			}
		}
	}
}
