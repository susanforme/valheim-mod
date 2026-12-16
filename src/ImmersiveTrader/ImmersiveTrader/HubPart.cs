using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx.Configuration;
using HarmonyLib;
using HypnoCode;
using ImmersiveTrader.Armor;
using Jotunn.Managers;

namespace ImmersiveTrader;

internal static class HubPart
{
	private const string Name = "Immersive Trader";

	private const string JukiSection = "Juki";

	private const string FoldingHeaders = "Config manager headers";

	internal static void Register()
	{
		HubConsole.Register("p0kahontazz.immersivetrader", "Immersive Trader", Plugin.ModVersion);
		HubSettings.Register("p0kahontazz.immersivetrader", "Immersive Trader", Categories, Locked, Note, () =>
		{
			Jotunn_("CacheConfigurationValues");
		}, () =>
		{
			Jotunn_("SynchronizeChangedConfig");
		});
		ModReport.Top.Add(Report);
	}

	internal static string Armour()
	{
		return $"armour {ArmorSelfCheck.PiecesGood}/{ArmorSelfCheck.Pieces} weapons {ArmorSelfCheck.WeaponsGood}/{ArmorSelfCheck.WeaponCount} {ArmorSelfCheck.Failed}";
	}

	private static string N(int number)
	{
		return number.ToString().PadLeft(3);
	}

	private static (List<object[]> Rows, bool Missing) Table(WorldCheck.Report rep)
	{
		List<object[]> rows = new List<object[]>();
		bool missing = false;
		Row("Items", "Items");
		Row("Quest items", "Quest items");
		if (Broken("Quests") || !rep.Counts.TryGetValue("Quests", out (int, int) value))
		{
			Add("Quests", "check failed", all: false);
		}
		else
		{
			rep.Counts.TryGetValue("Traders", out (int, int) value2);
			Add("Quests", ((value.Item1 >= value.Item2) ? N(value.Item2) : (N(value.Item1) + "/" + value.Item2)) + $"  ({value2.Item1} traders)", value.Item1 >= value.Item2);
		}
		if (Broken("Dungeons") || !rep.Counts.TryGetValue("Dungeons", out (int, int) value3) || !rep.Counts.TryGetValue("Registered", out (int, int) value4))
		{
			Add("Dungeons", "check failed", all: false);
		}
		else
		{
			Add("Dungeons", ((value3.Item1 >= value3.Item2) ? N(value3.Item2) : (N(value3.Item1) + "/" + value3.Item2)) + $"  (registered {value4.Item1}/{value4.Item2})", value3.Item1 >= value3.Item2 && value4.Item1 >= value4.Item2);
		}
		Row("Camps", "Camps");
		if (rep.Counts.TryGetValue("Legendary spots", out (int, int) value5))
		{
			Add("Legendary spots", N(value5.Item1) + "/" + value5.Item2, value5.Item1 >= 10);
		}
		else if (Broken("Camps"))
		{
			Add("Legendary spots", "check failed", all: false);
		}
		else
		{
			Neutral("Legendary spots", "server only");
		}
		if (ArmorSelfCheck.Failed)
		{
			Add("Armour sets", "check failed", all: false);
			Add("Weapons", "check failed", all: false);
		}
		else
		{
			if (ArmorSelfCheck.Pieces == 0)
			{
				Neutral("Armour sets", "n/a");
			}
			else
			{
				Add("Armour sets", N(ArmorSelfCheck.PiecesGood) + "/" + ArmorSelfCheck.Pieces, ArmorSelfCheck.PiecesGood >= ArmorSelfCheck.Pieces);
			}
			if (ArmorSelfCheck.WeaponCount == 0)
			{
				Neutral("Weapons", "n/a");
			}
			else
			{
				Add("Weapons", N(ArmorSelfCheck.WeaponsGood) + "/" + ArmorSelfCheck.WeaponCount, ArmorSelfCheck.WeaponsGood >= ArmorSelfCheck.WeaponCount);
			}
		}
		Row("Recipes", "Recipes");
		Row("Food", "Food");
		if (Broken("Garden") || !rep.Counts.TryGetValue("Garden", out (int, int) value6) || !rep.Counts.TryGetValue("Garden pieces", out (int, int) value7))
		{
			Add("Garden", "check failed", all: false);
		}
		else
		{
			bool flag = value6.Item1 >= value6.Item2 && value7.Item1 >= value7.Item2;
			Add("Garden", flag ? $"{N(value6.Item2)} items, {value7.Item2} pieces" : $"{N(value6.Item1)}/{value6.Item2} items, {value7.Item1}/{value7.Item2} pieces", flag);
		}
		Row("Ships", "Ships");
		Row("Scrolls", "Scrolls");
		return (Rows: rows, Missing: missing);
		void Add(string label, string text, bool all)
		{
			rows.Add(new object[3]
			{
				label,
				text,
				(!all) ? 1 : 0
			});
			if (!all)
			{
				missing = true;
			}
		}
		bool Broken(string section)
		{
			if (!rep.Failed.Contains(section))
			{
				return rep.Problems.Any((string p) => p.StartsWith(section + ":", StringComparison.Ordinal) && p.IndexOf("check itself failed", StringComparison.Ordinal) >= 0);
			}
			return true;
		}
		void Neutral(string label, string text)
		{
			rows.Add(new object[3] { label, text, 2 });
		}
		void Row(string label, string section)
		{
			(int, int) value8;
			if (Broken(section))
			{
				Add(label, "check failed", all: false);
			}
			else if (!rep.Counts.TryGetValue(label, out value8))
			{
				Neutral(label, "n/a");
			}
			else
			{
				Add(label, N(value8.Item1) + "/" + value8.Item2, value8.Item1 >= value8.Item2);
			}
		}
	}

