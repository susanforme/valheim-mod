using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using Common;
using EpicLoot.Config;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace EpicLoot.Patching;

public static class FilePatching
{
	public static string PatchesDirPath = GetPatchesDirectoryPath();

	public static List<string> ConfigFileNames = new List<string>(14)
	{
		"loottables", "magiceffects", "iteminfo", "enchantcosts", "itemnames", "itemsorter", "biomedata", "adventuredata", "legendaries", "abilities",
		"materialconversions", "enchantingupgrades", "shardstones", "shardstoneconversions"
	};

	public static MultiValueDictionary<string, Patch> PatchesPerFile = new MultiValueDictionary<string, Patch>();

	private const string LootTablesTarget = "loottables";

	private static readonly HashSet<string> _warnedLootPatches = new HashSet<string>();

	private static readonly HashSet<string> _warnedNoMatch = new HashSet<string>();

	private static IEnumerable<string> Keys => PatchesPerFile.Keys;

	public static List<string> ReloadAndApplyAllPatches()
	{
		List<string> list = new List<string>(Keys);
		PatchesPerFile.Clear();
		_warnedLootPatches.Clear();
		LoadAllPatches();
		ApplyAllPatches();
		List<string> list2 = new List<string>(Keys);
		foreach (string item in list)
		{
			if (PatchesPerFile.GetValues(item, returnEmptySet: true).Count == 0)
			{
				EpicLoot.LogForce("All patches targeting '" + item + "' were removed; restoring the unpatched default.");
				ELConfig.CreateBaseConfigurations(Path.Combine(ELConfig.GetOverhaulDirectoryPath(), item + ".json"), item + ".json");
				list2.Add(item);
			}
		}
		return list2;
	}

	public static void LoadAllPatches()
	{
		try
		{
			PatchesDirPath = GetPatchesDirectoryPath();
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarning("Unable to Get Patch Directory: " + ex.Message);
			string patchesDirectoryPath = GetPatchesDirectoryPath(debug: true);
			EpicLoot.LogWarning("Attempted path is [" + patchesDirectoryPath + "]");
			return;
		}
		try
		{
			if (!string.IsNullOrEmpty(PatchesDirPath))
			{
				DirectoryInfo directoryInfo = new DirectoryInfo(PatchesDirPath);
				if (directoryInfo.Exists)
				{
					ProcessPatchDirectory(directoryInfo);
				}
			}
		}
		catch (Exception ex2)
		{
			EpicLoot.LogWarning("Unable to Get Patch Directory: " + ex2.Message);
			string patchesDirectoryPath2 = GetPatchesDirectoryPath(debug: true);
			EpicLoot.LogWarning("Attempted PatchesDirPath is [" + PatchesDirPath + "]");
			EpicLoot.LogWarning("Attempted debugPath is [" + patchesDirectoryPath2 + "]");
		}
	}

	public static void ProcessPatchDirectory(DirectoryInfo dir)
	{
		FileInfo[] array = null;
		try
		{
			array = dir.GetFiles("*.json").OrderBy((FileInfo f) => f.Name, StringComparer.OrdinalIgnoreCase).ToArray();
		}
		catch (Exception ex)
		{
			EpicLoot.LogError("Error parsing patch directory (" + dir.Name + "): " + ex.Message);
		}
		if (array != null)
		{
			FileInfo[] array2 = array;
			foreach (FileInfo fileInfo in array2)
			{
				try
				{
					ProcessPatchFile(fileInfo);
				}
				catch (Exception ex2)
				{
					EpicLoot.LogErrorForce("Error processing patch file (" + fileInfo.Name + "): " + ex2.Message);
				}
			}
		}
		DirectoryInfo[] array3 = dir.GetDirectories().OrderBy((DirectoryInfo d) => d.Name, StringComparer.OrdinalIgnoreCase).ToArray();
		foreach (DirectoryInfo directoryInfo in array3)
		{
			try
			{
				ProcessPatchDirectory(directoryInfo);
			}
			catch (Exception ex3)
			{
				EpicLoot.LogErrorForce("Error processing patch directory (" + directoryInfo.Name + "): " + ex3.Message);
			}
		}
	}

