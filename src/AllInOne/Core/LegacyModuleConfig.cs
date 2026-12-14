using System;
using System.Collections.Generic;
using System.Globalization;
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
		Read("org.bepinex.plugins.network", "Network");
		Read("valheimmods.ValPerfPatcher", "CommunityPatch", "ValPerfPatcher");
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

		void Read(string id, string module, string migration = null)
		{
			try
			{
				var path = Path.Combine(Path.GetDirectoryName(file.ConfigFilePath), id + ".cfg");
				// BepInEx keeps unbound entries on Save. Mark a successful read in the
				// same file as the imported values so partial presets still inherit missing keys.
				var marker = new ConfigDefinition("AllInOne.Migrations", migration ?? module);
				// A 47.0 installation already consumed the old files. Only seed the
				// newly supported settings on that upgrade, never restore deleted keys.
				var visuals = new ConfigDefinition("AllInOne.Migrations", marker.Key + ".47.1");
				bool additional = saved.ContainsKey(marker);
				if (additional && (module != "CommunityPatch" || saved.ContainsKey(visuals))) return;
				if (!File.Exists(path)) return;
				var legacy = new ConfigFile(path, false) { SaveOnConfigSet = false };
				if (property.GetValue(legacy) is not IDictionary<ConfigDefinition, string> entries) return;
				foreach (var row in entries)
				{
					var key = row.Key;
					if (additional && !CommunityPatch.Rules.AddedIn471(id, key)) continue;
					string section = module + " - " + key.Section;
					// Both plugins reduced navigation pressure. The dedicated performance option
					// is read first and takes precedence when both files have this switch.
					if (id == "MidnightsFX.ValheimCommunityPatch" && key.Section == "Fixes - Correctness" &&
						key.Key == "Fix Pathfinding Link Limit")
					{
						var links = new ConfigDefinition("CommunityPatch - Fixes", "Base game: free unused path-finding tiles sooner near the link limit");
						if (!imported.ContainsKey(links)) imported.Add(links, row.Value);
						continue;
					}
					if (module == "Encyclopedia")
					{
						// VNEI had no master switch. Its old file must not enable the optional module.
						if (key.Key == "Enabled" || key.Section is not ("General" or "Hotkeys" or "UI" or "Visual" or "Cheating")) continue;
						section = module;
					}
					string value = row.Value;
					if (module == "Network")
					{
						if (value.Equals("On", StringComparison.OrdinalIgnoreCase)) value = "true";
						else if (value.Equals("Off", StringComparison.OrdinalIgnoreCase)) value = "false";
					}
					if (module == "ItemStacks")
					{
						string target = (key.Section, key.Key) switch
						{
							("ItemStacks.ItemStackSize", "enabled") => "BigStacks",
								("ItemStacks.ItemMultipliers", "stack_size_multiplier") => "StackSizeMultiplier",
								("ItemStacks.ItemWeight", "enabled") => "ItemWeightRules",
								("ItemStacks.ItemMultipliers", "weight_multiplier") => "ItemWeightMultiplier",
								_ => null
						};
						if (target == "StackSizeMultiplier" && float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture,
							out float multiplier) && multiplier == 0f)
						{
							// ItemStacks rounds zero to a cap of one. AllInOne reserves zero for its original fixed-cap mode.
							value = "0.00001";
						}
						if (target != null) imported[new ConfigDefinition("9. Inventory", target)] = value;
						continue;
					}
					imported[new ConfigDefinition(section, key.Key)] = value;
				}
				if (!additional) completed.Add(marker);
				if (module == "CommunityPatch") completed.Add(visuals);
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
