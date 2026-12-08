using System.Text;
using System.Text.RegularExpressions;

namespace ValheimCN;

internal static class ExportFilters
{
	private static readonly string SlotMarkString = "\u0001";

	private static readonly Regex PatternGroupRegex = new Regex("(?<!\\\\)\\((?:\\?[:=!])?[^()]*\\)", RegexOptions.Compiled);

	private static readonly Regex GroupBodyLetterRegex = new Regex("[A-Za-z]", RegexOptions.Compiled);

	private static readonly Regex TemplateSlotRegex = new Regex("\\{[0-9][^}]*\\}", RegexOptions.Compiled);

	private static readonly Regex SlotRunRegex = new Regex("\u0001+", RegexOptions.Compiled);

	internal static bool HasCjk(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return false;
		}
		foreach (char c in s)
		{
			if (c >= '一' && c <= '鿿')
			{
				return true;
			}
			if (c >= '㐀' && c <= '䶿')
			{
				return true;
			}
			if (c >= '豈' && c <= '\ufaff')
			{
				return true;
			}
			if (c >= '\u3000' && c <= '〿')
			{
				return true;
			}
			if (c >= '！' && c <= '｠')
			{
				return true;
			}
		}
		return false;
	}

	internal static string NormalizeTemplateKey(string template)
	{
		if (string.IsNullOrEmpty(template))
		{
			return "";
		}
		string input = PatternGroupRegex.Replace(template, FoldPatternGroup);
		input = TemplateSlotRegex.Replace(input, SlotMarkString);
		input = SlotRunRegex.Replace(input, SlotMarkString);
		StringBuilder stringBuilder = new StringBuilder(input.Length);
		bool flag = false;
		foreach (char c in input)
		{
			if (char.IsWhiteSpace(c))
			{
				if (stringBuilder.Length > 0)
				{
					flag = true;
				}
				continue;
			}
			if (flag)
			{
				stringBuilder.Append(' ');
				flag = false;
			}
			stringBuilder.Append(c);
		}
		return stringBuilder.ToString();
	}

	private static string FoldPatternGroup(Match m)
	{
		if (!GroupBodyLetterRegex.IsMatch(m.Value))
		{
			return SlotMarkString;
		}
		return m.Value;
	}
}
