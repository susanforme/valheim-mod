using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace EpicLoot;

public static class LootTableMigration
{
	private static readonly JsonSerializer Serializer = JsonSerializer.Create(new JsonSerializerSettings
	{
		NullValueHandling = NullValueHandling.Ignore
	});

	private static readonly Regex LevelFilter = new Regex("^(?<tables>.*?)\\.LeveledLoot\\[\\?\\(\\s*@\\.Level\\s*==\\s*(?<level>\\d+)\\s*\\)\\]", RegexOptions.Compiled);

	public static bool Normalize(LootTable table)
	{
		if (table == null)
		{
			return false;
		}
		bool flag = !IsNullOrEmpty(table.Drops);
		bool flag2 = !IsNullOrEmpty(table.Loot);
		float[][] drops = table.Drops;
		LootDrop[] loot = table.Loot;
		table.Drops = null;
		table.Loot = null;
		if (!flag && !flag2)
		{
			return false;
		}
		if (table.LeveledLoot == null)
		{
			table.LeveledLoot = new List<LeveledLootDef>();
		}
		if (flag)
		{
			Fold(table.LeveledLoot, (LeveledLootDef def) => def.Drops, (LeveledLootDef def, float[][] value) =>
			{
				def.Drops = value;
			}, drops);
		}
		if (flag2)
		{
			Fold(table.LeveledLoot, (LeveledLootDef def) => def.Loot, (LeveledLootDef def, LootDrop[] value) =>
			{
				def.Loot = value;
			}, loot);
		}
		table.LeveledLoot.RemoveAll((LeveledLootDef def) => def == null || (def.Level != 1 && def.Drops == null && def.Loot == null && (def.ExtraData == null || def.ExtraData.Count == 0)));
		table.LeveledLoot.Sort((LeveledLootDef a, LeveledLootDef b) => a.Level.CompareTo(b.Level));
		return true;
	}

	private static void Fold<T>(List<LeveledLootDef> levels, Func<LeveledLootDef, T[]> get, Action<LeveledLootDef, T[]> set, T[] flat)
	{
		T[] array = null;
		int num = 0;
		int level;
		for (level = 4; level >= 1; level--)
		{
			LeveledLootDef leveledLootDef = levels.Find((LeveledLootDef def) => def != null && def.Level == level);
			if (leveledLootDef != null && !IsNullOrEmpty(get(leveledLootDef)))
			{
				array = get(leveledLootDef);
				num = level;
				break;
			}
		}
		foreach (LeveledLootDef level2 in levels)
		{
			if (level2 != null && level2.Level >= 1 && level2.Level <= 3)
			{
				set(level2, null);
			}
		}
		LeveledLootDef leveledLootDef2 = levels.Find((LeveledLootDef def) => def != null && def.Level == 1);
		if (leveledLootDef2 == null)
		{
			leveledLootDef2 = new LeveledLootDef
			{
				Level = 1
			};
			levels.Add(leveledLootDef2);
		}
		set(leveledLootDef2, flat);
		if (array != null && num < 4)
		{
			LeveledLootDef leveledLootDef3 = levels.Find((LeveledLootDef def) => def != null && def.Level == 4);
			if (leveledLootDef3 == null)
			{
				leveledLootDef3 = new LeveledLootDef
				{
					Level = 4
				};
				levels.Add(leveledLootDef3);
			}
			set(leveledLootDef3, array);
		}
	}

	public static bool IsLegacyToken(JToken tableToken)
	{
		if (tableToken is JObject jObject)
		{
			if (!(jObject["Drops"] is JArray { Count: >0 }))
			{
				if (jObject["Loot"] is JArray jArray2)
				{
					return jArray2.Count > 0;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	public static List<string> NormalizeJson(JObject root)
	{
		List<string> list = new List<string>();
		if (!(root?["LootTables"] is JArray jArray))
		{
			return list;
		}
		for (int i = 0; i < jArray.Count; i++)
		{
			if (IsLegacyToken(jArray[i]))
			{
				LootTable lootTable = jArray[i].ToObject<LootTable>(Serializer);
				Normalize(lootTable);
				jArray[i] = JObject.FromObject(lootTable, Serializer);
				list.Add(lootTable?.Object ?? "<unnamed>");
			}
		}
		return list;
	}

	public static bool TryRedirectLegacyPath(string path, out string redirected)
	{
		redirected = path;
		if (string.IsNullOrEmpty(path))
		{
			return false;
		}
		int length;
		if (path.StartsWith("$.LootTables", StringComparison.Ordinal))
		{
			length = "$.LootTables".Length;
		}
		else
		{
			if (!path.StartsWith("$['LootTables']", StringComparison.Ordinal) && !path.StartsWith("$[\"LootTables\"]", StringComparison.Ordinal))
			{
				return false;
			}
			length = "$['LootTables']".Length;
		}
		if (length < path.Length && path[length] == '[')
		{
			int num = FindClosingBracket(path, length);
			if (num < 0)
			{
				return false;
			}
			length = num + 1;
		}
		else
		{
			if (string.CompareOrdinal(path, length, ".*", 0, 2) != 0)
			{
				return false;
			}
			length += 2;
		}
		if (!TryReadMember(path, length, out var member, out var after) || (member != "Loot" && member != "Drops"))
		{
			return false;
		}
		redirected = path.Substring(0, length) + ".LeveledLoot[?(@.Level == 1)]." + member + path.Substring(after);
		return true;
	}

	public static bool TryGetLevelFilter(string path, out string tablesPath, out int level)
	{
		tablesPath = null;
		level = 0;
		Match match = LevelFilter.Match(path ?? "");
		if (!match.Success)
		{
			return false;
		}
		tablesPath = match.Groups["tables"].Value;
		return int.TryParse(match.Groups["level"].Value, out level);
	}

	private static bool TryReadMember(string path, int index, out string member, out int after)
	{
		member = null;
		after = index;
		if (index >= path.Length)
		{
			return false;
		}
		if (path[index] == '.')
		{
			int num = index + 1;
			int i;
			for (i = num; i < path.Length && (char.IsLetterOrDigit(path[i]) || path[i] == '_'); i++)
			{
			}
			if (i == num || (i < path.Length && path[i] != '.' && path[i] != '['))
			{
				return false;
			}
			member = path.Substring(num, i - num);
			after = i;
			return true;
		}
		if (path[index] == '[' && index + 1 < path.Length && (path[index + 1] == '\'' || path[index + 1] == '"'))
		{
			char value = path[index + 1];
			int num2 = path.IndexOf(value, index + 2);
			if (num2 < 0 || num2 + 1 >= path.Length || path[num2 + 1] != ']')
			{
				return false;
			}
			member = path.Substring(index + 2, num2 - index - 2);
			after = num2 + 2;
			return true;
		}
		return false;
	}

	private static int FindClosingBracket(string path, int open)
	{
		int num = 0;
		char c = '\0';
		for (int i = open; i < path.Length; i++)
		{
			char c2 = path[i];
			if (c != '\0')
			{
				if (c2 == c)
				{
					c = '\0';
				}
				continue;
			}
			switch (c2)
			{
			case '"':
			case '\'':
				c = c2;
				break;
			case '[':
				num++;
				break;
			case ']':
				num--;
				if (num == 0)
				{
					return i;
				}
				break;
			}
		}
		return -1;
	}

	private static bool IsNullOrEmpty<T>(T[] array)
	{
		if (array != null)
		{
			return array.Length == 0;
		}
		return true;
	}
}