	public static void ProcessPatchFile(FileInfo file)
	{
		string text = "";
		string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(file.Name);
		if (ConfigFileNames.Contains(fileNameWithoutExtension))
		{
			text = fileNameWithoutExtension;
		}
		PatchFile patchFile = null;
		try
		{
			patchFile = JsonConvert.DeserializeObject<PatchFile>(File.ReadAllText(file.FullName));
		}
		catch (Exception ex)
		{
			EpicLoot.LogErrorForce("Error parsing patch file (" + file.Name + ")! Error: " + ex.Message);
			return;
		}
		if (patchFile == null)
		{
			EpicLoot.LogErrorForce("Error parsing patch file (" + file.Name + ")! Error: unknown!");
			return;
		}
		string text2 = (patchFile.TargetFile ?? "").Replace(".json", "");
		if (!string.IsNullOrEmpty(text2) && !string.IsNullOrEmpty(text) && text2 != text)
		{
			EpicLoot.LogWarningForce("TargetFile (" + patchFile.TargetFile + ") specified in patch file (" + file.Name + ") does not match! If patch file name matches a config file name, TargetFile is unnecessary.");
		}
		if (!string.IsNullOrEmpty(text2))
		{
			text = text2;
		}
		if (!string.IsNullOrEmpty(text) && !ConfigFileNames.Contains(text))
		{
			EpicLoot.LogErrorForce("TargetFile (" + text + ") specified in patch file (" + file.Name + ") does not exist! " + file.Name + " will not be processed.");
			return;
		}
		if (patchFile.Patches == null)
		{
			EpicLoot.LogErrorForce("Patch file (" + file.Name + ") has no \"Patches\" array; skipping it.");
			return;
		}
		bool flag = string.IsNullOrEmpty(text);
		string author = (string.IsNullOrEmpty(patchFile.Author) ? "<author>" : patchFile.Author);
		bool requireAll = patchFile.RequireAll;
		int priority = patchFile.Priority;
		foreach (Patch patch in patchFile.Patches)
		{
			patch.Require = requireAll || patch.Require;
			if (string.IsNullOrEmpty(patch.Author))
			{
				patch.Author = author;
			}
			if (!string.IsNullOrEmpty(patch.TargetFile))
			{
				patch.TargetFile = patch.TargetFile.Replace(".json", "");
			}
			if (string.IsNullOrEmpty(patch.TargetFile))
			{
				if (flag)
				{
					EpicLoot.LogErrorForce("Patch in file (" + file.Name + ") requires a specified TargetFile!");
					continue;
				}
				patch.TargetFile = text;
			}
			else if (!ConfigFileNames.Contains(patch.TargetFile))
			{
				EpicLoot.LogErrorForce("Patch in file (" + file.Name + ") has unknown specified source file (" + patch.TargetFile + ")!");
				continue;
			}
			if (patch.Priority < 0)
			{
				patch.Priority = priority;
			}
			patch.SourceFile = file.Name;
			EpicLoot.Log($"Adding {patch.Action} patch from {patch.SourceFile} to file {patch.TargetFile} at {patch.Path}");
			PatchesPerFile.Add(patch.TargetFile, patch);
		}
	}

	public static string GetPatchesDirectoryPath(bool debug = false)
	{
		string text = Path.Combine(Paths.ConfigPath, "EpicLoot", "patches");
		if (debug)
		{
			return text;
		}
		return Directory.CreateDirectory(text).FullName;
	}

	public static string BuildPatchedConfig(string targetFile, JObject sourceJson)
	{
		List<Patch> list = (from x in PatchesPerFile.GetValues(targetFile, returnEmptySet: true)
			orderby x.Priority descending
			select x).ThenBy((Patch x) => x.SourceFile, StringComparer.OrdinalIgnoreCase).ToList();
		bool flag = IsLootTablesTarget(targetFile);
		if (flag)
		{
			List<string> list2 = LootTableMigration.NormalizeJson(sourceJson);
			if (list2.Count > 0)
			{
				EpicLoot.Log($"Converted {list2.Count} flat loot table(s) in the default loottables.json.");
			}
		}
		foreach (Patch item in list)
		{
			try
			{
				ApplyPatch(sourceJson, item);
			}
			catch (Exception ex)
			{
				EpicLoot.LogErrorForce("Patch (" + item.SourceFile + ", " + item.Path + ") for (" + item.TargetFile + ") threw and was skipped: " + ex.Message);
			}
			if (flag)
			{
				ConvertLootTablesWrittenByPatch(sourceJson, item);
			}
		}
		return sourceJson.ToString(Formatting.Indented);
	}

