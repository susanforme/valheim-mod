using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader;

internal static class ConfigSections
{
	private sealed class Node
	{
		internal string Title = string.Empty;

		internal Node? Parent;

		internal bool Open;

		internal int Level;

		internal ConfigurationManagerAttributes Attributes;

		internal bool Visible
		{
			get
			{
				if (Parent != null)
				{
					if (Parent.Open)
					{
						return Parent.Visible;
					}
					return false;
				}
				return true;
			}
		}
	}

	private const string OfficialGuid = "com.bepis.bepinex.configurationmanager";

	private const string ShudnalGuid = "_shudnal.ConfigurationManager";

	private const string HeaderSection = "Config manager headers";

	private static readonly List<(ConfigurationManagerAttributes Attributes, Node Group)> Entries = new List<(ConfigurationManagerAttributes, Node)>();

	private static readonly List<Node> Nodes = new List<Node>();

	private static MonoBehaviour? manager;

	private static MethodInfo? rebuild;

	private static PropertyInfo? search;

	private static bool changed;

	private static bool searching;

	internal static void Start(ConfigFile config)
	{
		try
		{
			Fold(config);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Config: the folding headers are off: " + ex.Message);
			ShowAll();
			manager = null;
		}
		try
		{
			Sort(config);
			SettingText.Refresh(config);
		}
		catch (Exception ex2)
		{
			Plugin.Log.LogWarning("Config: the sections could not be put in order: " + ex2.Message);
		}
	}

	private static void Sort(ConfigFile config)
	{
		if (!(AccessTools.Property(typeof(ConfigFile), "Entries")?.GetValue(config, null) is Dictionary<ConfigDefinition, ConfigEntryBase> dictionary))
		{
			return;
		}
		List<string> order = ConfigLayout.Order().ToList();
		List<KeyValuePair<ConfigDefinition, ConfigEntryBase>> list = dictionary.OrderBy((KeyValuePair<ConfigDefinition, ConfigEntryBase> pair) => Rank(pair.Key)).ToList();
		dictionary.Clear();
		foreach (KeyValuePair<ConfigDefinition, ConfigEntryBase> item in list)
		{
			dictionary.Add(item.Key, item.Value);
		}
		int Rank(ConfigDefinition d)
		{
			if (d.Section == "Config manager headers" && d.Key == "Content Settings")
			{
				return -1;
			}
			int num = order.IndexOf((d.Section == "Config manager headers") ? d.Key : d.Section);
			if (num >= 0)
			{
				return num;
			}
			return order.Count;
		}
	}

