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

internal static class CustomStock
{
	internal const string FileName = "ImmersiveTrader.CustomStock.txt";

	private const int MaxLines = 300;

	private const int MaxPrice = 100000;

	private static List<TraderOfferDefinition> _local = new List<TraderOfferDefinition>();

	private static bool _localLoaded;

	private static bool _localClean;

	private static List<TraderOfferDefinition> _synced = new List<TraderOfferDefinition>();

	private static bool _syncedClean;

	private static DateTime _stamp;

	private static float _nextCheck;

	internal static string FilePath => Path.Combine(Paths.ConfigPath, "ImmersiveTrader.CustomStock.txt");

	internal static List<string> Problems { get; private set; } = new List<string>();

	internal static IReadOnlyList<TraderOfferDefinition> Active
	{
		get
		{
			if (ZNet.instance != null && !ZNet.instance.IsServer())
			{
				if (!_syncedClean && GameReady())
				{
					_synced = Clean(_synced, "the server's custom stock", report: false);
					_syncedClean = true;
				}
				return _synced;
			}
			EnsureLoaded();
			if (!_localClean && GameReady())
			{
				_local = Clean(_local, "ImmersiveTrader.CustomStock.txt", report: true);
				_localClean = true;
			}
			return _local;
		}
	}

	private static bool GameReady()
	{
		if (ObjectDB.instance != null)
		{
			return ObjectDB.instance.GetItemPrefab("Coins") != null;
		}
		return false;
	}

	internal static void ResetSynced()
	{
		_synced = new List<TraderOfferDefinition>();
		_syncedClean = true;
	}

	internal static void SetSynced(List<TraderOfferDefinition> offers)
	{
		_synced = offers;
		_syncedClean = false;
		Plugin.Log.LogDebug($"Custom stock: the server sent {offers.Count} extra trader offer(s).");
	}

	private static void EnsureLoaded()
	{
		if (!_localLoaded)
		{
			_localLoaded = true;
			EnsureFile();
			Reload();
		}
	}