	public static void ApplyAllPatches()
	{
		foreach (KeyValuePair<string, List<Patch>> item in PatchesPerFile)
		{
			LoadPatchedJSON(item.Key);
		}
		LogAppliedPatchSummary();
	}

	public static void LogAppliedPatchSummary()
	{
		int count = PatchesPerFile.Count;
		int num = 0;
		foreach (KeyValuePair<string, List<Patch>> item in PatchesPerFile)
		{
			num += item.Value.Count;
		}
		if (num > 0)
		{
			EpicLoot.LogForce($"Applied {num} config patch(es) across {count} config file(s).");
		}
	}

	internal static void LoadPatchedJSON(string filename)
	{
		string text = Path.Combine(ELConfig.GetOverhaulDirectoryPath(), filename + ".json");
		if (PatchesPerFile.GetValues(filename, returnEmptySet: true).Count == 0)
		{
			if (!File.Exists(text) || ELConfig.AlwaysRefreshCoreConfigs.Value)
			{
				ELConfig.CreateBaseConfigurations(text, filename + ".json");
			}
			if (IsLootTablesTarget(filename))
			{
				LootConfigFile.ConvertLegacyFileOnDisk();
			}
			return;
		}
		try
		{
			JObject sourceJson = JObject.Parse(EpicLoot.ReadEmbeddedResourceFile(ELConfig.GetDefaultEmbeddedFileLocation(filename + ".json")));
			string contents = BuildPatchedConfig(filename, sourceJson);
			File.WriteAllText(text, contents);
			EpicLoot.Log("Loaded and applied patches for " + filename + ".json");
		}
		catch (Exception arg)
		{
			EpicLoot.LogWarningForce($"Applying patches for {filename}.json failed!\n {arg}");
		}
	}

	public static void ApplyPatch(JObject json, Patch patch)
	{
		string text = patch.Path;
		bool flag = IsLootTablesTarget(patch.TargetFile);
		if (flag && LootTableMigration.TryRedirectLegacyPath(text, out var redirected))
		{
			WarnLootPatchOnce(patch, "redirect", "Patch (" + patch.SourceFile + ") targets a loot table's deprecated flat path (" + patch.Path + "); it was applied to (" + redirected + ") instead. Please update the patch.");
			text = redirected;
		}
		List<JToken> list = json.SelectTokens(text).ToList();
		if (flag && list.Count == 0)
		{
			WarnMissingLootLevel(json, patch, text);
		}
		if (list.Count == 0 && patch.Action != PatchAction.Remove)
		{
			if (patch.Require)
			{
				EpicLoot.LogErrorForce("Required Patch (" + patch.SourceFile + ") path (" + text + ") failed to select any tokens in target file (" + patch.TargetFile + ")!");
			}
			else if (!flag && _warnedNoMatch.Add(patch.SourceFile + "|" + text))
			{
				EpicLoot.LogWarningForce("Patch (" + patch.SourceFile + ") path (" + text + ") matches nothing in " + patch.TargetFile + "; it does nothing.");
			}
			return;
		}
		JToken value = patch.Value;
		patch.Value = value?.DeepClone();
		try
		{
			ApplyToTokens(list, patch);
		}
		finally
		{
			patch.Value = value;
		}
	}

