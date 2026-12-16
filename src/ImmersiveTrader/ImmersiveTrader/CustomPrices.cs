using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader;

internal static class CustomPrices
{
	internal const string FileName = "ImmersiveTrader.Prices.txt";

	private const int MaxPrice = 100000;

	private static readonly IReadOnlyDictionary<string, int> None = new Dictionary<string, int>();

	private static IReadOnlyDictionary<string, int> _local = None;

	private static IReadOnlyDictionary<string, int> _synced = None;

	private static bool _localLoaded;

	private static DateTime _stamp;

	private static float _nextCheck;

	internal static string FilePath => Path.Combine(Paths.ConfigPath, "ImmersiveTrader.Prices.txt");

	internal static List<string> Problems { get; private set; } = new List<string>();

	internal static IReadOnlyDictionary<string, int> Active
	{
		get
		{
			if (ZNet.instance != null && !ZNet.instance.IsServer())
			{
				return _synced;
			}
			EnsureLoaded();
			return _local;
		}
	}

	internal static string KeyOf(string traderId, string item)
	{
		return traderId + "|" + item;
	}

	internal static void ResetSynced()
	{
		_synced = None;
	}

	internal static void SetSynced(Dictionary<string, int> prices)
	{
		object synced;
		if (prices.Count != 0)
		{
			synced = prices;
		}
		else
		{
			synced = None;
		}
		_synced = (IReadOnlyDictionary<string, int>)synced;
		Plugin.Log.LogDebug($"Custom prices: the server sent {prices.Count} new price(s).");
	}

