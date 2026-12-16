using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using BepInEx;
using BepInEx.Logging;
using UnityEngine;

namespace HypnoCode;

internal static class HubConsole
{
	private sealed class Line : List<KeyValuePair<string, ConsoleColor>>
	{
		internal string Text => string.Concat(this.Select((KeyValuePair<string, ConsoleColor> p) => p.Key));

		internal Line Add(string text, ConsoleColor colour)
		{
			Add(new KeyValuePair<string, ConsoleColor>(text, colour));
			return this;
		}
	}

	internal const string Discord = "https://discord.gg/QygN9rEKEw";

	internal const string Website = "https://hypnomods.pages.dev/";

	internal const int Good = 0;

	internal const int Warn = 1;

	internal const int Neutral = 2;

	private const string Key = "HypnoCode.Hub.Console.v1";

	private const int Width = 49;

	private const int Column = 35;

	private const ConsoleColor Violet = (ConsoleColor)(-1);

	private const float Patience = 60f;

	private static ManualLogSource source;

	private static Dictionary<string, object> State
	{
		get
		{
			if (AppDomain.CurrentDomain.GetData("HypnoCode.Hub.Console.v1") is Dictionary<string, object> result)
			{
				return result;
			}
			Dictionary<string, object> dictionary = new Dictionary<string, object>
			{
				["mods"] = new List<object[]>(),
				["reports"] = new Dictionary<string, object[]>(),
				["started"] = false,
				["since"] = -1f,
				["printed"] = ""
			};
			AppDomain.CurrentDomain.SetData("HypnoCode.Hub.Console.v1", dictionary);
			return dictionary;
		}
	}

	private static List<object[]> Mods => (List<object[]>)State["mods"];

	private static Dictionary<string, object[]> Reports => (Dictionary<string, object[]>)State["reports"];

	internal static void Register(string id, string name, string version)
	{
		if (Mods.All((object[] m) => (string)m[0] != id))
		{
			Mods.Add(new object[3] { id, name, version });
		}
	}

	internal static void PrintStart()
	{
		if ((bool)State["started"] || Mods.Count == 0)
		{
			return;
		}
		State["started"] = true;
		List<Line> list = Head();
		foreach (object[] mod in Mods)
		{
			list.Add(Row((string)mod[1], ConsoleColor.Gray, (string)mod[2], ConsoleColor.Gray));
			list.Add(Row("WORKING", ConsoleColor.DarkGreen, "loading assets ...", ConsoleColor.DarkYellow));
		}
		list.Add(Waves());
		list.Add(new Line());
		Write(list);
	}

	internal static void Report(string id, List<object[]> rows, bool missing)
	{
		Reports[id] = new object[2] { rows, missing };
		State["printed"] = "";
		if ((float)State["since"] < 0f)
		{
			State["since"] = Time.realtimeSinceStartup;
		}
		Tick();
	}

	internal static void Tick()
	{
		float num = (float)State["since"];
		if (!(num < 0f) && (Mods.All((object[] m) => Reports.ContainsKey((string)m[0])) || !(Time.realtimeSinceStartup - num < 60f)))
		{
			State["since"] = -1f;
			PrintLoaded();
		}
	}

	private static void PrintLoaded()
	{
		List<Line> list = Head();
		bool flag = false;
		bool flag2 = true;
		foreach (object[] mod in Mods)
		{
			if (!flag2)
			{
				list.Add(new Line());
			}
			flag2 = false;
			if (!Reports.TryGetValue((string)mod[0], out var value))
			{
				flag = true;
				list.Add(Row((string)mod[1] + " " + (string)mod[2], ConsoleColor.DarkRed, "no answer", ConsoleColor.DarkRed));
				continue;
			}
			list.Add(Row((string)mod[1], ConsoleColor.Gray, "LOADED", ConsoleColor.DarkGreen));
			foreach (object[] item in (List<object[]>)value[0])
			{
				int num = (int)item[2];
				list.Add(Row((string)item[0], ConsoleColor.Gray, ((string)item[1]).TrimStart(), num switch
				{
					1 => ConsoleColor.DarkYellow,
					0 => ConsoleColor.DarkGreen,
					_ => ConsoleColor.DarkGray,
				}));
			}
			flag |= (bool)value[1];
		}
		list.Add(Waves());
		if (flag)
		{
			list.Add(new Line().Add("Something is missing. Send BepInEx\\Hypnogoogic-report.txt and BepInEx\\LogOutput.log on our Discord: https://discord.gg/QygN9rEKEw", ConsoleColor.DarkRed));
		}
		list.Add(new Line());
		string text = string.Join("\n", list.Select((Line l) => l.Text));
		if (!((string)State["printed"] == text))
		{
			State["printed"] = text;
			Write(list);
		}
	}

	private static Line Waves()
	{
		return new Line().Add(string.Concat(from i in Enumerable.Range(0, 49)
			select (i % 2 != 0) ? "~" : "≈"), ConsoleColor.DarkCyan);
	}

	private static Line Row(string label, ConsoleColor colour, string value, ConsoleColor valueColour)
	{
		return new Line().Add("  » ", ConsoleColor.DarkGray).Add(label, colour).Add(" " + new string('·', Math.Max(2, 34 - label.Length)) + " ", ConsoleColor.DarkGray)
			.Add(value, valueColour);
	}