	private static void ApplyToTokens(List<JToken> selectedTokens, Patch patch)
	{
		foreach (JToken selectedToken in selectedTokens)
		{
			switch (patch.Action)
			{
			case PatchAction.Add:
				ApplyPatch_Add(selectedToken, patch);
				break;
			case PatchAction.Overwrite:
				ApplyPatch_Overwrite(selectedToken, patch);
				break;
			case PatchAction.Remove:
				ApplyPatch_Remove(selectedToken, patch);
				break;
			case PatchAction.Append:
				ApplyPatch_Append(selectedToken, patch);
				break;
			case PatchAction.AppendAll:
				ApplyPatch_Append(selectedToken, patch, appendAll: true);
				break;
			case PatchAction.InsertBefore:
				ApplyPatch_Insert(selectedToken, patch, after: false);
				break;
			case PatchAction.InsertAfter:
				ApplyPatch_Insert(selectedToken, patch, after: true);
				break;
			case PatchAction.RemoveAll:
				ApplyPatch_RemoveAll(selectedToken, patch);
				break;
			case PatchAction.Merge:
				ApplyPatch_Merge(selectedToken, patch);
				break;
			case PatchAction.MultiAdd:
				ApplyPatch_MultiAdd(selectedToken, patch);
				break;
			}
		}
	}

	private static bool IsLootTablesTarget(string targetFile)
	{
		return string.Equals(targetFile, "loottables", StringComparison.OrdinalIgnoreCase);
	}

	private static void WarnLootPatchOnce(Patch patch, string kind, string message)
	{
		if (_warnedLootPatches.Add(kind + "|" + patch.SourceFile + "|" + patch.Path))
		{
			EpicLoot.LogWarningForce(message);
		}
	}

	private static void ConvertLootTablesWrittenByPatch(JObject json, Patch patch)
	{
		List<string> list;
		try
		{
			list = LootTableMigration.NormalizeJson(json);
		}
		catch (Exception ex)
		{
			EpicLoot.LogErrorForce("Converting the loot tables written by patch (" + patch.SourceFile + ", " + patch.Path + ") failed: " + ex.Message);
			return;
		}
		if (list.Count > 0)
		{
			WarnLootPatchOnce(patch, "flat", "Patch (" + patch.SourceFile + ", " + patch.Path + ") wrote " + $"{list.Count} loot table(s) in the deprecated flat Drops/Loot form " + "(" + LootConfigFile.Summarize(list) + "). They were converted to LeveledLoot level 1; please update the patch to write \"LeveledLoot\": [ { \"Level\": 1, \"Drops\": ..., \"Loot\": ... } ] instead.");
		}
	}

	private static void WarnMissingLootLevel(JObject json, Patch patch, string path)
	{
		if (!LootTableMigration.TryGetLevelFilter(path, out var tablesPath, out var level))
		{
			return;
		}
		List<JToken> list;
		try
		{
			list = json.SelectTokens(tablesPath).ToList();
		}
		catch (Exception)
		{
			return;
		}
		List<string> list2 = new List<string>();
		foreach (JToken item in list)
		{
			if (item is JObject jObject && jObject["LeveledLoot"] is JArray source)
			{
				string text = string.Join(", ", from def in source.OfType<JObject>()
					select (string?)def["Level"]);
				list2.Add((string?)jObject["Object"] + " has level(s) " + text);
			}
		}
		if (list2.Count > 0)
		{
			WarnLootPatchOnce(patch, "level", "Patch (" + patch.SourceFile + ") path (" + patch.Path + ") asks for " + string.Format("loot table level {0}, which does not exist: {1}. Loot tables ", level, string.Join("; ", list2)) + "now define a few anchor levels and scale the rest with StarScaling; target an existing level instead.");
		}
	}

	public static void ApplyPatch_MultiAdd(JToken token, Patch patch)
	{
		if (patch.Value == null)
		{
			EpicLoot.LogErrorForce("Patch (" + patch.SourceFile + ", " + patch.Path + ") has action 'MultiAdd' but has not supplied a Value for the added value! This patch will be ignored!");
		}
		else if (patch.MultiPropertyName == null || patch.MultiPropertyName.Length == 0)
		{
			EpicLoot.LogErrorForce("Patch (" + patch.SourceFile + ", " + patch.Path + ") has action 'MultiAdd' but has not supplied MultiPropertyName! This patch will be ignored!");
		}
		else if (token.Type != JTokenType.Object)
		{
			EpicLoot.LogErrorForce("Patch (" + patch.SourceFile + ", " + patch.Path + ") has action 'MultiAdd' but has selected a token that is not a json Object! This patch will be ignored!");
		}
		else
		{
			string[] multiPropertyName = patch.MultiPropertyName;
			foreach (string property in multiPropertyName)
			{
				Patch_Add(token, property, patch.Value);
			}
		}
	}