	internal static void EnsureFile()
	{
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
			Plugin.Log.LogWarning("Custom stock: could not create ImmersiveTrader.CustomStock.txt: " + ex.Message);
		}
	}

	private static void Reload()
	{
		Problems = new List<string>();
		List<TraderOfferDefinition> list = new List<TraderOfferDefinition>();
		try
		{
			if (File.Exists(FilePath))
			{
				_stamp = File.GetLastWriteTimeUtc(FilePath);
				list = Parse(File.ReadAllLines(FilePath), Problems);
			}
		}
		catch (Exception ex)
		{
			Problems.Add("The file could not be read: " + ex.Message);
		}
		foreach (string problem in Problems)
		{
			Plugin.Log.LogWarning("Custom stock: " + problem);
		}
		_local = list;
		_localClean = false;
		if (list.Count > 0)
		{
			WorldCheck.ConfigNote(string.Format("Custom stock: {0} extra trader offer(s) read from {1}.", list.Count, "ImmersiveTrader.CustomStock.txt"));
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

	internal static List<TraderOfferDefinition> Parse(IEnumerable<string> lines, List<string> problems)
	{
		List<TraderOfferDefinition> list = new List<TraderOfferDefinition>();
		HashSet<string> hashSet = new HashSet<string>(TraderShopRegistry.BaseOffers.Select((TraderOfferDefinition x) => x.TraderId + "|" + x.ItemPrefab));
		HashSet<string> hashSet2 = new HashSet<string>();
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
			if (list.Count >= 300)
			{
				problems.Add($"{text2}: skipped, at most {300} extra offers are read.");
				break;
			}
			string[] f = (from x in text.Split('|')
				select x.Trim()).ToArray();
			if (f.Length < 5 || f.Length > 6)
			{
				problems.Add($"{text2}: needs 5 or 6 fields separated by | (trader | item | price | amount | reputation level | name), found {f.Length}: \"{text}\"");
				continue;
			}
			TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition t) => Key(t.Id) == Key(f[0]) || Key(t.Name) == Key(f[0]));
			if (traderDefinition == null)
			{
				problems.Add(text2 + ": unknown trader \"" + f[0] + "\". Use one of: " + string.Join(", ", TraderRegistry.Traders.Select((TraderDefinition t) => t.Id)) + ".");
				continue;
			}
			string text3 = f[1];
			if (text3.Length == 0 || text3.Any(char.IsWhiteSpace))
			{
				problems.Add(text2 + ": the item must be the game's item name without spaces, e.g. Coal or SilverOre (found \"" + text3 + "\").");
				continue;
			}
			if (!int.TryParse(f[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) || result < 1 || result > 100000)
			{
				problems.Add($"{text2}: the price must be a whole number of coins from 1 to {100000} (found \"{f[2]}\").");
				continue;
			}
			if (!int.TryParse(f[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2) || result2 < 1 || result2 > 999)
			{
				problems.Add(text2 + ": the amount must be a whole number from 1 to 999 (found \"" + f[3] + "\").");
				continue;
			}
			if (!int.TryParse(f[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result3) || result3 < 1 || result3 > 5)
			{
				problems.Add(text2 + ": the reputation level must be 1, 2, 3, 4 or 5 (found \"" + f[4] + "\").");
				continue;
			}
			string item = traderDefinition.Id + "|" + text3;
			if (hashSet.Contains(item))
			{
				problems.Add(text2 + ": " + traderDefinition.Name + " already sells " + text3 + " by default, it cannot be added again.");
			}
			else if (!hashSet2.Add(item))
			{
				problems.Add(text2 + ": " + traderDefinition.Name + " / " + text3 + " is already listed above, this line is ignored.");
			}
			else
			{
				string label = ((f.Length == 6) ? f[5] : string.Empty);
				list.Add(new TraderOfferDefinition(traderDefinition.Id, text3, result, result2, (!traderDefinition.IsLegendary) ? traderDefinition.BiomeTier : 0, label, result3));
			}
		}
		return list;
	}

	private static List<TraderOfferDefinition> Clean(List<TraderOfferDefinition> offers, string source, bool report)
	{
		List<TraderOfferDefinition> list = new List<TraderOfferDefinition>();
		foreach (TraderOfferDefinition offer in offers)
		{
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(offer.ItemPrefab);
			ItemDrop itemDrop = ((itemPrefab != null) ? itemPrefab.GetComponent<ItemDrop>() : null);
			if (itemPrefab == null || itemDrop == null)
			{
				string text = offer.TraderId + " / " + offer.ItemPrefab + ": no such item in this game (check the name, or the mod it comes from is missing).";
				if (report)
				{
					Problems.Add(text);
				}
				Plugin.Log.LogWarning("Custom stock (" + source + "): " + text);
				continue;
			}
			int num = Math.Min(offer.Stack, Math.Max(1, itemDrop.m_itemData.m_shared.m_maxStackSize));
			if (num != offer.Stack)
			{
				string text2 = $"{offer.TraderId} / {offer.ItemPrefab}: the amount {offer.Stack} is more than fits in a stack, it is now {num}.";
				if (report)
				{
					Problems.Add(text2);
				}
				Plugin.Log.LogWarning("Custom stock (" + source + "): " + text2);
			}
			string label = (string.IsNullOrWhiteSpace(offer.Label) ? GameText.Localize(itemDrop.m_itemData.m_shared.m_name) : offer.Label);
			list.Add(offer with
			{
				Stack = num,
				Label = label
			});
		}
		return list;
	}

	private static string Template()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("# ImmersiveTrader - your own trader stock");
		stringBuilder.AppendLine("#");
		stringBuilder.AppendLine("# Add items that a trader sells on top of his normal stock.");
		stringBuilder.AppendLine("# One item per line, fields separated by the | sign:");
		stringBuilder.AppendLine("#");
		stringBuilder.AppendLine("#     trader | item | price | amount | reputation level | name");
		stringBuilder.AppendLine("#");
		stringBuilder.AppendLine("#   trader            the trader's id or name from the list at the bottom of this file");
		stringBuilder.AppendLine("#   item              the game's name of the item, without spaces: Coal, Flint, Resin, SilverOre, Honey ...");
		stringBuilder.AppendLine("#   price             coins for one purchase, 1 to 100000");
		stringBuilder.AppendLine("#   amount            how many pieces that purchase gives, 1 up to the item's stack size");
		stringBuilder.AppendLine("#   reputation level  the trader's reputation level (1 to 5) at which the item appears in his shop");
		stringBuilder.AppendLine("#   name              what the shop shows (optional; by default the item's own name)");
		stringBuilder.AppendLine("#");
		stringBuilder.AppendLine("# Examples (remove the # at the start of a line to use it):");
		stringBuilder.AppendLine("#   midka | Coal | 40 | 1 | 2");
		stringBuilder.AppendLine("#   grimvald | Flint | 15 | 10 | 1 | Flint for the camp");
		stringBuilder.AppendLine("#");
		stringBuilder.AppendLine("# How it works:");
		stringBuilder.AppendLine("#  - The item is sold like the trader's other materials: any number of times, no waiting time.");
		stringBuilder.AppendLine("#  - A player sees it once he has the reputation level you chose AND the boss before the trader's land is defeated.");
		stringBuilder.AppendLine("#  - MULTIPLAYER: only the SERVER's file counts. Players do not need this file: the server sends the list when they join,");
		stringBuilder.AppendLine("#    and again to everybody a few seconds after you save a change, so no restart is needed.");
		stringBuilder.AppendLine("#  - Items from other mods work when the players have that mod as well.");
		stringBuilder.AppendLine("#  - A line that cannot be used is skipped. The reason is written to BepInEx/LogOutput.log (look for \"Custom stock\")");
		stringBuilder.AppendLine("#    and listed by the console command:  it stock");
		stringBuilder.AppendLine("#  - An item that a trader already sells by default cannot be added to him again.");
		stringBuilder.AppendLine("#");
		stringBuilder.AppendLine("# Traders (id - name, land):");
		foreach (TraderDefinition trader in TraderRegistry.Traders)
		{
			stringBuilder.AppendLine("#   " + trader.Id + " - " + trader.Name + ", " + trader.Biome);
		}
		stringBuilder.AppendLine();
		return stringBuilder.ToString();
	}

	internal static IEnumerable<string> Report()
	{
		yield return "Custom stock file: " + FilePath;
		yield return (ZNet.instance != null && !ZNet.instance.IsServer()) ? "Connected to a server: the server's list is used, this machine's file is ignored." : "This machine is the server (or single player): the file is used and sent to players.";
		IReadOnlyList<TraderOfferDefinition> active = Active;
		yield return $"{active.Count} extra offer(s) in force.";
		foreach (TraderOfferDefinition item in active)
		{
			yield return $"  {item.TraderId}: {item.Stack}x {item.Label} ({item.ItemPrefab}) for {item.Price} coins, reputation {item.RequiredReputationLevel}";
		}
		foreach (string problem in Problems)
		{
			yield return "  PROBLEM " + problem;
		}
	}
}
