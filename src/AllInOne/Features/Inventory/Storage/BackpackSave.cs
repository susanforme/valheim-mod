using System;
using System.Collections.Generic;
using System.IO;
using AllInOne;

namespace AdventureBackpacks.Components;

internal static class BackpackSave
{
	private static readonly string[] Aliases = { SaveKeys.LegacyBag, SaveKeys.AssemblyBag, SaveKeys.JotunnBag };

	internal static bool Fits(int version, int currentVersion, int count, int width, int height) =>
		version > 0 && version <= currentVersion && width > 0 && height > 0 &&
		count >= 0 && count <= (long)width * height;

	internal static bool HasData(Dictionary<string, string> values)
	{
		if (values == null || values.Count == 0) return false;
		if (values.ContainsKey(SaveKeys.Bag)) return true;
		foreach (string alias in Aliases)
			if (values.ContainsKey(alias)) return true;
		return false;
	}

	private static string Payload(Dictionary<string, string> values, string key)
	{
		values.TryGetValue(key, out var current);
		if (key != SaveKeys.Bag || !string.IsNullOrEmpty(current)) return current;
		// ItemInfo creates an empty placeholder on first access. An empty alias
		// must not mask a later standalone save with actual inventory bytes.
		foreach (string alias in Aliases)
			if (values.TryGetValue(alias, out var data) && !string.IsNullOrEmpty(data)) return data;
		return current;
	}

	internal static T Read<T>(Dictionary<string, string> values, string key, Func<string, T> decode, string supplied = null)
	{
		string before = Payload(values, key);
		string data = string.IsNullOrEmpty(supplied) ? before : supplied;
		var result = decode(data);
		// Inventory.Load can invoke other patches. Commit only after the entire
		// payload has been verified and no intervening save superseded it.
		if (result is null || Payload(values, key) != before) throw new InvalidDataException();
		if (!string.IsNullOrEmpty(data)) values[key] = data;
		return result;
	}
}