	public static void ApplyPatch_Add(JToken token, Patch patch)
	{
		if (patch.Value == null)
		{
			EpicLoot.LogErrorForce("Patch (" + patch.SourceFile + ", " + patch.Path + ") has action 'Add' but has not supplied a json Value! This patch will be ignored!");
		}
		else if (string.IsNullOrEmpty(patch.PropertyName))
		{
			EpicLoot.LogErrorForce("Patch (" + patch.SourceFile + ", " + patch.Path + ") has action 'Add' but has not supplied a PropertyName for the added value! This patch will be ignored!");
		}
		else if (token.Type == JTokenType.Object)
		{
			Patch_Add(token, patch.PropertyName, patch.Value);
		}
		else
		{
			EpicLoot.LogErrorForce("Patch (" + patch.SourceFile + ", " + patch.Path + ") has action 'Add' but has selected a token that is not a json Object! This patch will be ignored!");
		}
	}

	internal static void Patch_Add(JToken token, string property, JToken value)
	{
		JObject jObject = (JObject)token;
		if (jObject.ContainsKey(property))
		{
			JProperty jProperty = jObject.Property(property);
			if (jProperty != null)
			{
				EpicLoot.LogWarning("Patch has action 'Add' but a property with the name (" + property + ") already exists! The property's value will be overwritten");
				jProperty.Value = value;
				return;
			}
		}
		jObject.Add(property, value);
	}

	public static void ApplyPatch_Overwrite(JToken token, Patch patch)
	{
		if (patch.Value == null)
		{
			EpicLoot.LogErrorForce("Patch (" + patch.SourceFile + ", " + patch.Path + ") has action 'Overwrite' but has not supplied a json Value! This patch will be ignored!");
			return;
		}
		if (token.Type == JTokenType.Property)
		{
			((JProperty)token).Value = patch.Value;
			return;
		}
		JContainer? parent = token.Parent;
		if (parent != null && parent.Type == JTokenType.Property)
		{
			((JProperty)token.Parent).Value = patch.Value;
			return;
		}
		EpicLoot.LogErrorForce("Patch (" + patch.SourceFile + ", " + patch.Path + ") has action 'Overwrite' but did not select a json Object Property or Property Value! This patch will be ignored!");
	}

	public static void ApplyPatch_Remove(JToken token, Patch patch)
	{
		if (patch.Value != null)
		{
			EpicLoot.LogWarning("Patch (" + patch.SourceFile + ", " + patch.Path + ") has action 'Remove' but has supplied an unnecessary json Value. (This patch will still be processed)");
		}
		if (token.Parent is JProperty jProperty)
		{
			jProperty.Remove();
		}
		else
		{
			token.Remove();
		}
	}

	public static void ApplyPatch_Append(JToken token, Patch patch, bool appendAll = false)
	{
		string text = (appendAll ? "AppendAll" : "Append");
		if (patch.Value == null)
		{
			EpicLoot.LogErrorForce("Patch (" + patch.SourceFile + ", " + patch.Path + ") has action '" + text + "' but has not supplied a json Value! This patch will be ignored!");
		}
		else if (token.Type == JTokenType.Array)
		{
			if (appendAll)
			{
				if (patch.Value.Type == JTokenType.Array)
				{
					JsonMergeSettings settings = new JsonMergeSettings
					{
						MergeArrayHandling = MergeArrayHandling.Union,
						MergeNullValueHandling = MergeNullValueHandling.Ignore
					};
					((JArray)token).Merge(patch.Value, settings);
				}
				else
				{
					EpicLoot.LogErrorForce("Patch (" + patch.SourceFile + ", " + patch.Path + ") has action 'AppendAll' but has provided a value in the source file that is not a json Array!");
				}
			}
			else
			{
				((JArray)token).Add(patch.Value);
			}
		}
		else
		{
			EpicLoot.LogErrorForce("Patch (" + patch.SourceFile + ", " + patch.Path + ") has action " + text + " but has selected a token in the target file that is not a json Array!");
		}
	}