	private static List<Line> Head()
	{
		return new List<Line>
		{
			new Line(),
			Waves(),
			new Line().Add("  ▄▀▄▀   ", ConsoleColor.DarkCyan).Add("H Y P N O G O O G I C   M O D S", (ConsoleColor)(-1)).Add("   ▀▄▀▄", ConsoleColor.DarkCyan),
			Waves()
		};
	}

	private static void Write(List<Line> lines)
	{
		if (source == null)
		{
			source = BepInEx.Logging.Logger.CreateLogSource("Hypnogoogic");
		}
		StringBuilder stringBuilder = new StringBuilder();
		foreach (Line line in lines)
		{
			stringBuilder.Append('\n').Append(line.Text.TrimEnd());
		}
		TextWriter textWriter = null;
		MethodInfo methodInfo = null;
		try
		{
			Type type = typeof(Paths).Assembly.GetType("BepInEx.ConsoleManager");
			methodInfo = type?.GetMethod("SetConsoleColor", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			object obj = type?.GetProperty("ConsoleActive", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null, null);
			bool flag = default;
			int num;
			if (obj is bool)
			{
				flag = (bool)obj;
				num = 1;
			}
			else
			{
				num = 0;
			}
			if (((uint)num & (flag ? 1u : 0u)) != 0)
			{
				textWriter = type.GetProperty("ConsoleStream", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null, null) as TextWriter;
			}
		}
		catch (Exception)
		{
			textWriter = null;
		}
		if (textWriter == null || methodInfo == null)
		{
			source.LogInfo(stringBuilder.ToString());
			return;
		}
		LogEventArgs eventArgs = new LogEventArgs(stringBuilder.ToString(), LogLevel.Info, source);
		ILogListener[] array = BepInEx.Logging.Logger.Listeners.ToArray();
		foreach (ILogListener logListener in array)
		{
			if (!(logListener is ConsoleLogListener))
			{
				try
				{
					logListener.LogEvent(source, eventArgs);
				}
				catch (Exception)
				{
				}
			}
		}
		try
		{
			if (TrueColour())
			{
				StringBuilder stringBuilder2 = new StringBuilder();
				foreach (Line line2 in lines)
				{
					foreach (KeyValuePair<string, ConsoleColor> item in line2)
					{
						stringBuilder2.Append("\u001b[").Append(Escape(item.Value)).Append('m')
							.Append(item.Key);
					}
					stringBuilder2.Append("\u001b[0m").Append(Environment.NewLine);
				}
				textWriter.Write(stringBuilder2.ToString());
			}
			else
			{
				foreach (Line line3 in lines)
				{
					foreach (KeyValuePair<string, ConsoleColor> item2 in line3)
					{
						textWriter.Flush();
						methodInfo.Invoke(null, new object[1] { (item2.Value == (ConsoleColor)(-1)) ? ConsoleColor.DarkMagenta : item2.Value });
						textWriter.Write(item2.Key);
					}
					textWriter.Write(Environment.NewLine);
				}
			}
			textWriter.Flush();
		}
		catch (Exception)
		{
		}
		finally
		{
			try
			{
				methodInfo.Invoke(null, new object[1] { ConsoleColor.Gray });
			}
			catch (Exception)
			{
			}
		}
	}

	private static string Escape(ConsoleColor colour)
	{
		return colour switch
		{
			(ConsoleColor)(-1) => "38;2;169;139;176",
			ConsoleColor.Black => "30",
			ConsoleColor.DarkRed => "31",
			ConsoleColor.DarkGreen => "32",
			ConsoleColor.DarkYellow => "33",
			ConsoleColor.DarkBlue => "34",
			ConsoleColor.DarkMagenta => "35",
			ConsoleColor.DarkCyan => "36",
			ConsoleColor.DarkGray => "90",
			ConsoleColor.Red => "91",
			ConsoleColor.Green => "92",
			ConsoleColor.Yellow => "93",
			ConsoleColor.Blue => "94",
			ConsoleColor.Magenta => "95",
			ConsoleColor.Cyan => "96",
			ConsoleColor.White => "97",
			_ => "37",
		};
	}

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr CreateFileW(string name, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);

	[DllImport("kernel32.dll")]
	private static extern bool GetConsoleMode(IntPtr console, out uint mode);

	[DllImport("kernel32.dll")]
	private static extern bool SetConsoleMode(IntPtr console, uint mode);

	[DllImport("kernel32.dll")]
	private static extern bool CloseHandle(IntPtr handle);

	private static bool TrueColour()
	{
		try
		{
			IntPtr intPtr = CreateFileW("CONOUT$", 3221225472u, 3u, IntPtr.Zero, 3u, 0u, IntPtr.Zero);
			if (intPtr == (IntPtr)(-1))
			{
				return false;
			}
			bool result = GetConsoleMode(intPtr, out var mode) && ((mode & 4) != 0 || SetConsoleMode(intPtr, mode | 4));
			CloseHandle(intPtr);
			return result;
		}
		catch (Exception)
		{
			return false;
		}
	}
}