	internal static void Loaded(WorldCheck.Report rep)
	{
		var (rows, flag) = Table(rep);
		if (flag)
		{
			try
			{
				ModReport.WriteCommon();
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("Hypnogoogic-report.txt could not be written: " + ex.Message);
			}
		}
		HubConsole.Report("p0kahontazz.immersivetrader", rows, flag);
	}

	private static void Report(StringBuilder sb)
	{
		sb.AppendLine("--- Immersive Trader " + Plugin.ModVersion + ": what is loaded, missing or possibly broken ---");
		WorldCheck.Report last = WorldCheck.Last;
		if (last == null)
		{
			sb.AppendLine("(not counted yet: no world was entered, or the world is not ready)");
			sb.AppendLine();
			return;
		}
		var (list, flag) = Table(last);
		foreach (object[] item in list)
		{
			sb.AppendLine(((string)item[0]).PadRight(16) + (string)item[1] + (((int)item[2] == 1) ? "   <-- not all" : ""));
		}
		sb.AppendLine(flag ? "SOMETHING IS MISSING." : "Nothing is missing.");
		List<string> list2 = last.Problems.Concat(ArmorSelfCheck.Wrong).Concat(from f in WorldCheck.SeenWhilePlaying()
			select "Run time: " + f).Distinct()
			.ToList();
		foreach (string item2 in list2)
		{
			sb.AppendLine(item2);
		}
		if (flag || list2.Count > 0)
		{
			sb.AppendLine();
			sb.AppendLine("Other mods at the places where content is put into the game (their mod, class and method):");
			ModReport.Patchers(sb, new MethodBase[5]
			{
				AccessTools.Method(typeof(ObjectDB), "Awake"),
				AccessTools.Method(typeof(ObjectDB), "CopyOtherDB"),
				AccessTools.Method(typeof(ObjectDB), "UpdateRegisters"),
				AccessTools.Method(typeof(ZNetScene), "Awake"),
				AccessTools.Method(typeof(ZoneSystem), "SetupLocations")
			});
		}
		sb.AppendLine();
	}

	private static int Order(ConfigEntryBase entry)
	{
		ConfigDescription description = entry.Description;
		int? num;
		if (description == null)
		{
			num = null;
		}
		else
		{
			object[] tags = description.Tags;
			num = ((tags == null) ? ((int?)null) : tags.OfType<ConfigurationManagerAttributes>().FirstOrDefault()?.Order);
		}
		int? num2 = num;
		return num2.GetValueOrDefault();
	}

