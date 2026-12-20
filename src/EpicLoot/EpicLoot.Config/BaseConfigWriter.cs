using System;
using System.IO;

namespace EpicLoot.Config;

internal static class BaseConfigWriter
{
	internal enum Result
	{
		Written,
		Unchanged,
		Failed
	}

	internal static Result Write(string configName, string contents, string reason)
	{
		try
		{
			string path = Path.Combine(ELConfig.GetOverhaulDirectoryPath(), configName + ".json");
			string text = (File.Exists(path) ? File.ReadAllText(path) : null);
			if (contents == text)
			{
				return Result.Unchanged;
			}
			File.WriteAllText(path, contents);
			ConfigVersionManager.RecordWrittenContent(configName, contents, text);
			return Result.Written;
		}
		catch (Exception ex)
		{
			EpicLoot.LogError("Failed to write " + configName + ".json (" + reason + "): " + ex.Message);
			return Result.Failed;
		}
	}
}
