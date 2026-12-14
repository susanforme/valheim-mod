// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace AllInOne;

internal static class Loc
{
	internal const string DefaultLanguage = "English";

	private static readonly Dictionary<string, string> Table = new Dictionary<string, string>(StringComparer.Ordinal);

	private static string _loaded;

	internal static string CurrentLanguage => _loaded ?? "English";

	private static string Current
	{
		get
		{
			if (Localization.instance == null)
			{
				return "English";
			}
			string selectedLanguage = Localization.instance.GetSelectedLanguage();
			if (!string.IsNullOrEmpty(selectedLanguage))
			{
				return selectedLanguage;
			}
			return "English";
		}
	}

	internal static string T(string key, string english)
	{
		if (Table.TryGetValue(key, out var value) && !string.IsNullOrEmpty(value))
		{
			return value;
		}
		return english;
	}

	internal static string F(string key, string english, params object[] args)
	{
		string format = T(key, english);
		try
		{
			return string.Format(format, args);
		}
		catch (FormatException)
		{
			AllInOnePlugin.Log.LogWarning("Bad translation format: " + key);
			return string.Format(english, args);
		}
	}

	internal static void Init()
	{
		WriteBuiltIn();
	}

	internal static void Poll()
	{
		string current = Current;
		if (!(_loaded == current))
		{
			Apply(current);
		}
	}

	internal static void Apply(string language, bool force = false)
	{
		if (force || !(_loaded == language))
		{
			Table.Clear();
			_loaded = language;
			LoadBuiltIn(language);
			LoadFile(language);
		}
	}

	private static void LoadBuiltIn(string language)
	{
		string[,] array = Translations.For(language);
		if (array != null)
		{
			for (int i = 0; i < array.GetLength(0); i++)
			{
				Table[array[i, 0]] = array[i, 1];
			}
		}
	}

	private static void LoadFile(string language)
	{
		string path = DataPaths.LanguageFile(language);
		if (!File.Exists(path))
		{
			return;
		}
		int num = 0;
		try
		{
			string[] array = File.ReadAllLines(path, Encoding.UTF8);
			for (int i = 0; i < array.Length; i++)
			{
				string text = array[i].TrimEnd(Array.Empty<char>());
				string text2 = text.TrimStart(Array.Empty<char>());
				if (text2.Length == 0 || text2[0] == '#')
				{
					continue;
				}
				int num2 = text.IndexOf('=');
				if (num2 > 0)
				{
					string text3 = text.Substring(0, num2).Trim();
					string text4 = text.Substring(num2 + 1);
					if (text4.Length > 0 && text4[0] == ' ')
					{
						text4 = text4.Substring(1);
					}
					text4 = text4.TrimEnd(Array.Empty<char>()).Replace("\\n", "\n");
					if (text3.Length != 0 && text4.Length != 0)
					{
						Table[text3] = text4;
						num++;
					}
				}
			}
		}
		catch (Exception ex)
		{
			AllInOnePlugin.Log.LogWarning("Could not read language file: " + ex.Message);
			return;
		}
		AllInOnePlugin.Log.LogInfo("Custom translation applied: " + language + " (" + num + ").");
	}

	internal static void Reload()
	{
		WriteBuiltIn();
		Apply(Current, force: true);
	}

	internal static bool IsTranslated(string language)
	{
		if (Translations.For(language) == null)
		{
			return File.Exists(DataPaths.LanguageFile(language));
		}
		return true;
	}

	private static void WriteBuiltIn()
	{
		Write("English", Translations.English);
	}

	private static void Write(string language, string[,] rows)
	{
		string path = DataPaths.LanguageFile(language);
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("# ").Append(AllInOnePlugin.PluginName).Append(" v")
			.Append(AllInOnePlugin.ReleaseVersion)
			.Append(" - ")
			.Append(language)
			.Append('\n');
		stringBuilder.Append("#\n");
		stringBuilder.Append("# This file is rewritten every time the game starts. Do not edit it.\n");
		stringBuilder.Append("#\n");
		stringBuilder.Append("# To add your own language, copy this file to\n");
		stringBuilder.Append("#     ").Append(DataPaths.LanguageDirectoryHint).Append("/<YourLanguage>.cfg\n");
		stringBuilder.Append("# and translate the text on the right of each '=' sign.\n");
		stringBuilder.Append("# Leave the names on the left alone, they are what the mod looks up.\n");
		stringBuilder.Append("# {0} and {1} are replaced with numbers or names while playing, keep them.\n");
		stringBuilder.Append("# Use \\n for a line break. Lines starting with # are ignored.\n");
		stringBuilder.Append("# Anything you leave out falls back to English.\n");
		stringBuilder.Append("#\n");
		stringBuilder.Append("# Your file shows up in the language list in the F1 menu.\n");
		stringBuilder.Append("# Press Reload there to see your changes without restarting.\n");
		stringBuilder.Append('\n');
		for (int i = 0; i < rows.GetLength(0); i++)
		{
			stringBuilder.Append(rows[i, 0]).Append(" = ").Append(rows[i, 1].Replace("\n", "\\n"))
				.Append('\n');
		}
		try
		{
			Directory.CreateDirectory(DataPaths.Languages);
			string obj = (File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : null);
			string text = stringBuilder.ToString();
			if (!(obj == text))
			{
				File.WriteAllText(path, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			}
		}
		catch (Exception ex)
		{
			AllInOnePlugin.Log.LogWarning("Could not write language file (" + language + "): " + ex.Message);
		}
	}
}
