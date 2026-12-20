using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace EpicLoot_UnityLib;

public static class ItemSearchFilter
{
	public class Query
	{
		public bool EnchantOnly;

		public string[] NameWords = Array.Empty<string>();

		public readonly List<string> Phrases = new List<string>();

		public bool IsEmpty => Phrases.Count == 0;
	}

	public const char EnchantOnlyPrefix = '@';

	private static readonly Regex RichTextRegex = new Regex("<[^>]*>", RegexOptions.Compiled);

	private static readonly Regex PlaceholderRegex = new Regex("\\{[^}]*\\}", RegexOptions.Compiled);

	private static readonly Regex WhitespaceRegex = new Regex("\\s+", RegexOptions.Compiled);

	private static readonly char[] NameWordSeparators = new char[2] { ' ', ',' };

	public static Query Parse(string text)
	{
		Query query = new Query();
		string text2 = text?.Trim() ?? string.Empty;
		if (text2.Length > 0 && text2[0] == '@')
		{
			query.EnchantOnly = true;
			text2 = text2.Substring(1);
		}
		string[] array = text2.Split(new char[1] { ',' });
		for (int i = 0; i < array.Length; i++)
		{
			string text3 = CollapseWhitespace(array[i]);
			if (text3.Length > 0)
			{
				query.Phrases.Add(text3);
			}
		}
		if (!query.EnchantOnly)
		{
			query.NameWords = text2.Split(NameWordSeparators, StringSplitOptions.RemoveEmptyEntries);
		}
		return query;
	}

	public static bool Matches(Query query, string name, Func<IReadOnlyList<string>> getEnchantmentNames)
	{
		if (query.IsEmpty)
		{
			return true;
		}
		if (!query.EnchantOnly)
		{
			if (name == null)
			{
				return true;
			}
			string[] nameWords = query.NameWords;
			foreach (string value in nameWords)
			{
				if (name.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return true;
				}
			}
		}
		IReadOnlyList<string> readOnlyList = getEnchantmentNames?.Invoke();
		if (readOnlyList == null || readOnlyList.Count == 0)
		{
			return false;
		}
		foreach (string phrase in query.Phrases)
		{
			bool flag = false;
			foreach (string item in readOnlyList)
			{
				if (item.IndexOf(phrase, StringComparison.OrdinalIgnoreCase) >= 0)
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				return false;
			}
		}
		return true;
	}

	public static string StripRichText(string text)
	{
		return RichTextRegex.Replace(text ?? string.Empty, string.Empty);
	}

	public static string NormalizeEffectName(string localizedDisplayText)
	{
		return CollapseWhitespace(PlaceholderRegex.Replace(StripRichText(localizedDisplayText), string.Empty));
	}

	private static string CollapseWhitespace(string text)
	{
		return WhitespaceRegex.Replace(text, " ").Trim();
	}
}