	private static List<object[]> Categories()
	{
		List<object[]> categories = new List<object[]>();
		ConfigFile config = Plugin.SettingsFile;
		if (config == null)
		{
			return categories;
		}
		List<ConfigEntryBase> bound = (from key in config.Keys.ToList()
			select config[key] into e
			where e.Definition.Section != "Config manager headers"
			select e).ToList();
		HashSet<ConfigEntryBase> used = new HashSet<ConfigEntryBase>();
		Category("Hunting tasks", (List<object> items) =>
		{
			Take(items, "Settings - Hunting tasks");
			string[] biomes = ConfigLayout.Biomes;
			foreach (string text in biomes)
			{
				Take(items, ConfigLayout.Tasks(text), "Tasks " + text);
			}
		});
		Category("Cargo", (List<object> items) =>
		{
			Take(items, "Settings - Cargo");
		});
		Category("Dungeon", (List<object> items) =>
		{
			Take(items, "Settings - Dungeon");
		});
		Category("Contracts", (List<object> items) =>
		{
			Take(items, "Settings - Contracts");
		});
		Category("PathOfValheim EXP", (List<object> items) =>
		{
			Take(items, "Settings - PathOfValheim EXP");
		});
		Category("RootAndRemedies", (List<object> items) =>
		{
			Take(items, "Settings - RootAndRemedies");
		});
		Category("Sea Content", (List<object> items) =>
		{
			Take(items, "Settings - Sea Content");
		});
		HashSet<string> named = new HashSet<string>(ConfigLayout.Order(), StringComparer.Ordinal);
		List<string> others = (from s in bound.Select((ConfigEntryBase e) => e.Definition.Section).Distinct()
			where !named.Contains(s)
			select s).ToList();
		Category("General Settings", (List<object> items) =>
		{
			Take(items, "General Settings");
			foreach (string item in others)
			{
				Take(items, item, (item == "Juki") ? "Juki" : item);
			}
		});
		Category("Visual", (List<object> items) =>
		{
			Take(items, "Visual");
		});
		Category("Progression", (List<object> items) =>
		{
			Take(items, "Progression");
		});
		return categories;
		void Category(string title, Action<List<object>> fill)
		{
			List<object> list = new List<object>();
			fill(list);
			if (list.Count > 0)
			{
				categories.Add(new object[2] { title, list });
			}
		}
		void Take(List<object> items, string section, string? heading = null)
		{
			List<ConfigEntryBase> list = bound.Where((ConfigEntryBase e) => e.Definition.Section == section && !used.Contains(e)).OrderByDescending(Order).ThenBy((ConfigEntryBase e) => e.Definition.Key, StringComparer.CurrentCulture)
				.ToList();
			if (list.Count == 0)
			{
				return;
			}
			if (heading != null)
			{
				items.Add(heading);
			}
			foreach (ConfigEntryBase item2 in list)
			{
				items.Add(item2);
				used.Add(item2);
			}
		}
	}

	private static bool Locked(ConfigEntryBase entry)
	{
		ConfigDescription description = entry.Description;
		if (description != null)
		{
			object[] tags = description.Tags;
			if (((tags != null) ? new bool?(tags.OfType<ConfigurationManagerAttributes>().Any((ConfigurationManagerAttributes a) => a.IsAdminOnly)) : ((bool?)null)) == true)
			{
				if (ZNet.instance == null || ZNet.instance.IsServer())
				{
					return false;
				}
				return !SynchronizationManager.Instance.PlayerIsAdmin;
			}
		}
		return false;
	}

	private static string? Note(ConfigEntryBase entry)
	{
		List<string> list = new List<string>();
		if (entry.Definition.Section == "Settings - Sea Content" && !entry.Definition.Key.StartsWith("PiratesWith", StringComparison.Ordinal))
		{
			list.Add("Takes effect after a restart.");
		}
		if (Locked(entry))
		{
			list.Add("(Set by the server: only its administrator can change it.)");
		}
		if (list.Count <= 0)
		{
			return null;
		}
		return string.Join(" ", list);
	}

	private static void Jotunn_(string method)
	{
		if (ZNet.instance == null)
		{
			return;
		}
		try
		{
			AccessTools.Method(typeof(SynchronizationManager), method)?.Invoke(SynchronizationManager.Instance, null);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Settings: the change may not have reached the server (" + method + "): " + ex.Message);
		}
	}
}
