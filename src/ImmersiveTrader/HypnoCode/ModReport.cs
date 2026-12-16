using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace HypnoCode;

internal static class ModReport
{
	private sealed class Listener : ILogListener, IDisposable
	{
		public void LogEvent(object sender, LogEventArgs e)
		{
			if (e == null || (e.Level & (LogLevel.Fatal | LogLevel.Error | LogLevel.Warning)) == 0)
			{
				return;
			}
			string text = Convert.ToString(e.Data) ?? "";
			if ((e.Level & (LogLevel.Fatal | LogLevel.Error)) != 0)
			{
				KeepError(text);
			}
			if (text.Length > 800)
			{
				text = text.Substring(0, 800) + " ...";
			}
			string item = DateTime.Now.ToString("HH:mm:ss") + " [" + e.Level.ToString() + ": " + ((e.Source != null) ? e.Source.SourceName : "?") + "] " + text.Replace("\r", "").Replace("\n", " | ");
			lock (recent)
			{
				recent.Enqueue(item);
				while (recent.Count > 200)
				{
					recent.Dequeue();
				}
			}
		}

		public void Dispose()
		{
		}
	}

	private const int Keep = 200;

	private static readonly Queue<string> recent = new Queue<string>();

	private static Listener listener;

	internal const string CommonFile = "Hypnogoogic-report.txt";

	internal static readonly List<Action<StringBuilder>> Top = new List<Action<StringBuilder>>();

	internal static readonly List<Action<StringBuilder>> Extra = new List<Action<StringBuilder>>();

	private const int ErrorsKept = 50;

	private const int ErrorLength = 8000;

	private static readonly List<string> errors = new List<string>();

	private static readonly Dictionary<string, int> errorCounts = new Dictionary<string, int>(StringComparer.Ordinal);

	private static readonly Regex Dmd = new Regex("DMD<(?:[^<>]*<)?([^<>:]+)::([^<>]+?)>");

	private static readonly Regex Patched = new Regex("([\\w\\.\\+/]+)::?([\\w]+)_Patch\\d+");

	private static readonly Regex Frame = new Regex("^\\s*(?:at\\s+)?(?:\\(wrapper [^)]*\\)\\s*)?([\\w\\.\\+/`<>\\[\\]|]+?)[\\.:](\\.?c?ctor|[\\w<>|`]+)\\s*(?:\\[[^\\]]*\\]\\s*)?\\(");

	internal static void StartLog()
	{
		if (listener == null)
		{
			listener = new Listener();
			Logger.Listeners.Add(listener);
		}
	}

	internal static bool IsHypnogoogic(string guid)
	{
		if (guid != null)
		{
			if (!guid.StartsWith("p0kahontazz.", StringComparison.OrdinalIgnoreCase))
			{
				return guid == "pl.rootsandremedies.foods";
			}
			return true;
		}
		return false;
	}

	internal static string GameType()
	{
		ZNet instance = ZNet.instance;
		if (instance == null)
		{
			return "main menu (no world)";
		}
		if (!instance.IsServer())
		{
			return "client on a server";
		}
		if (instance.IsDedicated())
		{
			return "dedicated server";
		}
		bool flag = true;
		try
		{
			FieldInfo field = typeof(ZNet).GetField("m_openServer", BindingFlags.Static | BindingFlags.NonPublic);
			if (field != null)
			{
				flag = (bool)field.GetValue(null);
			}
		}
		catch
		{
		}
		if (!flag)
		{
			return "single player";
		}
		return "host (others can join)";
	}

