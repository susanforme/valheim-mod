using System;
using System.Collections.Generic;

namespace ImmersiveTrader;

internal static class WorldScopeRules
{
	internal enum Knowledge
	{
		Unknown,
		Old,
		Known
	}

	private const string Mark = "@";

	private const string TagPrefix = "w-";

	internal static string Scoped(string key, string tag)
	{
		return key + "@" + tag;
	}

	internal static bool IsOld(string key)
	{
		return key.IndexOf("@w-", StringComparison.Ordinal) < 0;
	}

	internal static string? KeyToUse(Knowledge knowledge, string key, string tag)
	{
		return knowledge switch
		{
			Knowledge.Old => key,
			Knowledge.Known => Scoped(key, tag),
			_ => null,
		};
	}

	internal static int FirstTime(IDictionary<string, string> data, string marker, IEnumerable<string> keys, string tag, bool keeps)
	{
		string key = Scoped(marker, tag);
		if (data.ContainsKey(key))
		{
			return -1;
		}
		int num = 0;
		if (keeps)
		{
			foreach (string key2 in keys)
			{
				if (data.TryGetValue(key2, out string value) && !string.IsNullOrEmpty(value))
				{
					data[Scoped(key2, tag)] = value;
					num++;
				}
			}
		}
		data[key] = (keeps ? "kept" : "new");
		return num;
	}

	internal static bool Find<T>(IEnumerable<string> idsOwnFirst, Func<string, KeyValuePair<bool, T>> get, out T value)
	{
		foreach (string item in idsOwnFirst)
		{
			KeyValuePair<bool, T> keyValuePair = get(item);
			if (keyValuePair.Key)
			{
				value = keyValuePair.Value;
				return true;
			}
		}
		value = default;
		return false;
	}

	internal static bool ReportCounts(string? clientScope, string? ownTag, bool keeps)
	{
		if (string.IsNullOrEmpty(ownTag))
		{
			return true;
		}
		if (clientScope == null)
		{
			return keeps;
		}
		return clientScope == ownTag;
	}

	internal static bool ReportAgain(string sentScope, string toldTag)
	{
		if (!string.IsNullOrEmpty(toldTag))
		{
			return sentScope != toldTag;
		}
		return false;
	}
}
