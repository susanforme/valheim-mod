using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx.Configuration;

namespace AllInOne;

// Seed only registered keys, before File.Bind reads its saved value. Never overwrite an
// existing AllInOne setting, including a preset explicitly supplied by the installer.
internal static class LegacyModuleConfig
{
	private static readonly Dictionary<ConfigDefinition, string> imported = new();
	private static readonly List<ConfigDefinition> completed = new();
	private static IDictionary<ConfigDefinition, string> saved;

	internal static void Begin(ConfigFile file)
	{
		completed.Clear();
		imported.Clear();
		var property = typeof(ConfigFile).GetProperty("OrphanedEntries",
			BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		saved = property?.GetValue(file) as IDictionary<ConfigDefinition, string>;
		if (saved == null) return;
		Read("ishid4.mods.betterarchery", "BetterArchery");
		Read("Azumatt.Hooked", "Hooked");
		Read("MidnightsFX.ImpactfulSkills", "ImpactfulSkills");
		Read("balrond.astafaraios.BalrondExtraSkills", "BalrondExtraSkills");
		Read("shudnal.LongshipUpgrades", "LongshipUpgrades");
		Read("vapok.mods.adventurebackpacks", "AdventureBackpacks");
		Read("shudnal.ExtraSlots", "ExtraSlots");
		Read("shudnal.MyLittleUI", "LittleUI");
		Read("com.maxsch.valheim.vnei", "Encyclopedia");

		void Read(string id, string module)
		{
			try
			{
				var path = Path.Combine(Path.GetDirectoryName(file.ConfigFilePath), id + ".cfg");
				// BepInEx keeps unbound entries on Save. Mark a successful read in the
				// same file as the imported values so partial presets still inherit missing keys.
				var marker = new ConfigDefinition("AllInOne.Migrations", module);
				if (saved.ContainsKey(marker) || !File.Exists(path)) return;
				var legacy = new ConfigFile(path, false) { SaveOnConfigSet = false };
				if (property.GetValue(legacy) is not IDictionary<ConfigDefinition, string> entries) return;
				foreach (var row in entries)
				{
					var key = row.Key;
					string section = module + " - " + key.Section;
					if (module == "Encyclopedia")
					{
						// VNEI had no master switch. Its old file must not enable the optional module.
						if (key.Key == "Enabled" || key.Section is not ("General" or "Hotkeys" or "UI" or "Visual" or "Cheating")) continue;
						section = module;
					}
					imported[new ConfigDefinition(section, key.Key)] = row.Value;
				}
				completed.Add(marker);
			}
			catch (Exception error)
			{
				AllInOnePlugin.Log.LogWarning(Loc.T("LegacyModuleConfig.Could_not_import_settings_for_Keeping_pack", id, error.Message));
			}
		}
	}

	internal static void Seed<T>(string section, string key, AcceptableValueBase range)
	{
		if (saved == null) return;
		bool legacyEnum = typeof(T) == typeof(RecipePins.PinModule.PinLayoutMode) || typeof(T) == typeof(VNEI.Plugin.InputButtonWrapper);
		bool localChoice = (section, key) is ("0. Menu", "TopicFilter") or ("BuildMenu - Display", "Default Sort Mode");
		if (!localChoice && !legacyEnum && imported.Count == 0) return;
		var definition = new ConfigDefinition(section, key);
		if (imported.TryGetValue(definition, out var value) && !saved.ContainsKey(definition))
			saved.Add(definition, value);

		// Earlier versions serialized translated enum names. Convert before BepInEx parses them.
		if (!saved.TryGetValue(definition, out value)) return;
		if (localChoice && range is AcceptableValueList<string> list)
			saved[definition] = Loc.TranslateChoice(value, list.AcceptableValues);
		if (!legacyEnum) return;
		foreach (string name in Enum.GetNames(typeof(T)))
			if (Loc.MatchesLegacyLabel(typeof(T).Name + "." + name, value))
			{
				saved[definition] = name;
				break;
			}
	}

	internal static bool HasValue(string section, string key)
	{
		var id = new ConfigDefinition(section, key);
		if (saved == null || !saved.TryGetValue(id, out var value)) return false;
		if (!string.IsNullOrWhiteSpace(value)) return true;
		saved.Remove(id); // An interrupted import is retried at startup.
		return false;
	}
	internal static void End()
	{
		foreach (var marker in completed) saved[marker] = "1";
		completed.Clear();
		imported.Clear();
		saved = null;
	}
}
