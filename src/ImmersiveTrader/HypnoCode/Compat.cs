using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;

namespace HypnoCode;

internal static class Compat
{
	internal enum Kind
	{
		CompatMode,
		Info,
		Option,
		Resolved
	}

	internal sealed class Known
	{
		public string Guid;

		public string TypeName;

		public string Name;

		public Kind Kind;

		public Dictionary<string, string> Does;

		public Dictionary<string, string> Toggle;
	}

	private const string Backpack = "the backpack's rows and its portal/ship dock follow SeneaL's layout, and the inventory is saved around SeneaL's own saving (no items lost at a save)";

	private const string BackpackSlots = "the backpack's rows go right after the player's own rows, before Extra Slots' special slots";

	private const string BackpackArchery = "the backpack's row goes above Better Archery's quiver rows, and the portal/ship dock leaves the quiver where it is";

	internal static readonly Known[] Table = new Known[7]
	{
		new Known
		{
			Guid = "seneaL.valheim.ui",
			Name = "SeneaL UI",
			Kind = Kind.CompatMode,
			Does = new Dictionary<string, string>
			{
				{ "COAH", "the backpack's rows and its portal/ship dock follow SeneaL's layout, and the inventory is saved around SeneaL's own saving (no items lost at a save)" },
				{ "AdvancedBackpacks", "the backpack's rows and its portal/ship dock follow SeneaL's layout, and the inventory is saved around SeneaL's own saving (no items lost at a save)" }
			},
			Toggle = new Dictionary<string, string>
			{
				{ "COAH", "SeneaLUI" },
				{ "AdvancedBackpacks", "SeneaLUI" }
			}
		},
		new Known
		{
			Guid = "seneaL.valheim.api",
			Name = "SeneaL API",
			Kind = Kind.Info,
			Does = new Dictionary<string, string> { { "ImmersiveTrader", "the Quest Log gets a tab in SeneaL's character window" } },
			Toggle = new Dictionary<string, string> { { "ImmersiveTrader", "SeneaLQuestLogTab" } }
		},
		new Known
		{
			Guid = "shudnal.ExtraSlots",
			Name = "Extra Slots",
			Kind = Kind.CompatMode,
			Does = new Dictionary<string, string>
			{
				{ "COAH", "the backpack's rows go right after the player's own rows, before Extra Slots' special slots" },
				{ "AdvancedBackpacks", "the backpack's rows go right after the player's own rows, before Extra Slots' special slots" }
			},
			Toggle = new Dictionary<string, string>
			{
				{ "COAH", "ExtraSlots" },
				{ "AdvancedBackpacks", "ExtraSlots" }
			}
		},
		new Known
		{
			Guid = "ishid4.mods.betterarchery",
			Name = "Better Archery",
			Kind = Kind.CompatMode,
			Does = new Dictionary<string, string>
			{
				{ "COAH", "the backpack's row goes above Better Archery's quiver rows, and the portal/ship dock leaves the quiver where it is" },
				{ "AdvancedBackpacks", "the backpack's row goes above Better Archery's quiver rows, and the portal/ship dock leaves the quiver where it is" }
			},
			Toggle = new Dictionary<string, string>
			{
				{ "COAH", "BetterArchery" },
				{ "AdvancedBackpacks", "BetterArchery" }
			}
		},
		new Known
		{
			TypeName = "ValheimProfessions.ProfessionManager",
			Name = "ValheimProfessions",
			Kind = Kind.Option,
			Does = new Dictionary<string, string> { { "ImmersiveTrader", "traders, boards and caravans turn away a player with a profession when [Compatibility] BlockPlayersWithProfession is on" } },
			Toggle = new Dictionary<string, string> { { "ImmersiveTrader", "BlockPlayersWithProfession" } }
		},
		new Known
		{
			Guid = "goldenrevolver.quick_stack_store",
			Name = "Quick Stack Store",
			Kind = Kind.Info,
			Does = new Dictionary<string, string> { { "SortByQoL", "works with it: when it refreshes the crafting list, the sorting and the filters are applied again" } }
		},
		new Known
		{
			Guid = "p0kahontazz.coah",
			Name = "Children of the Ancient Heart",
			Kind = Kind.Resolved,
			Does = new Dictionary<string, string>
			{
				{ "AdvancedBackpacks", "Advanced Backpacks is switched off (COAH has the same backpacks); the Advanced Backpacks a player carries become COAH backpacks with what they hold" },
				{ "AdvancedPortal", "the Advanced Portal is no longer in the hammer (COAH's Heart Portal is the same); the ones standing keep working" }
			}
		}
	};

	private static readonly Dictionary<string, string> OurGuids = new Dictionary<string, string>
	{
		{ "ImmersiveTrader", "p0kahontazz.immersivetrader" },
		{ "COAH", "p0kahontazz.coah" },
		{ "AdvancedBackpacks", "p0kahontazz.advancedbackpacks" },
		{ "AdvancedPortal", "p0kahontazz.advancedportal" },
		{ "SortByQoL", "p0kahontazz.sortbyqol" }
	};

	internal static Type FindType(string fullName)
	{
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		foreach (Assembly assembly in assemblies)
		{
			try
			{
				Type type = assembly.GetType(fullName, throwOnError: false);
				if (type != null)
				{
					return type;
				}
			}
			catch
			{
			}
		}
		return null;
	}

	internal static bool Installed(Known known, out string version)
	{
		version = "";
		try
		{
			if (known.Guid != null)
			{
				if (!Chainloader.PluginInfos.TryGetValue(known.Guid, out var value) || value == null)
				{
					return false;
				}
				version = ((value.Metadata != null && value.Metadata.Version != null) ? value.Metadata.Version.ToString() : "");
				return true;
			}
			return known.TypeName != null && FindType(known.TypeName) != null;
		}
		catch
		{
			return false;
		}
	}

	private static string Off(Known known, string ours)
	{
		try
		{
			if (known.Toggle == null || !known.Toggle.TryGetValue(ours, out var value) || !OurGuids.TryGetValue(ours, out var value2))
			{
				return "";
			}
			if (!Chainloader.PluginInfos.TryGetValue(value2, out var value3) || value3 == null || value3.Instance == null)
			{
				return "";
			}
			ConfigFile config = value3.Instance.Config;
			ConfigDefinition key = new ConfigDefinition("Compatibility", value);
			if (config == null || !config.ContainsKey(key) || !(config[key].BoxedValue is bool))
			{
				return "";
			}
			return ((bool)config[key].BoxedValue) ? "" : (" (off: [Compatibility] " + value + " = false)");
		}
		catch
		{
			return "";
		}
	}

	internal static void Report(ManualLogSource log, string ours)
	{
		if (log == null)
		{
			return;
		}
		Known[] table = Table;
		foreach (Known known in table)
		{
			if (known.Does != null && known.Does.TryGetValue(ours, out var value) && Installed(known, out var version))
			{
				log.LogInfo("Detected " + known.Name + ((version.Length > 0) ? (" " + version) : "") + ": " + value + Off(known, ours) + ".");
			}
		}
	}

	internal static List<string> Lines()
	{
		List<string> list = new List<string>();
		Known[] table = Table;
		foreach (Known known in table)
		{
			if (Installed(known, out var version))
			{
				list.Add(known.Name + ((version.Length > 0) ? (" " + version) : "") + " (" + (known.Guid ?? known.TypeName) + ", " + known.Kind.ToString() + "): " + string.Join("; ", known.Does.Select((KeyValuePair<string, string> p) => p.Key + " - " + p.Value + Off(known, p.Key)).ToArray()));
			}
		}
		return list;
	}
}
