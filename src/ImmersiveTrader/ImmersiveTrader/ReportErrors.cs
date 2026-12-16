using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BepInEx;
using BepInEx.Logging;
using UnityEngine;

namespace ImmersiveTrader;

internal static class ReportErrors
{
	private sealed class Entry
	{
		internal string Text = "";

		internal string First = "";

		internal string Last = "";

		internal int Count;
	}

	private sealed class Listener : ILogListener, IDisposable
	{
		public void LogEvent(object sender, LogEventArgs e)
		{
			if (e == null || (e.Level & (LogLevel.Fatal | LogLevel.Error)) == 0)
			{
				return;
			}
			string text = "[" + e.Level.ToString() + ": " + ((e.Source != null) ? e.Source.SourceName : "?") + "] " + (Convert.ToString(e.Data) ?? "").Replace("\r", "").TrimEnd();
			if (text.Length > 8000)
			{
				text = text.Substring(0, 8000) + " ...";
			}
			string text2 = DateTime.Now.ToString("HH:mm:ss");
			bool flag = false;
			lock (Gate)
			{
				if (ByText.TryGetValue(text, out Entry value))
				{
					value.Count++;
					value.Last = text2;
				}
				else if (Entries.Count >= 50)
				{
					_notKept++;
				}
				else
				{
					Entry entry = new Entry
					{
						Text = text,
						First = text2,
						Last = text2,
						Count = 1
					};
					Entries.Add(entry);
					ByText[text] = entry;
					flag = true;
				}
			}
			if (flag)
			{
				Save();
			}
		}

		public void Dispose()
		{
		}
	}

	private const int MaxDifferent = 50;

	private const int MaxLength = 8000;

	private static readonly object Gate = new object();

	private static readonly List<Entry> Entries = new List<Entry>();

	private static readonly Dictionary<string, Entry> ByText = new Dictionary<string, Entry>(StringComparer.Ordinal);

	private static int _notKept;

	private static string _started = "";

	private static bool _watching;

	private static string Current => Path.Combine(Paths.BepInExRootPath, "ImmersiveTrader-errors.txt");

	private static string Previous => Path.Combine(Paths.BepInExRootPath, "ImmersiveTrader-errors-previous.txt");

	internal static void Start()
	{
		if (_watching)
		{
			return;
		}
		_watching = true;
		_started = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
		try
		{
			if (File.Exists(Current))
			{
				File.Copy(Current, Previous, overwrite: true);
			}
			else if (File.Exists(Previous))
			{
				File.Delete(Previous);
			}
		}
		catch (Exception)
		{
		}
		Save();
		BepInEx.Logging.Logger.Listeners.Add(new Listener());
		Application.quitting += Save;
	}

	private static string Text()
	{
		StringBuilder stringBuilder = new StringBuilder();
		lock (Gate)
		{
			stringBuilder.AppendLine("Session started " + _started);
			if (Entries.Count == 0)
			{
				stringBuilder.AppendLine("(no errors)");
			}
			foreach (Entry entry in Entries)
			{
				stringBuilder.AppendLine(entry.First + ((entry.Count > 1) ? $"  ({entry.Count} times, the last at {entry.Last})" : "") + "  " + entry.Text);
			}
			if (_notKept > 0)
			{
				stringBuilder.AppendLine($"({_notKept} more errors were not kept: only {50} different ones are)");
			}
		}
		return stringBuilder.ToString();
	}

	private static void Save()
	{
		try
		{
			File.WriteAllText(Current, Text(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		}
		catch (Exception)
		{
		}
	}

	internal static void Report(StringBuilder sb)
	{
		Save();
		sb.AppendLine("--- Errors of this session, with stack traces (all mods) ---");
		sb.Append(Text());
		sb.AppendLine();
		sb.AppendLine("--- Errors of the session before, with stack traces (all mods) ---");
		string text = "";
		try
		{
			if (File.Exists(Previous))
			{
				text = File.ReadAllText(Previous);
			}
		}
		catch (Exception ex)
		{
			text = "(the file could not be read: " + ex.Message + ")\n";
		}
		if (text.Length == 0)
		{
			sb.AppendLine("(no file from an earlier session)");
		}
		else
		{
			sb.Append(text);
		}
		sb.AppendLine();
	}
}
