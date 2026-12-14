// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using System.Text.RegularExpressions;

namespace AllInOne.RecipePins;

internal static class PinKey
{
	private static readonly Regex UpgradeStarRegex = new Regex("\\s*★(\\d+)(F)?$", RegexOptions.Compiled);

	public static string BuildOrdinalKey(string recipeName, int ordinal)
	{
		return $"{recipeName}#{ordinal}";
	}

	public static bool TrySplitOrdinal(string key, out string baseName, out int ordinal)
	{
		baseName = null;
		ordinal = 0;
		int num = key.LastIndexOf('#');
		if (num > 0 && int.TryParse(key.Substring(num + 1), out ordinal))
		{
			baseName = key.Substring(0, num);
			return true;
		}
		return false;
	}

	public static string BuildUpgradeKey(string prefabName, int level, bool forgeRoute)
	{
		if (!forgeRoute)
		{
			return $"{prefabName} ★{level}";
		}
		return $"{prefabName} ★{level}F";
	}

	public static bool TrySplitUpgrade(string key, out string baseName, out string levelText)
	{
		baseName = null;
		levelText = null;
		Match match = UpgradeStarRegex.Match(key);
		if (!match.Success)
		{
			return false;
		}
		baseName = key.Substring(0, match.Index).Trim();
		levelText = match.Groups[1].Value;
		return true;
	}

	public static bool IsForgeUpgradeKey(string recipeKey)
	{
		if (string.IsNullOrEmpty(recipeKey))
		{
			return false;
		}
		Match match = UpgradeStarRegex.Match(recipeKey);
		if (match.Success)
		{
			return match.Groups[2].Success;
		}
		return false;
	}

	public static string BuildUpgradeLevelSuffix(string recipeKey)
	{
		if (string.IsNullOrEmpty(recipeKey))
		{
			return string.Empty;
		}
		Match match = UpgradeStarRegex.Match(recipeKey);
		if (!match.Success)
		{
			return string.Empty;
		}
		return " ★" + match.Groups[1].Value;
	}
}