	private static void EnsureLoaded()
	{
		if (_localLoaded)
		{
			return;
		}
		_localLoaded = true;
		try
		{
			if (!File.Exists(FilePath))
			{
				Directory.CreateDirectory(Paths.ConfigPath);
				File.WriteAllText(FilePath, Template(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Custom prices: could not create ImmersiveTrader.Prices.txt: " + ex.Message);
		}
		Reload();
	}

	private static void Reload()
	{
		Problems = new List<string>();
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		try
		{
			if (File.Exists(FilePath))
			{
				_stamp = File.GetLastWriteTimeUtc(FilePath);
				dictionary = Parse(File.ReadAllLines(FilePath), Problems);
			}
		}
		catch (Exception ex)
		{
			Problems.Add("The file could not be read: " + ex.Message);
		}
		foreach (string problem in Problems)
		{
			Plugin.Log.LogWarning("Custom prices: " + problem);
		}
		IReadOnlyDictionary<string, int> local;
		if (dictionary.Count != 0)
		{
			IReadOnlyDictionary<string, int> readOnlyDictionary = dictionary;
			local = readOnlyDictionary;
		}
		else
		{
			local = None;
		}
		_local = local;
		if (dictionary.Count > 0)
		{
			WorldCheck.ConfigNote(string.Format("Custom prices: {0} new price(s) read from {1}.", dictionary.Count, "ImmersiveTrader.Prices.txt"));
		}
	}

	internal static bool Tick()
	{
		if (ZNet.instance == null || !ZNet.instance.IsServer() || !_localLoaded)
		{
			return false;
		}
		if (Time.unscaledTime < _nextCheck)
		{
			return false;
		}
		_nextCheck = Time.unscaledTime + 3f;
		try
		{
			// Removing the file also removes its rules. Publish the empty
			// snapshot once, then watch for the file to be recreated.
			if (!File.Exists(FilePath))
			{
				if (_stamp == default) return false;
				_stamp = default;
			}
			else if (File.GetLastWriteTimeUtc(FilePath) == _stamp) return false;
		}
		catch (Exception)
		{
			return false;
		}
		Reload();
		return true;
	}

	private static string Key(string text)
	{
		return new string(text.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
	}

	internal static Dictionary<string, int> Parse(IEnumerable<string> lines, List<string> problems)
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		int num = 0;
		foreach (string line in lines)
		{
			num++;
			string text = line.Trim();
			if (text.Length == 0 || text.StartsWith("#"))
			{
				continue;
			}
			string text2 = $"line {num}";
			string[] f = (from x in text.Split('|')
				select x.Trim()).ToArray();
			if (f.Length != 3)
			{
				problems.Add($"{text2}: needs 3 fields separated by | (trader | item | price), found {f.Length}: \"{text}\"");
				continue;
			}
			TraderDefinition trader = TraderRegistry.Traders.FirstOrDefault((TraderDefinition t) => Key(t.Id) == Key(f[0]) || Key(t.Name) == Key(f[0]));
			if (trader == null)
			{
				problems.Add(text2 + ": unknown trader \"" + f[0] + "\". Use one of: " + string.Join(", ", TraderRegistry.Traders.Select((TraderDefinition t) => t.Id)) + ".");
				continue;
			}
			TraderOfferDefinition traderOfferDefinition = TraderShopRegistry.BaseOffers.FirstOrDefault((TraderOfferDefinition o) => o.TraderId == trader.Id && Key(o.ItemPrefab) == Key(f[1]));
			if (traderOfferDefinition == null)
			{
				problems.Add(text2 + ": " + trader.Name + " does not sell \"" + f[1] + "\" by default (see the list at the bottom of this file). Items you added yourself get their price in ImmersiveTrader.CustomStock.txt.");
				continue;
			}
			if (!int.TryParse(f[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) || result < 1 || result > 100000)
			{
				problems.Add($"{text2}: the price must be a whole number of coins from 1 to {100000} (found \"{f[2]}\").");
				continue;
			}
			string key = KeyOf(trader.Id, traderOfferDefinition.ItemPrefab);
			if (dictionary.ContainsKey(key))
			{
				problems.Add(text2 + ": " + trader.Name + " / " + traderOfferDefinition.ItemPrefab + " is already listed above, this line is ignored.");
			}
			else
			{
				dictionary[key] = result;
			}
		}
		return dictionary;
	}

	private static string Template()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("# ImmersiveTrader - your own prices for what the traders sell");
		stringBuilder.AppendLine("#");
		stringBuilder.AppendLine("# Changes the price of an item that a trader already sells by default.");
		stringBuilder.AppendLine("# One item per line, fields separated by the | sign:");
		stringBuilder.AppendLine("#");
		stringBuilder.AppendLine("#     trader | item | price");
		stringBuilder.AppendLine("#");
		stringBuilder.AppendLine("#   trader   the trader's id or name from the list at the bottom of this file");
		stringBuilder.AppendLine("#   item     the item's name exactly as it is in the list at the bottom of this file");
		stringBuilder.AppendLine("#   price    coins for one purchase, 1 to 100000");
		stringBuilder.AppendLine("#");
		stringBuilder.AppendLine("# Example (remove the # at the start of the line to use it):");
		stringBuilder.AppendLine("#   midka | Honey | 20");
		stringBuilder.AppendLine("#");
		stringBuilder.AppendLine("# How it works:");
		stringBuilder.AppendLine("#  - Only the price changes: the amount, the reputation level and the rest of the offer stay as they are.");
		stringBuilder.AppendLine("#  - MULTIPLAYER: only the SERVER's file counts. Players do not need this file: the server sends the prices when they join,");
		stringBuilder.AppendLine("#    and again to everybody a few seconds after you save a change, so no restart is needed.");
		stringBuilder.AppendLine("#  - A line that cannot be used is skipped. The reason is written to BepInEx/LogOutput.log (look for \"Custom prices\")");
		stringBuilder.AppendLine("#    and listed by the console command:  it stock");
		stringBuilder.AppendLine("#  - Items you added yourself (ImmersiveTrader.CustomStock.txt) get their price in that file.");
		stringBuilder.AppendLine("#");
		stringBuilder.AppendLine("# What the traders sell now (trader - item: price in coins):");
		foreach (TraderDefinition trader in TraderRegistry.Traders)
		{
			List<TraderOfferDefinition> list = TraderShopRegistry.BaseOffers.Where((TraderOfferDefinition o) => o.TraderId == trader.Id).ToList();
			if (list.Count == 0)
			{
				continue;
			}
			stringBuilder.AppendLine("#   " + trader.Id + " (" + trader.Name + ", " + trader.Biome + ")");
			foreach (TraderOfferDefinition item in list)
			{
				stringBuilder.AppendLine($"#       {item.ItemPrefab}: {item.Price}");
			}
		}
		stringBuilder.AppendLine();
		return stringBuilder.ToString();
	}

	internal static IEnumerable<string> Report()
	{
		yield return "Custom prices file: " + FilePath;
		IReadOnlyDictionary<string, int> active = Active;
		yield return $"{active.Count} new price(s) in force" + ((ZNet.instance != null && !ZNet.instance.IsServer()) ? " (the server's list)." : ".");
		foreach (KeyValuePair<string, int> item in active)
		{
			yield return $"  {item.Key.Replace('|', ' ')}: {item.Value} coins";
		}
		foreach (string problem in Problems)
		{
			yield return "  PROBLEM " + problem;
		}
	}
}
