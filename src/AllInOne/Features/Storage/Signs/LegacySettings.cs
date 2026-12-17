using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne.Signs;

// Seed unbound values before Settings.Module registers local baselines. Leave
// both legacy files untouched, and never overwrite a value in the new file.
internal static class LegacySettings
{
	internal static void Import()
	{
		Read("ZenDragon.ZenSign.cfg", false);
		Read("ZenDragon.ZenUseItem.cfg", true);
	}

	private static void Read(string filename, bool useItem)
	{
		try
		{
			var current = Settings.File;
			var path = Path.Combine(Path.GetDirectoryName(current.ConfigFilePath), filename);
			if (!File.Exists(path)) return;
			var old = new ConfigFile(path, false) { SaveOnConfigSet = false };
			var entries = typeof(ConfigFile).GetProperty("OrphanedEntries", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
			if (entries?.GetValue(old) is not IDictionary<ConfigDefinition, string> source ||
				entries.GetValue(current) is not IDictionary<ConfigDefinition, string> target)
			{
				AllInOnePlugin.Log.LogWarning(string.Format("Cannot read old settings in {0}.", filename));
				return;
			}

			void Copy<T>(string section, string key, string newKey = null, Func<string, string> convert = null)
			{
				string group = (useItem ? "UseItem - " : "Signs - ") + section;
				var id = Settings.Definition(group, newKey ?? key);
				if (target.ContainsKey(id) || current.ContainsKey(id) ||
					!source.TryGetValue(new ConfigDefinition(section, key), out var text)) return;
				try
				{
					var value = TomlTypeConverter.ConvertToValue(convert == null ? text : convert(text), typeof(T));
					if (value is float number && (float.IsNaN(number) || float.IsInfinity(number))) throw new FormatException();
					target.Add(id, TomlTypeConverter.ConvertToString(value, typeof(T)));
				}
				catch (Exception error) { AllInOnePlugin.Log.LogWarning(string.Format("Skipping {1} in {0}. {2}", filename, key, error.Message)); }
			}

			if (useItem)
			{
				Copy<KeyboardShortcut>("General", "Inventory - Use Item");
				Copy<KeyCode>("General", "Hotbar - Modifier Key", convert: v =>
					v == "LeftAlt" && QuickSlotsConflict() ? "LeftShift" : v);
				Copy<bool>("General", "Hotbar - Hide Numbers");
				return;
			}
			Copy<float>("General", "Sign Search Radius");
			Copy<Color>("General", "Sign Text Color");
			Copy<string>("General", "Ignored Items");
			Copy<string>("General", "Ignored Pieces");
			Copy<float>("General", "Highlight Duration");
			Copy<bool>("General", "Stackable Items Only");
			Copy<bool>("General", "Item Display Style", "Show Icons", v => (v == "Icons").ToString());
			Copy<string>("General", "Static Resource Pieces");
			Copy<string>("Crafting", "Crafting Requirements");
			Copy<string>("Crafting", "Crafting Station", convert: v => v switch
			{
				"Workbench" => "piece_workbench", "Forge" => "forge", "Stonecutter" => "piece_stonecutter",
				"Cauldron" => "piece_cauldron", "ArtisanTable" => "piece_artisanstation", "BlackForge" => "blackforge",
				"GaldrTable" => "piece_magetable", "MeadKetill" => "piece_MeadCauldron", "FoodPreparationTable" => "piece_preptable",
				_ => v
			});
			Copy<float>("Fuel", "Fuel Search Range");
			Copy<bool>("Input", "No Rich Text Tags");
			Copy<bool>("Input", "Inventory Search");
			Copy<KeyCode>("Input", "Inventory Search - Keyboard/Mouse", "Inventory Search Key");
			Copy<KeyCode>("Input", "Search Result - Focus Camera Toggle", "Focus Camera Toggle");
			Copy<bool>("Input", "Search Result - Focus Camera Default", "Focus Camera");
		}
		catch (Exception error) { AllInOnePlugin.Log.LogWarning(string.Format("Cannot migrate {0}. {1}", filename, error.Message)); }
	}

	private static bool QuickSlotsConflict() => AllInOnePlugin.QuickSlotsEnabled?.Value == true &&
		AllInOnePlugin.QuickSlotModifier?.Value.MainKey == KeyCode.LeftAlt;
}
