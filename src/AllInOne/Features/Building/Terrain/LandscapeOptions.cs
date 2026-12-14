using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BepInEx.Configuration;
using System.Reflection;

namespace AllInOne.TerrainTools;

internal static partial class LandscapeSettings
{
	private static readonly Dictionary<ConfigDefinition, string> legacy = new();
	private static IDictionary<ConfigDefinition, string> current;

	// The old Jötunn section numbers changed over time. Match the section title and key.
	private static void ReadLegacy()
	{
		string path = Path.Combine(Path.GetDirectoryName(Settings.File.ConfigFilePath), LandscapeTools.PluginGUID + ".cfg");
		if (!File.Exists(path)) return;
		try
		{
			var orphans = typeof(ConfigFile).GetProperty("OrphanedEntries", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
			current = orphans.GetValue(Settings.File) as IDictionary<ConfigDefinition, string>;
			if (current == null) return;
			var source = new ConfigFile(path, false) { SaveOnConfigSet = false };
			var values = (IDictionary<ConfigDefinition, string>)orphans.GetValue(source);
			int Order(ConfigDefinition key) => int.TryParse(Regex.Match(key.Section, @"^\d+").Value, out int order) ? order : -1;
			foreach (var pair in values.OrderBy(item => Order(item.Key)))
			{
				string section = Regex.Replace(pair.Key.Section, @"^\d+\s*-\s*", "");
				legacy[new ConfigDefinition(section, pair.Key.Key)] = pair.Value;
			}
		}
		catch (Exception ex)
		{
			AllInOnePlugin.Log.LogWarning(Loc.T("Settings.Could_not_read_legacy_Dirty_Hoe_settings") + ex.Message);
		}
	}

	private static ConfigEntry<T> Bind<T>(string section, string key, T value, string group, string label, string help,
		bool local = false, AcceptableValueBase range = null)
	{
		string target = "DirtyHoe - " + section;
		var definition = Settings.Definition(target, key);
		if (current != null && !current.ContainsKey(definition) && legacy.TryGetValue(new ConfigDefinition(section, key), out var old))
			current.Add(definition, old);
		var entry = Settings.Module(target, key, value, group, label, help, local, range);
		if (!local) entry.SettingChanged += (_, _) => LandscapeTools.Invalidate();
		return entry;
	}
}

// Scrolling is a tool input. It never changes the shared rules or writes server values to disk.
internal sealed class BrushChoice<T> where T : struct
{
	private readonly ConfigEntry<T> setting;
	private T? selected;
	internal ConfigDescription Description => setting.Description;
	internal T Value
	{
		get => selected ?? setting.Value;
		set => selected = Description.AcceptableValues is { } range ? (T)range.Clamp(value) : value;
	}

	private BrushChoice(ConfigEntry<T> entry)
	{
		setting = entry;
		entry.SettingChanged += (_, _) => selected = null;
		LandscapeTools.SessionEnded += () => selected = null;
	}

	public static implicit operator BrushChoice<T>(ConfigEntry<T> entry) => new(entry);
}