	internal static void Head(StringBuilder sb, string title)
	{
		sb.AppendLine("=== " + title + " ===");
		sb.AppendLine("Written: " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss") + " UTC");
		try
		{
			sb.AppendLine("Valheim: " + Version.GetVersionString());
		}
		catch
		{
			sb.AppendLine("Valheim: ?");
		}
		sb.AppendLine("Game: " + GameType());
		try
		{
			if (ZNet.instance != null && ZNet.instance.GetWorldName() != null)
			{
				sb.AppendLine("World: " + ZNet.instance.GetWorldName());
			}
		}
		catch
		{
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null)
		{
			sb.AppendLine("Character: " + localPlayer.GetPlayerName() + " (player id " + localPlayer.GetPlayerID() + ")");
		}
		sb.AppendLine();
	}

	internal static void Plugins(StringBuilder sb)
	{
		List<PluginInfo> list = Chainloader.PluginInfos.Values.Where((PluginInfo p) => p != null && p.Metadata != null).OrderBy((PluginInfo p) => p.Metadata.GUID, StringComparer.OrdinalIgnoreCase).ToList();
		sb.AppendLine("--- Hypnogoogic mods ---");
		foreach (PluginInfo item in list.Where((PluginInfo p) => IsHypnogoogic(p.Metadata.GUID)))
		{
			sb.AppendLine(item.Metadata.Name + " " + item.Metadata.Version?.ToString() + "  (" + item.Metadata.GUID + ")");
		}
		sb.AppendLine();
		sb.AppendLine("--- Known mods (how ours work with them, see Compat) ---");
		List<string> list2 = Compat.Lines();
		if (list2.Count == 0)
		{
			sb.AppendLine("(none installed)");
		}
		foreach (string item2 in list2)
		{
			sb.AppendLine(item2);
		}
		sb.AppendLine();
		sb.AppendLine("--- All plugins (" + list.Count + ") ---");
		foreach (PluginInfo item3 in list)
		{
			sb.AppendLine(item3.Metadata.GUID + "  " + item3.Metadata.Version?.ToString() + "  " + item3.Metadata.Name);
		}
		sb.AppendLine();
	}

	internal static void ChangedSettings(StringBuilder sb, ConfigFile config, string title)
	{
		sb.AppendLine("--- " + title + ": settings changed from the default ---");
		int num = 0;
		if (config != null)
		{
			foreach (KeyValuePair<ConfigDefinition, ConfigEntryBase> item in from p in config
				orderby p.Key.Section, p.Key.Key
				select p)
			{
				ConfigEntryBase value = item.Value;
				if (value != null && !object.Equals(value.BoxedValue, value.DefaultValue))
				{
					string text = item.Key.Section + "." + item.Key.Key;
					string text2 = item.Key.Key.ToLowerInvariant();
					bool flag = value.SettingType == typeof(string) && (text2.Contains("key") || text2.Contains("token") || text2.Contains("password") || text2.Contains("secret") || text2.Contains("webhook"));
					sb.AppendLine(text + " = " + (flag ? "(hidden)" : value.GetSerializedValue()) + "   (default " + (flag ? "(hidden)" : ((value.DefaultValue != null) ? Convert.ToString(value.DefaultValue) : "none")) + ")");
					num++;
				}
			}
		}
		if (num == 0)
		{
			sb.AppendLine("(none)");
		}
		sb.AppendLine();
	}

	internal static void RecentLog(StringBuilder sb)
	{
		string[] array;
		lock (recent)
		{
			array = recent.ToArray();
		}
		sb.AppendLine("--- Last " + array.Length + " warnings and errors of the log (all mods) ---");
		if (listener == null)
		{
			sb.AppendLine("(not kept: the log was not watched)");
		}
		string[] array2 = array;
		foreach (string value in array2)
		{
			sb.AppendLine(value);
		}
		sb.AppendLine();
	}

	internal static void RegisterCommand()
	{
		StartLog();
		new Terminal.ConsoleCommand("hypno", "hypno report - writes BepInEx/Hypnogoogic-report.txt (game, mods, settings, last warnings) to send with a bug report", (Terminal.ConsoleEventArgs args) =>
		{
			if (args.Length < 2 || !string.Equals(args[1], "report", StringComparison.OrdinalIgnoreCase))
			{
				if (args.Context != null)
				{
					args.Context.AddString("Usage: hypno report");
				}
				return;
			}
			try
			{
				string text = WriteCommon();
				if (args.Context != null)
				{
					args.Context.AddString("Report written: " + text + " - send this file with your bug report (it holds no account name or secrets).");
				}
			}
			catch (Exception ex)
			{
				if (args.Context != null)
				{
					args.Context.AddString("The report could not be written: " + ex.Message);
				}
			}
		});
	}

	internal static string WriteCommon()
	{
		StringBuilder stringBuilder = new StringBuilder();
		Head(stringBuilder, "Hypnogoogic mods report");
		Sections(stringBuilder, Top);
		Plugins(stringBuilder);
		foreach (PluginInfo item in Chainloader.PluginInfos.Values.Where((PluginInfo p) => p != null && p.Metadata != null && p.Instance != null && IsHypnogoogic(p.Metadata.GUID)).OrderBy((PluginInfo p) => p.Metadata.Name, StringComparer.OrdinalIgnoreCase))
		{
			ChangedSettings(stringBuilder, item.Instance.Config, item.Metadata.Name + " " + item.Metadata.Version);
		}
		Sections(stringBuilder, new List<Action<StringBuilder>> { Collisions, ErrorsByClass });
		Sections(stringBuilder, Extra);
		RecentLog(stringBuilder);
		return Write("Hypnogoogic-report.txt", stringBuilder.ToString());
	}

	private static void Sections(StringBuilder sb, List<Action<StringBuilder>> sections)
	{
		Action<StringBuilder>[] array = sections.ToArray();
		foreach (Action<StringBuilder> action in array)
		{
			try
			{
				action(sb);
			}
			catch (Exception ex)
			{
				sb.AppendLine("(a report section failed: " + ex.Message + ")");
			}
		}
	}

	private static Dictionary<Assembly, BepInPlugin> ByAssembly()
	{
		Dictionary<Assembly, BepInPlugin> dictionary = new Dictionary<Assembly, BepInPlugin>();
		foreach (PluginInfo value in Chainloader.PluginInfos.Values)
		{
			if (value != null && value.Metadata != null && (object)value.Instance != null)
			{
				dictionary[value.Instance.GetType().Assembly] = value.Metadata;
			}
		}
		return dictionary;
	}

	private static string ModName(Assembly assembly, Dictionary<Assembly, BepInPlugin> map)
	{
		if (!map.TryGetValue(assembly, out var value))
		{
			return assembly.GetName().Name + " (not a plugin)";
		}
		return value.Name + " " + value.Version?.ToString() + " (" + value.GUID + ")";
	}

	private static string Method(MethodBase m)
	{
		return ((m.DeclaringType != null) ? m.DeclaringType.FullName : "?") + "." + m.Name;
	}

	private static bool Ours(Patch p, Dictionary<Assembly, BepInPlugin> map)
	{
		if (map.TryGetValue(p.PatchMethod.DeclaringType.Assembly, out var value))
		{
			return IsHypnogoogic(value.GUID);
		}
		return false;
	}

	private static List<Patch> AllPatches(Patches info)
	{
		return (from p in info.Prefixes.Concat(info.Postfixes).Concat(info.Transpilers).Concat(info.Finalizers)
			where p.PatchMethod != null && p.PatchMethod.DeclaringType != null
			select p).ToList();
	}

	internal static void Patchers(StringBuilder sb, IEnumerable<MethodBase> methods)
	{
		Dictionary<Assembly, BepInPlugin> map = ByAssembly();
		foreach (MethodBase item in methods.Where((MethodBase m) => m != null))
		{
			Patches patchInfo = Harmony.GetPatchInfo(item);
			List<Patch> list = ((patchInfo == null) ? new List<Patch>() : (from p in AllPatches(patchInfo)
				where !Ours(p, map)
				select p).ToList());
			sb.AppendLine(Method(item) + ((list.Count == 0) ? ": no other mod patches it" : ":"));
			foreach (Patch item2 in list)
			{
				sb.AppendLine("    " + ModName(item2.PatchMethod.DeclaringType.Assembly, map) + "  " + Method(item2.PatchMethod));
			}
		}
	}

	private static void Collisions(StringBuilder sb)
	{
		sb.AppendLine("--- Collisions with other mods (the method of the game <- their mod, class and method) ---");
		Dictionary<Assembly, BepInPlugin> map = ByAssembly();
		int num = 0;
		foreach (MethodBase item in Harmony.GetAllPatchedMethods().ToList())
		{
			Patches patchInfo = Harmony.GetPatchInfo(item);
			if (patchInfo == null)
			{
				continue;
			}
			List<Patch> list = patchInfo.Prefixes.Where((Patch p) => Real(p) && Ours(p, map)).ToList();
			List<Patch> list2 = patchInfo.Transpilers.Where((Patch p) => Real(p) && Ours(p, map)).ToList();
			List<(Patch, string, Patch)> list3 = new List<(Patch, string, Patch)>();
			if (list.Count > 0)
			{
				foreach (Patch item2 in patchInfo.Prefixes.Where((Patch p) => Theirs(p) && p.PatchMethod.ReturnType == typeof(bool)))
				{
					list3.Add((item2, "its prefix can skip ours", list[0]));
				}
			}
			if (list2.Count > 0)
			{
				foreach (Patch item3 in patchInfo.Transpilers.Where(Theirs))
				{
					list3.Add((item3, "both rewrite the code", list2[0]));
				}
			}
			foreach (var item4 in list3)
			{
				num++;
				sb.AppendLine(Method(item) + "  <-  " + ModName(item4.Item1.PatchMethod.DeclaringType.Assembly, map) + "  " + Method(item4.Item1.PatchMethod) + "  [" + item4.Item2 + "]  ours: " + ModName(item4.Item3.PatchMethod.DeclaringType.Assembly, map) + "  " + Method(item4.Item3.PatchMethod));
			}
		}
		if (num == 0)
		{
			sb.AppendLine("(none seen)");
		}
		sb.AppendLine();
		static bool Real(Patch p)
		{
			if (p.PatchMethod != null)
			{
				return p.PatchMethod.DeclaringType != null;
			}
			return false;
		}
		bool Theirs(Patch p)
		{
			if (Real(p) && !Ours(p, map))
			{
				return !(p.owner ?? "").StartsWith("com.jotunn", StringComparison.OrdinalIgnoreCase);
			}
			return false;
		}
	}

	private static void KeepError(string text)
	{
		if (text.Length > 8000)
		{
			text = text.Substring(0, 8000);
		}
		lock (errors)
		{
			if (errorCounts.TryGetValue(text, out var value))
			{
				errorCounts[text] = value + 1;
			}
			else if (errors.Count < 50)
			{
				errors.Add(text);
				errorCounts[text] = 1;
			}
		}
	}

	private static void ErrorsByClass(StringBuilder sb)
	{
		sb.AppendLine("--- Errors by mod, class and method ---");
		List<KeyValuePair<string, int>> list;
		lock (errors)
		{
			list = errors.Select((string t) => new KeyValuePair<string, int>(t, errorCounts[t])).ToList();
		}
		if (list.Count == 0)
		{
			sb.AppendLine("(no errors)");
			sb.AppendLine();
			return;
		}
		Dictionary<Assembly, BepInPlugin> dictionary = ByAssembly();
		Dictionary<string, Assembly> dictionary2 = new Dictionary<string, Assembly>(StringComparer.Ordinal);
		foreach (Assembly key2 in dictionary.Keys)
		{
			Type[] array;
			try
			{
				array = key2.GetTypes();
			}
			catch (ReflectionTypeLoadException ex)
			{
				array = ex.Types.Where((Type t) => t != null).ToArray();
			}
			catch (Exception)
			{
				continue;
			}
			Type[] array2 = array;
			foreach (Type type in array2)
			{
				if (type.FullName != null)
				{
					dictionary2[type.FullName.Replace('+', '.')] = key2;
				}
			}
		}
		Dictionary<string, List<MethodBase>> dictionary3 = new Dictionary<string, List<MethodBase>>(StringComparer.Ordinal);
		foreach (MethodBase allPatchedMethod in Harmony.GetAllPatchedMethods())
		{
			if (!(allPatchedMethod.DeclaringType == null))
			{
				string key = allPatchedMethod.DeclaringType.Name + "." + allPatchedMethod.Name;
				if (!dictionary3.TryGetValue(key, out var value))
				{
					value = (dictionary3[key] = new List<MethodBase>());
				}
				value.Add(allPatchedMethod);
			}
		}
		foreach (KeyValuePair<string, int> item2 in list)
		{
			string[] array3 = item2.Key.Replace("\r", "").Split('\n');
			sb.AppendLine(((item2.Value > 1) ? ("[" + item2.Value + " times] ") : "") + array3[0]);
			HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
			List<string> list3 = new List<string>();
			List<string> list4 = new List<string>();
			string[] array4 = array3;
			foreach (string input in array4)
			{
				Match match = Dmd.Match(input);
				if (!match.Success)
				{
					match = Patched.Match(input);
				}
				if (match.Success)
				{
					string text = match.Groups[1].Value.Replace('+', '.').Replace('/', '.');
					string text2 = text.Substring(text.LastIndexOf('.') + 1) + "." + match.Groups[2].Value;
					if (!hashSet.Add("game " + text2) || !dictionary3.TryGetValue(text2, out var value2))
					{
						continue;
					}
					foreach (MethodBase item3 in value2)
					{
						Patches patchInfo = Harmony.GetPatchInfo(item3);
						if (patchInfo == null)
						{
							continue;
						}
						list4.Add("  in " + Method(item3) + " - patched by:");
						foreach (Patch item4 in AllPatches(patchInfo))
						{
							list4.Add("      " + ModName(item4.PatchMethod.DeclaringType.Assembly, dictionary) + "  " + Method(item4.PatchMethod));
						}
					}
					continue;
				}
				Match match2 = Frame.Match(input);
				if (!match2.Success)
				{
					continue;
				}
				string text3 = match2.Groups[1].Value.Replace('+', '.').Replace('/', '.');
				if (dictionary2.TryGetValue(text3, out var value3))
				{
					string item = "  mod: " + ModName(value3, dictionary) + "  class " + text3 + "  method " + match2.Groups[2].Value;
					if (hashSet.Add(item) && list3.Count < 8)
					{
						list3.Add(item);
					}
				}
			}
			foreach (string item5 in list3)
			{
				sb.AppendLine(item5);
			}
			foreach (string item6 in list4.Take(30))
			{
				sb.AppendLine(item6);
			}
			if (list3.Count == 0 && list4.Count == 0)
			{
				sb.AppendLine("  (no class of a mod in the trace)");
			}
		}
		sb.AppendLine();
	}

	internal static string Write(string fileName, string text)
	{
		string text2 = Path.Combine(Paths.BepInExRootPath, fileName);
		File.WriteAllText(text2, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		return text2;
	}
}