	private static void Fold(ConfigFile config)
	{
		if (Chainloader.PluginInfos.ContainsKey("_shudnal.ConfigurationManager") || !Chainloader.PluginInfos.TryGetValue("com.bepis.bepinex.configurationmanager", out var value) || value.Instance == null)
		{
			return;
		}
		Type type = value.Instance.GetType();
		Type type2 = type.Assembly.GetType("ConfigurationManager.SettingFieldDrawer");
		if (type2 == null || type2.GetMethods(AccessTools.all).Any((MethodInfo method) => method.Name == "DrawCollapsibleCategoryHeader"))
		{
			return;
		}
		rebuild = AccessTools.Method(type, "BuildSettingList");
		search = AccessTools.Property(type, "SearchString");
		if (rebuild == null)
		{
			return;
		}
		manager = value.Instance;
		List<ConfigEntryBase> bound = (from key in config.Keys.ToList()
			select config[key]).ToList();
		int order = 100000;
		Node parent = Header("Content Settings", "Rules and rewards of the mod's activities: tasks, cargo, dungeons, contracts, garden and sea.", null, 0);
		string[] array = new string[7] { "Settings - Hunting tasks", "Settings - Cargo", "Settings - Dungeon", "Settings - Contracts", "Settings - PathOfValheim EXP", "Settings - RootAndRemedies", "Settings - Sea Content" };
		foreach (string text in array)
		{
			Node node = Header(text, ConfigLayout.About(text), parent, 1);
			Rows(text, node);
			if (!(text != "Settings - Hunting tasks"))
			{
				Node parent2 = Header("Tasks", "Kill counts of the hunting tasks, by biome.", node, 2);
				string[] biomes = ConfigLayout.Biomes;
				foreach (string text2 in biomes)
				{
					string section = ConfigLayout.Tasks(text2);
					Rows(section, Header("Tasks " + text2, ConfigLayout.About(section), parent2, 3));
				}
			}
		}
		array = new string[3] { "General Settings", "Visual", "Progression" };
		foreach (string text3 in array)
		{
			string about = ConfigLayout.About(text3);
			ConfigRows.NoAbout(config.Bind("Config manager headers", text3, defaultValue: false, new ConfigDescription(about, null, new ConfigurationManagerAttributes
			{
				Category = text3,
				Order = 100000,
				HideSettingName = true,
				HideDefaultButton = true,
				CustomDrawer = (ConfigEntryBase _) =>
				{
					ConfigRows.About(about);
				}
			})));
		}
		ConfigRows.Start(config, type);
		Node Header(string title, string text4, Node? parent3, int indent)
		{
			Node node2 = new Node
			{
				Title = title,
				Parent = parent3
			};
			Nodes.Add(node2);
			node2.Attributes = new ConfigurationManagerAttributes
			{
				Category = string.Empty,
				Order = order--,
				HideSettingName = true,
				HideDefaultButton = true,
				Browsable = node2.Visible,
				CustomDrawer = (ConfigEntryBase _) =>
				{
					DrawHeader(node2, text4, indent);
				}
			};
			ConfigRows.Indent(config.Bind("Config manager headers", title, defaultValue: false, new ConfigDescription(text4, null, node2.Attributes)), indent * 20);
			node2.Level = indent;
			return node2;
		}
		void Rows(string text4, Node group)
		{
			foreach (var item2 in (from e in bound
				where e.Definition.Section == text4
				select (Entry: e, Attributes: e.Description.Tags.OfType<ConfigurationManagerAttributes>().FirstOrDefault()) into r
				where r.Attributes != null
				orderby r.Attributes.Order.GetValueOrDefault() descending
				select r).ThenBy(((ConfigEntryBase Entry, ConfigurationManagerAttributes Attributes) r) => r.Entry.Definition.Key, StringComparer.CurrentCulture))
			{
				ConfigurationManagerAttributes item = item2.Attributes;
				item.Category = string.Empty;
				item.Order = order--;
				item.Browsable = group.Open && group.Visible;
				Entries.Add((item, group));
				ConfigRows.Indent(item2.Entry, (group.Level + 1) * 20);
			}
		}
	}

	private static void DrawHeader(Node node, string about, int indent)
	{
		if (indent > 0)
		{
			GUILayout.Space(indent * 20);
		}
		if (GUILayout.Button(new GUIContent((node.Open ? "[-]  " : "[+]  ") + SettingText.Section(node.Title), Tr.T(about)), ConfigRows.Header(indent), GUILayout.ExpandWidth(expand: true)))
		{
			node.Open = !node.Open;
			changed = true;
		}
	}

	private static void Apply(bool all)
	{
		foreach (Node node in Nodes)
		{
			node.Attributes.Browsable = all || node.Visible;
		}
		foreach (var entry in Entries)
		{
			entry.Attributes.Browsable = all || (entry.Group.Open && entry.Group.Visible);
		}
	}

	private static void ShowAll()
	{
		Apply(all: true);
	}

	internal static void Update()
	{
		if (manager == null || rebuild == null)
		{
			return;
		}
		bool flag = !string.IsNullOrEmpty(search?.GetValue(manager, null) as string);
		if (!changed && flag == searching)
		{
			return;
		}
		changed = false;
		searching = flag;
		try
		{
			Apply(searching);
			rebuild.Invoke(manager, null);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Config: the folding headers stopped: " + ex.Message);
			ShowAll();
			manager = null;
		}
	}
}
