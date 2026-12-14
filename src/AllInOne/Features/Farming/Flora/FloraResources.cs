// Adapted from PlantEverything 1.21.4 by Advize. See Modules.md for provenance.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace AllInOne.Flora;

internal static class FloraResources
{
	private static DateTime? lastRead;
	private static float nextCheck;
	private static bool wasRemote;
	private static bool dirty = true;

	internal static void Invalidate() => dirty = true;

	internal static void Poll()
	{
		if (Settings.Remote)
		{
			wasRemote = true;
			return;
		}
		if (dirty || wasRemote || (StaticMembers.config.EnableExtraResources && Time.unscaledTime >= nextCheck))
			Refresh();
	}

	internal static void Refresh()
	{
		if (Settings.Remote) return;
		nextCheck = Time.unscaledTime + 2f;
		if (dirty || wasRemote) lastRead = null;
		dirty = wasRemote = false;
		var sync = StaticMembers.config.SyncedExtraResources;
		if (!StaticMembers.config.EnableExtraResources)
		{
			if (!string.IsNullOrEmpty(sync.Value)) sync.AssignLocalValue("");
			return;
		}

		try
		{
			string file = Path.Combine(StaticMembers.CustomConfigPath, "ExtraResources.json");
			if (!File.Exists(file))
			{
				var examples = StaticContent.GenerateExampleResources().Select(entry => JsonUtility.ToJson(entry, true));
				File.WriteAllText(file, string.Join(";\n\n", examples) + ";\n");
			}
			var modified = File.GetLastWriteTimeUtc(file);
			if (modified == lastRead) return;
			var entries = Parse(File.ReadAllText(file));
			var payload = string.Join(";", entries.Select(entry => JsonUtility.ToJson(entry)));
			if (sync.Value != payload) sync.AssignLocalValue(payload);
			lastRead = modified;
		}
		catch (Exception error)
		{
			AllInOnePlugin.Log.LogWarning(Loc.T("FloraResources.Could_not_read_plant_resources_Keeping_active") + error.Message);
		}
	}

	// PlantEverything's file is a sequence of JSON records separated by semicolons.
	internal static List<ExtraResource> Parse(string data)
	{
		var entries = new List<ExtraResource>();
		if (string.IsNullOrWhiteSpace(data)) return entries;
		var seen = new HashSet<string>(StringComparer.Ordinal);
		foreach (var text in data.Split(';'))
		{
			if (string.IsNullOrWhiteSpace(text)) continue;
			var entry = JsonUtility.FromJson<ExtraResource>(text);
			if (entry.prefabName?.StartsWith("PE_Fake", StringComparison.Ordinal) == true) continue;
			if (!entry.IsValid() || !seen.Add(entry.prefabName))
				throw new InvalidDataException(Loc.T("FloraResources.Invalid_or_duplicate_prefab_name_or_invalid") + entry.prefabName);
			entry.pieceName ??= entry.prefabName;
			entry.pieceDescription ??= "";
			entries.Add(entry);
		}
		return entries;
	}
}
