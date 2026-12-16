using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using HypnoCode;

namespace ImmersiveTrader;

internal static class DungeonCooldownMirror
{
	private static readonly object Sync = new object();

	private static readonly Dictionary<string, int> Days = new Dictionary<string, int>();

	private static bool loaded;

	private static string FilePath => StateFile.PathOf("ImmersiveTrader", "ImmersiveTrader-dungeon-cooldowns.txt");

	internal static void Reload()
	{
		lock (Sync)
		{
			Days.Clear();
			loaded = false;
		}
	}

	private static string KeyIn(string world, long playerId, string group)
	{
		return MultiplayerPlayerState.KeyIn(world, playerId, "dungeon", group);
	}

	private static string Key(long playerId, string group)
	{
		return KeyIn(WorldScope.Id(), playerId, group);
	}

	private static bool Kept(long playerId, string group, out int day)
	{
		if (WorldScopeRules.Find(WorldScope.ReadIds(), (string id) => new KeyValuePair<bool, int>(Days.TryGetValue(KeyIn(id, playerId, group), out var value), value), out day))
		{
			return day >= 0;
		}
		return false;
	}

	private static void Load()
	{
		if (loaded)
		{
			return;
		}
		string[] array = StateFile.ReadLines(FilePath);
		foreach (string text in array)
		{
			int num = text.IndexOf('\t');
			if (num > 0 && int.TryParse(text.Substring(num + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
			{
				Days[text.Substring(0, num)] = result;
			}
		}
		loaded = true;
	}

	internal static void Set(long playerId, string group, int day)
	{
		lock (Sync)
		{
			Load();
			string text = Key(playerId, group);
			if (day >= 0 || Kept(playerId, group, out var _))
			{
				StateFile.Append(FilePath, text + "\t" + ((day < 0) ? (-1) : day).ToString(CultureInfo.InvariantCulture));
				Days[text] = ((day < 0) ? (-1) : day);
			}
		}
	}

	internal static void Merge(long playerId, string group, int day)
	{
		lock (Sync)
		{
			Load();
			if ((day < 0 || day > CooldownResets.For(playerId).DungeonDay) && day >= 0 && (!Kept(playerId, group, out var day2) || day > day2))
			{
				Set(playerId, group, day);
			}
		}
	}

	internal static void Forget(long? playerId)
	{
		lock (Sync)
		{
			Load();
			HashSet<string> hashSet = new HashSet<string>(WorldScope.ReadIds());
			List<KeyValuePair<long, string>> list = new List<KeyValuePair<long, string>>();
			foreach (KeyValuePair<string, int> day in Days)
			{
				string[] array;
				try
				{
					array = Encoding.UTF8.GetString(Convert.FromBase64String(day.Key)).Split('|');
				}
				catch (FormatException)
				{
					continue;
				}
				if (day.Value >= 0 && array.Length >= 4 && hashSet.Contains(array[0]) && !(array[2] != "dungeon") && long.TryParse(array[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) && (!playerId.HasValue || result == playerId.Value))
				{
					list.Add(new KeyValuePair<long, string>(result, string.Join("|", array.Skip(3))));
				}
			}
			foreach (KeyValuePair<long, string> item in list.Distinct().ToList())
			{
				Set(item.Key, item.Value, -1);
			}
		}
	}

	internal static List<KeyValuePair<string, int>> Of(long playerId, IEnumerable<string> groups)
	{
		List<KeyValuePair<string, int>> list = new List<KeyValuePair<string, int>>();
		lock (Sync)
		{
			Load();
			foreach (string group in groups)
			{
				if (Kept(playerId, group, out var day))
				{
					list.Add(new KeyValuePair<string, int>(group, day));
				}
			}
			return list;
		}
	}
}
