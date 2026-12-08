using System;
using System.Collections.Generic;

namespace ValheimCN;

internal static class OfficialKeysBridge
{
	internal static readonly Dictionary<string, string> BiomeToken = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		{ "Meadows", "$biome_meadows" },
		{ "Black Forest", "$biome_blackforest" },
		{ "Swamp", "$biome_swamp" },
		{ "Mountain", "$biome_mountain" },
		{ "Plains", "$biome_plains" },
		{ "Mistlands", "$biome_mistlands" },
		{ "Ashlands", "$biome_ashlands" },
		{ "Deep North", "$biome_deepnorth" },
		{ "Ocean", "$biome_ocean" }
	};

	private static readonly Dictionary<string, string> _cn = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	public static bool Enabled
	{
		get
		{
			if (ValheimCNPlugin.CfgBridgeGameResources != null)
			{
				return ValheimCNPlugin.CfgBridgeGameResources.Value;
			}
			return false;
		}
	}

	public static string Resolve(ModDictionary d, string text)
	{
		if (d == null || d.OfficialKeys.Count == 0)
		{
			return null;
		}
		if (!Enabled || string.IsNullOrEmpty(text))
		{
			return null;
		}
		string text2 = ResolveWholeString(d, text);
		if (text2 != null)
		{
			return text2;
		}
		DiagnoseStoppedFragments(d, text);
		return null;
	}

	private static void DiagnoseStoppedFragments(ModDictionary d, string text)
	{
		if (ValheimCNPlugin.CfgVerbose == null || !ValheimCNPlugin.CfgVerbose.Value)
		{
			return;
		}
		foreach (string officialKey in d.OfficialKeys)
		{
			if (officialKey.Length >= 4 && officialKey[0] != '$' && text.IndexOf(officialKey, StringComparison.OrdinalIgnoreCase) >= 0)
			{
				string text2 = BridgeKey(officialKey);
				if (!string.IsNullOrEmpty(text2) && !string.Equals(text2, officialKey, StringComparison.OrdinalIgnoreCase))
				{
					ValheimCNPlugin.Log("[ValheimCN] (officialKeys 片段已停用) \"" + text + "\" 含 KEY「" + officialKey + "」→「" + text2 + "」；如需请改写为 strings/patterns 条目");
					break;
				}
			}
		}
	}

	public static string ResolveWholeString(ModDictionary d, string text)
	{
		if (d == null || d.OfficialKeys.Count == 0)
		{
			return null;
		}
		if (!Enabled || string.IsNullOrEmpty(text))
		{
			return null;
		}
		if (!d.OfficialKeys.Contains(text))
		{
			return null;
		}
		GameResourceBridge.EnsureBuilt();
		string text2 = BridgeKey(text);
		if (string.IsNullOrEmpty(text2) || string.Equals(text2, text, StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}
		return text2;
	}

	public static string ConfigValue(string value)
	{
		if (!Enabled || string.IsNullOrEmpty(value))
		{
			return null;
		}
		GameResourceBridge.EnsureBuilt();
		if (GameResourceBridge.TryBridge(value, out var cn) && !string.IsNullOrEmpty(cn))
		{
			return cn;
		}
		if (BiomeToken.TryGetValue(value, out var value2))
		{
			return LocalizeSafe(value2);
		}
		return null;
	}

	internal static string BridgeKeyFor(string key)
	{
		if (!Enabled || string.IsNullOrEmpty(key))
		{
			return null;
		}
		GameResourceBridge.EnsureBuilt();
		return BridgeKey(key);
	}

	private static string BridgeKey(string key)
	{
		if (_cn.TryGetValue(key, out var value))
		{
			if (value.Length != 0)
			{
				return value;
			}
			return null;
		}
		string text = BridgeOne(key);
		if (text == null && key.Length > 0 && key[0] != '$' && !GameResourceBridge.Built)
		{
			return null;
		}
		_cn[key] = text ?? "";
		return text;
	}

	private static string BridgeOne(string key)
	{
		if (key[0] == '$')
		{
			return LocalizeSafe(key);
		}
		if (GameResourceBridge.TryBridge(key, out var cn) && !string.IsNullOrEmpty(cn))
		{
			return cn;
		}
		if (BiomeToken.TryGetValue(key, out var value))
		{
			return LocalizeSafe(value);
		}
		return null;
	}

	private static string LocalizeSafe(string tok)
	{
		try
		{
			if (Localization.instance == null)
			{
				return null;
			}
			string text = Localization.instance.Localize(tok);
			return string.Equals(text, tok, StringComparison.Ordinal) ? null : text;
		}
		catch
		{
			return null;
		}
	}
}