	public static void ApplyPatch_Insert(JToken token, Patch patch, bool after)
	{
		string text = "Insert" + (after ? "After" : "Before");
		if (patch.Value == null)
		{
			EpicLoot.LogErrorForce("Patch (" + patch.SourceFile + ", " + patch.Path + ") has action '" + text + "' but has not supplied a json Value! This patch will be ignored!");
			return;
		}
		JContainer? parent = token.Parent;
		if (parent != null && parent.Type == JTokenType.Property)
		{
			token = token.Parent;
		}
		JContainer parent2 = token.Parent;
		if (parent2 == null)
		{
			EpicLoot.LogErrorForce("Patch (" + patch.SourceFile + ", " + patch.Path + ") has action '" + text + "' but the parent of the selected token is not a container! This patch will be ignored!");
		}
		else if (parent2.Type == JTokenType.Array)
		{
			if (after)
			{
				token.AddAfterSelf(patch.Value);
			}
			else
			{
				token.AddBeforeSelf(patch.Value);
			}
		}
		else if (parent2.Type == JTokenType.Object)
		{
			if (string.IsNullOrEmpty(patch.PropertyName))
			{
				EpicLoot.LogErrorForce("Patch (" + patch.SourceFile + ", " + patch.Path + ") has action '" + text + "' and has selected a property of a json Object, but not provided a PropertyName! This patch will be ignored!");
			}
			else if (after)
			{
				token.AddAfterSelf(new JProperty(patch.PropertyName, patch.Value));
			}
			else
			{
				token.AddBeforeSelf(new JProperty(patch.PropertyName, patch.Value));
			}
		}
		else
		{
			EpicLoot.LogErrorForce("Patch (" + patch.SourceFile + ", " + patch.Path + ") has action '" + text + "' but the selected token's parent is neither an Array nor an Object! This patch will be ignored!");
		}
	}

	public static void ApplyPatch_RemoveAll(JToken token, Patch patch)
	{
		if (patch.Value != null)
		{
			EpicLoot.LogWarning("Patch (" + patch.SourceFile + ", " + patch.Path + ") has action 'RemoveAll' but has supplied a json Value! (This patch will still be processed)");
		}
		if (token.Type == JTokenType.Array)
		{
			((JArray)token).RemoveAll();
			return;
		}
		if (token.Type == JTokenType.Object)
		{
			((JObject)token).RemoveAll();
			return;
		}
		EpicLoot.LogErrorForce("Patch (" + patch.SourceFile + ", " + patch.Path + ") has action 'RemoveAll' but selected token is not an Array or Object! This patch will be ignored!");
	}

	public static void ApplyPatch_Merge(JToken token, Patch patch)
	{
		if (patch.Value == null)
		{
			EpicLoot.LogErrorForce("Patch (" + patch.SourceFile + ", " + patch.Path + ") has action 'Merge' but has not supplied a json Value! This patch will be ignored!");
		}
		else if (patch.Value.Type != JTokenType.Object)
		{
			EpicLoot.LogErrorForce("Patch (" + patch.SourceFile + ", " + patch.Path + ") has action 'Merge' but has supplied a json Value that is not an Object! This patch will be ignored!");
		}
		else if (token.Type != JTokenType.Object)
		{
			EpicLoot.LogErrorForce("Patch (" + patch.SourceFile + ", " + patch.Path + ") has action 'Merge' but has selected a token that is not a json Object! This patch will be ignored!");
		}
		else
		{
			JObject baseObject = (JObject)token;
			JObject partialObject = (JObject)patch.Value;
			MergeObject(baseObject, partialObject);
		}
	}

	private static void MergeObject(JObject baseObject, JObject partialObject)
	{
		foreach (JProperty item in partialObject.Properties())
		{
			if (baseObject.ContainsKey(item.Name))
			{
				JProperty jProperty = baseObject.Property(item.Name);
				if (jProperty != null)
				{
					if (jProperty.Value.Type == JTokenType.Object && item.Value.Type == JTokenType.Object)
					{
						MergeObject((JObject)jProperty.Value, (JObject)item.Value);
					}
					else
					{
						jProperty.Value = item.Value;
					}
					continue;
				}
			}
			baseObject.Add(item.Name, item.Value);
		}
	}
}
