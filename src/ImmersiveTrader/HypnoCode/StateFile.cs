using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BepInEx;

namespace HypnoCode;

// The data file is authoritative even when it is empty or was deliberately
// removed. Only the explicit admin restore command may read a backup.
internal static class StateFile
{
	internal static Action<string> Info = _ => { };
	internal static Action<string> Warn = _ => { };

	private static readonly object Gate = new();
	private static readonly Dictionary<string, DateTime> LastBackup = new();
	private static readonly Dictionary<string, DateTime> LastCopy = new();
	private const string DayFormat = "yyyy-MM-dd";

	internal static string Folder(string mod)
	{
		string folder = Path.Combine(Paths.BepInExRootPath, "data", mod);
		Directory.CreateDirectory(folder);
		return folder;
	}

	internal static string PathOf(string mod, string file) => Path.Combine(Folder(mod), file);

	internal static string[] ReadLines(string path)
	{
		lock (Gate)
		{
			if (!File.Exists(path)) return Array.Empty<string>();
			DailyBackup(Path.GetDirectoryName(path));
			return File.ReadAllLines(path);
		}
	}

	internal static void Append(string path, string line)
	{
		lock (Gate)
		{
			DailyBackup(Path.GetDirectoryName(path));
			File.AppendAllText(path, line + Environment.NewLine);
			KeepLatest(path, false);
		}
	}

	internal static void Rewrite(string path, IEnumerable<string> lines)
	{
		lock (Gate)
		{
			DailyBackup(Path.GetDirectoryName(path));
			string temp = path + ".tmp";
			File.WriteAllLines(temp, lines);
			if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
			else File.Move(temp, path);
			KeepLatest(path, true);
		}
	}

	private static void KeepLatest(string path, bool force)
	{
		try
		{
			var now = DateTime.UtcNow;
			if (!force && LastCopy.TryGetValue(path, out var last) && now - last < TimeSpan.FromMinutes(1)) return;
			string folder = Path.Combine(Path.GetDirectoryName(path), "backups", "latest");
			Directory.CreateDirectory(folder);
			File.Copy(path, Path.Combine(folder, Path.GetFileName(path)), true);
			LastCopy[path] = now;
		}
		catch (Exception ex)
		{
			Warn("State backup failed: " + ex.Message);
		}
	}

	// Older snapshots can contain a camp configuration alongside the ledgers.
	// Neither a new snapshot nor a manual restore may include that configuration.
	private static IEnumerable<string> Files(string dir) =>
		Directory.EnumerateFiles(dir, "ImmersiveTrader-*.txt")
			.Where(path => Path.GetExtension(path).Equals(".txt", StringComparison.OrdinalIgnoreCase));

	private static void DailyBackup(string dir)
	{
		var day = DateTime.Today;
		if (LastBackup.TryGetValue(dir, out var last) && last == day) return;
		try
		{
			string root = Path.Combine(dir, "backups");
			string target = Path.Combine(root, day.ToString(DayFormat, CultureInfo.InvariantCulture));
			if (!Directory.Exists(target) && CopyFiles(dir, target) == 0) return;
			LastBackup[dir] = day;
			foreach (var old in Directory.EnumerateDirectories(root)
				.Where(d => DateTime.TryParseExact(Path.GetFileName(d), DayFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
				.OrderByDescending(d => d, StringComparer.Ordinal).Skip(7).ToArray())
				Directory.Delete(old, true);
		}
		catch (Exception ex)
		{
			Warn("Daily backup failed: " + ex.Message);
		}
	}

	private static int CopyFiles(string source, string target)
	{
		var files = Files(source).ToArray();
		if (files.Length == 0) return 0;
		string staging = target + ".tmp-" + Guid.NewGuid().ToString("N");
		Directory.CreateDirectory(staging);
		foreach (var file in files) File.Copy(file, Path.Combine(staging, Path.GetFileName(file)));
		Directory.Move(staging, target);
		Info($"State files backed up to {target} ({files.Length} files).");
		return files.Length;
	}

	internal static string Snapshot(string dir, string label, out int count)
	{
		lock (Gate)
		{
			string name = label + "-" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fffffff", CultureInfo.InvariantCulture);
			count = CopyFiles(dir, Path.Combine(dir, "backups", name));
			return name;
		}
	}

	internal static List<KeyValuePair<string, string>> Backups(string dir)
	{
		string root = Path.Combine(dir, "backups");
		if (!Directory.Exists(root)) return new();
		return Directory.EnumerateDirectories(root)
			.Where(d => !Path.GetFileName(d).Contains(".tmp-") && Files(d).Any())
			.OrderByDescending(Directory.GetLastWriteTime)
			.Select(d => new KeyValuePair<string, string>(Path.GetFileName(d),
				$"{Directory.GetLastWriteTime(d):yyyy-MM-dd HH:mm}, {Files(d).Count()} state files")).ToList();
	}

	internal static int RestoreFrom(string dir, string name)
	{
		lock (Gate)
		{
			if (string.IsNullOrEmpty(name) || !Backups(dir).Any(pair => pair.Key == name)) return -1;
			// Restoring latest must not change the source files during the read.
			var files = Files(Path.Combine(dir, "backups", name)).ToDictionary(p => Path.GetFileName(p), File.ReadAllLines);
			foreach (var file in files) Rewrite(Path.Combine(dir, file.Key), file.Value);
			return files.Count;
		}
	}

	internal static List<string> Describe(string mod)
	{
		lock (Gate)
		{
			string dir = Folder(mod);
			var result = new List<string> { "State files in " + dir };
			foreach (string path in Files(dir).OrderBy(p => p, StringComparer.Ordinal))
				result.Add($"  {Path.GetFileName(path)}: data {new FileInfo(path).Length} B");
			result.Add($"  backups: {Backups(dir).Count} - 'it backup list'");
			return result;
		}
	}
}
