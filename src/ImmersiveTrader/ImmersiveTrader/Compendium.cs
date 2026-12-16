using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using ImmersiveTrader.AfkTraining;
using ImmersiveTrader.Quests;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace ImmersiveTrader;

internal static class Compendium
{
	internal const string Prefix = "IT: ";

	private static readonly Dictionary<bool, List<KeyValuePair<string, string>>> Read = new Dictionary<bool, List<KeyValuePair<string, string>>>();

	private static string? mods;

	private static bool modsChinese;

	private static string WikiText(string source)
	{
		if (!Tr.Chinese) return source;
		string key = "wiki::" + source;
		string translated = Tr.T(key);
		return translated == key ? Tr.T(source) : translated;
	}

	internal static IEnumerable<KeyValuePair<string, string>> Entries()
	{
		bool chinese = Tr.Chinese;
		foreach (KeyValuePair<string, string> item in Manual())
		{
			yield return new KeyValuePair<string, string>("IT: " + item.Key, item.Value);
		}
		yield return new KeyValuePair<string, string>("IT: " + Tr.T("Mods"), Mods(chinese));
	}

	internal static IEnumerable<KeyValuePair<string, string>> Manual()
	{
		Dictionary<string, string> values = Values();
		foreach (KeyValuePair<string, string> item in Pages(Tr.Chinese))
		{
			string text = item.Value;
			foreach (KeyValuePair<string, string> item2 in values)
			{
				text = text.Replace("{" + item2.Key + "}", item2.Value);
			}
			yield return new KeyValuePair<string, string>(item.Key, text);
		}
	}

	internal static IEnumerable<KeyValuePair<string, string>> ModList()
	{
		foreach (PluginInfo item in Loaded())
		{
			string text = Description(item);
			yield return new KeyValuePair<string, string>(Plain(item.Metadata.Name), "<color=orange>" + Plain(item.Metadata.Name) + "</color>\n" + item.Metadata.Version?.ToString() + ((text.Length > 0) ? ("\n\n" + Plain(text)) : ""));
		}
	}

	private static List<PluginInfo> Loaded()
	{
		return Chainloader.PluginInfos.Values.Where((PluginInfo x) => x?.Metadata != null).OrderBy((PluginInfo x) => x.Metadata.Name, StringComparer.OrdinalIgnoreCase).ToList();
	}

	private static List<KeyValuePair<string, string>> Pages(bool chinese)
	{
		if (Read.TryGetValue(chinese, out List<KeyValuePair<string, string>> value))
		{
			return value;
		}
		List<KeyValuePair<string, string>> pages = new List<KeyValuePair<string, string>>();
		string text = "ImmersiveTrader.Wiki.wiki-en.txt";
		using (Stream stream = Packed.Open(Assembly.GetExecutingAssembly(), text))
		{
			if (stream == null)
			{
				Plugin.Log.LogWarning("Compendium: " + text + " is not in the DLL.");
			}
			else
			{
				using StreamReader streamReader = new StreamReader(stream, Encoding.UTF8);
				string title = null;
				StringBuilder body = new StringBuilder();
				for (string text2 = streamReader.ReadLine(); text2 != null; text2 = streamReader.ReadLine())
				{
					if (text2.StartsWith("== ", StringComparison.Ordinal))
					{
						Close();
						title = WikiText(text2.Substring(3).Trim());
					}
					else if (text2.StartsWith("# ", StringComparison.Ordinal))
					{
						body.Append('\n').Append("<color=orange>").Append(WikiText(text2.Substring(2).Trim()))
							.Append("</color>\n");
					}
					else if (text2.Trim().Length > 0)
					{
						body.Append(WikiText(text2.TrimEnd())).Append('\n');
					}
				}
				Close();
				void Close()
				{
					if (title != null)
					{
						pages.Add(new KeyValuePair<string, string>(title, body.ToString().TrimEnd()));
					}
					body.Length = 0;
				}
			}
		}
		Read[chinese] = pages;
		return pages;
	}

	private static Dictionary<string, string> Values()
	{
		ConfigEntry<KeyCode> questLogKey = ImmersiveTrader.Quests.Plugin.Instance.QuestLogKey;
		return new Dictionary<string, string>
		{
			["hunt_days"] = ActivitySettings.HuntingTaskLifetime.Value.ToString(),
			["hunt_cd"] = ActivitySettings.HuntingTaskCooldown.Value.ToString(),
			["hunt_max"] = ActivitySettings.HuntingTaskMaxCarried.Value.ToString(),
			["cargo_days"] = ActivitySettings.CargoLifetime.Value.ToString(),
			["cargo_cd"] = ActivitySettings.CargoCooldown.Value.ToString(),
			["cargo_max"] = ActivitySettings.CargoMaxCarried.Value.ToString(),
			["sea_days"] = ActivitySettings.SeaContractLifetime.Value.ToString(),
			["sea_cd"] = ActivitySettings.SeaContractCooldown.Value.ToString(),
			["scroll_cd"] = ActivitySettings.ScrollPurchaseCooldown.Value.ToString(),
			["crypt_cd"] = ActivitySettings.ForgottenCryptCooldown.Value.ToString(),
			["drowned_cd"] = ActivitySettings.DrownedCryptCooldown.Value.ToString(),
			["chasm_cd"] = ActivitySettings.MoltenChasmCooldown.Value.ToString(),
			["ice_cd"] = ActivitySettings.RimeguardCavesCooldown.Value.ToString(),
			["dummy_rep"] = DummyConfig.MinReputation.Value.ToString(),
			["mieteg_days"] = Plugin.MietegActiveWorldDays.Value.ToString(),
			["log_key"] = ((questLogKey == null) ? "J" : questLogKey.Value.ToString())
		};
	}

	private static string Mods(bool chinese)
	{
		if (mods != null && modsChinese == chinese)
		{
			return mods;
		}
		List<PluginInfo> list = Loaded();
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append(Tr.T("Mods loaded in this game: ")).Append(list.Count).Append('\n');
		foreach (PluginInfo item in list)
		{
			stringBuilder.Append('\n').Append("<color=orange>").Append(Plain(item.Metadata.Name))
				.Append("</color>  ")
				.Append(item.Metadata.Version)
				.Append('\n');
			string text = Description(item);
			if (text.Length > 0)
			{
				stringBuilder.Append(Plain(text)).Append('\n');
			}
		}
		modsChinese = chinese;
		return mods = stringBuilder.ToString().TrimEnd();
	}

	private static string Description(PluginInfo plugin)
	{
		try
		{
			if (string.IsNullOrEmpty(plugin.Location))
			{
				return "";
			}
			string text = Path.GetFullPath(Paths.PluginPath).TrimEnd(Path.DirectorySeparatorChar);
			DirectoryInfo directoryInfo = new FileInfo(plugin.Location).Directory;
			while (directoryInfo != null && directoryInfo.FullName.Length > text.Length && directoryInfo.FullName.StartsWith(text, StringComparison.OrdinalIgnoreCase))
			{
				string path = Path.Combine(directoryInfo.FullName, "manifest.json");
				if (File.Exists(path))
				{
					return (((string?)JObject.Parse(File.ReadAllText(path))["description"]) ?? "").Trim();
				}
				directoryInfo = directoryInfo.Parent;
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogDebug("Compendium: no description of " + plugin.Metadata.Name + ": " + ex.Message);
		}
		return "";
	}

	private static string Plain(string text)
	{
		return text.Replace("<", "(").Replace(">", ")").Replace("$", "");
	}
}
