using System.IO;
using BepInEx;

namespace VNEI.Logic;

public static class ExportPaths
{
	private static string GetMainExportFolder()
	{
		return Path.Combine(Paths.BepInExRootPath, "VNEI-Export");
	}

	public static string GetExportLocation(string fileName, params string[] path)
	{
		string text = Path.Combine(GetMainExportFolder(), Path.Combine(path), fileName);
		string directoryName = Path.GetDirectoryName(text);
		if (directoryName == null || string.IsNullOrEmpty(directoryName))
		{
			throw new DirectoryNotFoundException("Invalid directory for " + fileName + ": " + directoryName);
		}
		if (!Directory.Exists(directoryName))
		{
			Directory.CreateDirectory(directoryName);
		}
		return text;
	}
}
