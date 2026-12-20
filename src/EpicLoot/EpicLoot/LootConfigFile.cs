using System;
using System.Collections.Generic;
using System.IO;
using EpicLoot.Config;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace EpicLoot;

internal static class LootConfigFile
{
	private const string ConfigName = "loottables";

	private static string FilePath => Path.Combine(ELConfig.GetOverhaulDirectoryPath(), "loottables.json");

	internal static BaseConfigWriter.Result Write(LootConfig config, string reason)
	{
		string contents;
		try
		{
			contents = JsonConvert.SerializeObject(config, Formatting.Indented);
		}
		catch (Exception ex)
		{
			EpicLoot.LogError("Failed to write loottables.json (" + reason + "): " + ex.Message);
			return BaseConfigWriter.Result.Failed;
		}
		return BaseConfigWriter.Write("loottables", contents, reason);
	}

	internal static void ConvertLegacyFileOnDisk()
	{
		string filePath = FilePath;
		if (!File.Exists(filePath))
		{
			return;
		}
		try
		{
			string text = File.ReadAllText(filePath);
			JObject jObject;
			try
			{
				jObject = JObject.Parse(text);
			}
			catch (JsonException)
			{
				return;
			}
			List<string> list = LootTableMigration.NormalizeJson(jObject);
			if (list.Count != 0)
			{
				string text2 = ConfigVersionManager.BackupConfigFile("loottables");
				string contents = jObject.ToString(Formatting.Indented);
				File.WriteAllText(filePath, contents);
				ConfigVersionManager.RecordWrittenContent("loottables", contents, text);
				EpicLoot.LogWarningForce($"loottables.json held {list.Count} loot table(s) in the deprecated " + "flat Drops/Loot form (" + Summarize(list) + "). They were converted to LeveledLoot level 1; the original was backed up to " + text2 + ".");
			}
		}
		catch (Exception ex2)
		{
			EpicLoot.LogErrorForce("Converting the flat loot tables in loottables.json failed: " + ex2.Message);
		}
	}

	internal static string Summarize(List<string> names, int max = 8)
	{
		if (names.Count <= max)
		{
			return string.Join(", ", names);
		}
		return string.Join(", ", names.GetRange(0, max)) + $", +{names.Count - max} more";
	}
}
