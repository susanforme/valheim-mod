using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne.Vehicles;

// Run before binding. BepInEx consumes these serialized values during Bind, so
// ServerSync sees the correct local baseline and F1 keeps the factory defaults.
internal static class LegacyTransportConfig
{
	internal static void Import()
	{
		ImportFile("Everything", "Portal", values =>
		{
			values.Copy<float>("Portal", "Portal Activation Distance");
			values.Copy<float>("Portal", "Sound Volume");
			values.Copy<float>("Portal", "Increase interaction hover distance by", "Portal Hover Bonus");
			values.Copy<float>("Dungeon", "Increase interaction hover distance by", "Dungeon Hover Bonus");
			values.Copy<KeyboardShortcut>("UI", "Open Configuration Hotkey");
			values.Copy<bool>("UI", "Show Welcome Message");
			values.Copy<bool>("Diagnostics", "Enable Diagnostics", "Diagnostics");
		});
		ImportFile("Carts", "Carts", values =>
		{
			values.Copy<KeyboardShortcut>("Controls", "Teleport Nearest Cart Hotkey", "Hotkey", KeyCode.C);
			values.Copy<bool>("Diagnostics", "Enable Cart Teleport Diagnostics", "Diagnostics");
		});
		ImportFile("Boats", "Boats", values =>
		{
			values.Copy<KeyboardShortcut>("Controls", "Teleport Boat Hotkey", "Hotkey", KeyCode.B);
			values.Copy<bool>("Diagnostics", "Enable Boat Teleport Diagnostics", "Diagnostics");
			values.Copy<bool>("Diagnostics", "Log Boat Teleport Destination", "Log Destination");
		});
	}

	private static void ImportFile(string plugin, string group, Action<Values> map)
	{
		string name = "odinplus.Teleport" + plugin + ".cfg";
		try
		{
			var file = Settings.File;
			string path = Path.Combine(Path.GetDirectoryName(file.ConfigFilePath), name);
			if (!File.Exists(path)) return;
			var property = typeof(ConfigFile).GetProperty("OrphanedEntries",
				BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			var original = new ConfigFile(path, false) { SaveOnConfigSet = false };
			if (property?.GetValue(original) is not IDictionary<ConfigDefinition, string> source ||
				property.GetValue(file) is not IDictionary<ConfigDefinition, string> target)
			{
				AllInOnePlugin.Log.LogWarning(Loc.T("LegacyTransportConfig.Unbound_settings_unreadable_Skipping", name));
				return;
			}
			int count = target.Count;
			var values = new Values(source, target, "Transport - " + group, name);
			// Force Server Config and the retired panel's appearance have no per-module equivalent.
			values.Copy<bool>("General", "Enable Mod");
			map(values);
			if (target.Count > count) AllInOnePlugin.Log.LogInfo(Loc.T("LegacyTransportConfig.Migrated_settings_from", name, target.Count - count));
		}
		catch (Exception error)
		{
			AllInOnePlugin.Log.LogWarning(Loc.T("LegacyTransportConfig.Cannot_migrate", name, error.Message));
		}
	}

	private sealed class Values(IDictionary<ConfigDefinition, string> source,
		IDictionary<ConfigDefinition, string> target, string group, string name)
	{
		internal void Copy<T>(string section, string key, string destination = null, KeyCode main = KeyCode.None)
		{
			var id = new ConfigDefinition(group, destination ?? key);
			if (target.ContainsKey(id) || Settings.File.ContainsKey(id) ||
				!source.TryGetValue(new ConfigDefinition(section, key), out string raw)) return;
			try
			{
				object value = TomlTypeConverter.ConvertToValue(raw, typeof(T));
				if (value is float number && (float.IsNaN(number) || float.IsInfinity(number)))
					throw new FormatException(Loc.T("LegacyTransportConfig.Value_must_be_finite"));
				if (value is KeyboardShortcut shortcut)
				{
					if (shortcut.MainKey == KeyCode.None && raw.Length != 0 &&
						!string.Equals(raw, "None", StringComparison.OrdinalIgnoreCase))
						throw new FormatException(Loc.T("LegacyTransportConfig.Invalid_shortcut"));
					// Early versions serialized the stock modifier as the main key.
					if (main != KeyCode.None && shortcut.MainKey == KeyCode.LeftShift &&
						shortcut.Modifiers.SequenceEqual(new[] { main }))
						value = new KeyboardShortcut(main, KeyCode.LeftShift);
				}
				target.Add(id, TomlTypeConverter.ConvertToString(value, typeof(T)));
			}
			catch (Exception error)
			{
				AllInOnePlugin.Log.LogWarning(Loc.T("LegacyTransportConfig.Skipping", name, section, key, error.Message));
			}
		}
	}
}
