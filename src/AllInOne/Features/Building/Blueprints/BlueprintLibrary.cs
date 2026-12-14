using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace AllInOne;

// Paths come only from the local directory listing. No file names travel over RPC.
internal sealed class BlueprintLibrary
{
	internal enum Problem { None, Invalid, Duplicate, Changed, Unreadable, Skipped, ReadOnly, FileError }
	internal readonly List<FileInfo> Files = new();
	internal FileInfo Selected { get; private set; }
	internal Blueprint Current { get; private set; }
	internal Vector3 Extents { get; private set; }
	internal bool Legacy { get; private set; }
	internal Problem Error { get; private set; }

	internal static bool FileError(Exception error) =>
		error is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException
			or NotSupportedException or System.Security.SecurityException;

	internal void Refresh(string preferred = null)
	{
		Files.Clear();
		Selected = null;
		Current = null;
		Error = Problem.None;
		Legacy = false;
		try
		{
			Collect(DataPaths.Blueprints, DataPaths.BlueprintExtension);
			if (Files.Count == 0)
			{
				Collect(DataPaths.LegacyBlueprints, ".vtbp");
				Legacy = Files.Count > 0;
			}
			var previous = Files.Find(file => file.FullName == preferred);
			if (previous != null && Select(previous)) return;
			foreach (var file in Files)
			{
				if (file == previous || !Select(file)) continue;
				if (previous != null || file != Files[0]) Error = Problem.Skipped;
				return;
			}
			if (Files.Count != 0) Selected = Files[0];
		}
		catch (Exception ex) when (FileError(ex))
		{
			Files.Clear();
			Error = Problem.FileError;
		}
	}

	private void Collect(string folder, string extension)
	{
		var root = new DirectoryInfo(folder);
		if (!root.Exists) return;
		if ((root.Attributes & FileAttributes.ReparsePoint) != 0) throw new IOException();
		Files.AddRange(root.EnumerateFiles()
			.Where(f => f.Extension.Equals(extension, StringComparison.OrdinalIgnoreCase) &&
				(f.Attributes & FileAttributes.ReparsePoint) == 0)
			.OrderByDescending(f => f.LastWriteTimeUtc).ThenBy(f => f.Name, StringComparer.Ordinal));
	}

	internal bool Select(FileInfo file)
	{
		if (!Files.Contains(file)) return false;
		Selected = file;
		Current = null;
		Error = Problem.None;
		try
		{
			if (!CheckSelection()) return false;
			Current = Blueprint.Load(file.FullName);
			Extents = Current.Extents();
			return true;
		}
		catch (Exception ex) when (FileError(ex)) { return Fail(Problem.Unreadable); }
	}

	internal bool CheckSelection()
	{
		if (Selected == null) return false;
		try
		{
			if (Unchanged()) return true;
			Current = null;
			return Fail(Problem.Changed);
		}
		catch (Exception ex) when (FileError(ex))
		{
			Current = null;
			return Fail(Problem.FileError);
		}
	}

	private bool Unchanged()
	{
		var now = new FileInfo(Selected.FullName);
		return now.Exists && (now.Attributes & FileAttributes.ReparsePoint) == 0 &&
			(now.Directory.Attributes & FileAttributes.ReparsePoint) == 0 &&
			now.Length == Selected.Length && now.LastWriteTimeUtc == Selected.LastWriteTimeUtc;
	}

	private bool Fail(Problem problem)
	{
		Error = problem;
		return false;
	}

	// Both Windows and Unix names must stay within the library, even when copied between systems.
	private static bool ValidName(string name) =>
		!string.IsNullOrWhiteSpace(name) && name.Length <= 64 && !name.EndsWith(".", StringComparison.Ordinal) &&
		!name.EndsWith(DataPaths.BlueprintExtension, StringComparison.OrdinalIgnoreCase) &&
		!name.Any(c => char.IsControl(c) || "<>:\"/\\|?*".Contains(c)) &&
		!Regex.IsMatch(name, @"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(\.|$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

	internal bool Rename(string name)
	{
		name = name?.Trim();
		if (!ValidName(name)) return Fail(Problem.Invalid);
		string target = Path.Combine(DataPaths.Blueprints, name + DataPaths.BlueprintExtension);
		if (Files.Any(file => file.FullName.Equals(target, StringComparison.OrdinalIgnoreCase)))
			return Fail(Problem.Duplicate);
		return Change(target);
	}

	internal bool Delete() => Change(null);

	private bool Change(string target)
	{
		if (Legacy || Selected == null) return Fail(Problem.ReadOnly);
		if (!CheckSelection()) return false;
		try
		{
			if (target == null) File.Delete(Selected.FullName);
			else File.Move(Selected.FullName, target);
			Refresh(target);
			return true;
		}
		catch (Exception ex) when (FileError(ex)) { return Fail(Problem.FileError); }
	}
}
