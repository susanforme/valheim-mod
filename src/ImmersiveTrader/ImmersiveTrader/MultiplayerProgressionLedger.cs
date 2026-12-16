using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HypnoCode;

namespace ImmersiveTrader;

internal static class MultiplayerProgressionLedger
{
	private static readonly object Sync = new object();

	private static readonly Dictionary<string, HashSet<string>> Keys = new Dictionary<string, HashSet<string>>();

	private static bool loaded;

	private static string FilePath => StateFile.PathOf("ImmersiveTrader", "ImmersiveTrader-progression.txt");

	private static string Id(long playerId)
	{
		return WorldScope.Id() + "|" + playerId.ToString(CultureInfo.InvariantCulture);
	}

	private static HashSet<string>? Current(long playerId)
	{
		string who = "|" + playerId.ToString(CultureInfo.InvariantCulture);
		if (!WorldScopeRules.Find(WorldScope.ReadIds(), (string id) => new KeyValuePair<bool, HashSet<string>>(Keys.TryGetValue(id + who, out HashSet<string> value2), value2), out var value))
		{
			return null;
		}
		return value;
	}

	internal static void Reload()
	{
		lock (Sync)
		{
			Keys.Clear();
			loaded = false;
		}
	}

	private static void Load()
	{
		if (loaded)
		{
			return;
		}
		loaded = true;
		string[] array = StateFile.ReadLines(FilePath);
		string[] array2 = array;
		foreach (string text in array2)
		{
			int num = text.IndexOf('\t');
			if (num > 0)
			{
				HashSet<string> value = new HashSet<string>(text.Substring(num + 1).Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries));
				Keys[text.Substring(0, num)] = value;
			}
		}
		if (array.Length <= Keys.Count)
		{
			return;
		}
		try
		{
			StateFile.Rewrite(FilePath, Keys.Select((KeyValuePair<string, HashSet<string>> p) => p.Key + "\t" + string.Join(",", p.Value.OrderBy((string x) => x))).ToList());
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Progression file not compacted: " + ex.Message);
		}
	}

	private static void Persist(string id, HashSet<string> set)
	{
		StateFile.Append(FilePath, id + "\t" + string.Join(",", set.OrderBy((string x) => x)));
	}

	internal static void Report(long playerId, IEnumerable<string> reported)
	{
		MultiplayerAuthority.RequireServer("progression report");
		lock (Sync)
		{
			Load();
			string text = Id(playerId);
			HashSet<string> hashSet = new HashSet<string>(reported.Where((string k) => !string.IsNullOrEmpty(k) && k.IndexOf(',') < 0));
			HashSet<string> hashSet2 = Current(playerId);
			if (hashSet2 != null)
			{
				foreach (string item in hashSet2)
				{
					if (item.StartsWith("ImmersiveTrader_personal_", StringComparison.Ordinal))
					{
						hashSet.Add(item);
					}
				}
			}
			if (!Keys.TryGetValue(text, out HashSet<string> value) || !value.SetEquals(hashSet))
			{
				Keys[text] = hashSet;
				Persist(text, hashSet);
			}
		}
	}

	internal static bool Add(long playerId, string key)
	{
		MultiplayerAuthority.RequireServer("progression grant");
		lock (Sync)
		{
			Load();
			string text = Id(playerId);
			if (!Keys.TryGetValue(text, out HashSet<string> value))
			{
				Dictionary<string, HashSet<string>> keys = Keys;
				IEnumerable<string> enumerable = Current(playerId);
				value = (keys[text] = new HashSet<string>(enumerable ?? Enumerable.Empty<string>()));
			}
			if (!value.Add(key))
			{
				return false;
			}
			Persist(text, value);
			return true;
		}
	}

	internal static bool Has(long playerId, string key)
	{
		lock (Sync)
		{
			Load();
			return Current(playerId)?.Contains(key) ?? false;
		}
	}

	internal static string[] KeysOf(long playerId)
	{
		lock (Sync)
		{
			Load();
			HashSet<string> hashSet = Current(playerId);
			return (hashSet != null) ? hashSet.OrderBy((string x) => x).ToArray() : Array.Empty<string>();
		}
	}
}
