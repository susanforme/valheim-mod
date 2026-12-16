using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using HarmonyLib;

namespace ImmersiveTrader;

internal static class Tr
{
	private sealed class Pattern
	{
		internal Regex Regex;

		internal string Translated = "";

		internal int Holes;
	}

	[HarmonyPatch(typeof(Player), "Message")]
	private static class MessagePatch
	{
		private static void Prefix(Player __instance, ref string msg)
		{
			if (__instance != Player.m_localPlayer || string.IsNullOrEmpty(msg))
			{
				return;
			}
			try
			{
				msg = Received(msg);
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("Translations: a message could not be translated: " + ex.Message);
			}
		}
	}

	private static readonly Lazy<Dictionary<string, string>> English = new(() => Read("English"));
	private static readonly Lazy<Dictionary<string, string>> Simplified = new(() => Read("Chinese"));
	private static readonly Lazy<List<Pattern>> MessagePatterns = new(Patterns);

	internal static bool Chinese => ValheimCommon.Language.Chinese;
	internal static string Language => Chinese ? "Chinese" : "English";

	private static Dictionary<string, string> Read(string language)
	{
		string name = "ImmersiveTrader.Translations." + language + ".json";
		using var reader = new StreamReader(ValheimCommon.EmbeddedFiles.Open(typeof(Tr).Assembly, name));
		return JsonConvert.DeserializeObject<Dictionary<string, string>>(reader.ReadToEnd())
			?? throw new InvalidDataException(name);
	}

	internal static string Info(out int lines)
	{
		lines = (Chinese ? Simplified : English).Value.Count;
		return Language;
	}

	// Always resolve from the source text. The player's chosen language can
	// change while the same world and prefabs are still loaded.
	internal static string Text(string english, bool chinese)
	{
		if (string.IsNullOrEmpty(english)) return english;
		if (chinese && Simplified.Value.TryGetValue(english, out var value) && !string.IsNullOrEmpty(value))
			return value;
		return English.Value.TryGetValue(english, out var fallback) ? fallback : english;
	}

	internal static string ChineseText(string english) => Text(english, true);
	internal static string T(string english) => Text(english, Chinese);

	internal static string N(string english)
	{
		return english;
	}

	internal static string F(string english, params object?[] args)
	{
		try
		{
			return string.Format(T(english), args);
		}
		catch (FormatException)
		{
			try
			{
				return string.Format(english, args);
			}
			catch (FormatException)
			{
				return english;
			}
		}
	}

	internal static string Received(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return text;
		}
		if (!Chinese) return T(text);
		var dictionary = Simplified.Value;
		if (dictionary.TryGetValue(text, out var value) && !string.IsNullOrEmpty(value))
		{
			return value;
		}
		foreach (Pattern item in MessagePatterns.Value)
		{
			Match match = item.Regex.Match(text);
			if (match.Success)
			{
				object[] array = new object[item.Holes];
				for (int i = 0; i < item.Holes; i++)
				{
					array[i] = T(match.Groups["h" + i].Value);
				}
				try
				{
					return string.Format(item.Translated, array);
				}
				catch (FormatException)
				{
					return text;
				}
			}
		}
		int num = text.IndexOf(": ", StringComparison.Ordinal);
		if (num > 0 && num < 40)
		{
			string text2 = text.Substring(num + 2);
			string text3 = Received(text2);
			if (text3 != text2)
			{
				return text.Substring(0, num + 2) + text3;
			}
		}
		return text;
	}

	private static List<Pattern> Patterns()
	{
		var patterns = new List<Pattern>();
		Regex regex = new Regex("\\{(\\d+)(?:[,:][^}]*)?\\}");
		foreach (KeyValuePair<string, string> item in Simplified.Value)
		{
			if (string.IsNullOrEmpty(item.Value) || item.Key.IndexOf('{') < 0 || item.Key == item.Value)
			{
				continue;
			}
			StringBuilder stringBuilder = new StringBuilder("^");
			int num = 0;
			int num2 = 0;
			HashSet<int> hashSet = new HashSet<int>();
			bool flag = true;
			foreach (Match item2 in regex.Matches(item.Key))
			{
				int num3 = int.Parse(item2.Groups[1].Value);
				stringBuilder.Append(Regex.Escape(item.Key.Substring(num, item2.Index - num).Replace("{{", "{").Replace("}}", "}")));
				if (hashSet.Add(num3))
				{
					stringBuilder.Append("(?<h" + num3 + ">.+?)");
				}
				else
				{
					stringBuilder.Append("\\k<h" + num3 + ">");
				}
				num2 = Math.Max(num2, num3 + 1);
				num = item2.Index + item2.Length;
			}
			stringBuilder.Append(Regex.Escape(item.Key.Substring(num).Replace("{{", "{").Replace("}}", "}"))).Append('$');
			for (int i = 0; i < num2; i++)
			{
				if (!hashSet.Contains(i))
				{
					flag = false;
				}
			}
			if (flag && num2 != 0)
			{
				patterns.Add(new Pattern
				{
					Regex = new Regex(stringBuilder.ToString(), RegexOptions.Singleline),
					Translated = item.Value,
					Holes = num2
				});
			}
		}
		patterns.Sort((Pattern x, Pattern y) => y.Regex.ToString().Length.CompareTo(x.Regex.ToString().Length));
		return patterns;
	}
}
