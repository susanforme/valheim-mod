using System.IO;

namespace ImmersiveTrader;

internal static class LayoutFingerprint
{
	internal static int Compute()
	{
		int num = 17;
		string[] array = new string[2]
		{
			CampBlueprintConfig.FilePath,
			NoticeBoardConfig.FilePath
		};
		foreach (string path in array)
		{
			string? session = path == CampBlueprintConfig.FilePath ? CampBlueprintConfig.ServerLayout : NoticeBoardConfig.ServerLayout;
			if (session == null && !File.Exists(path))
			{
				continue;
			}
			string[] array2 = session != null ? session.Split('\n') : File.ReadAllLines(path);
			for (int j = 0; j < array2.Length; j++)
			{
				string text = array2[j].Trim();
				if (text.Length != 0 && !text.StartsWith("#"))
				{
					num = num * 31 + text.Replace(" ", string.Empty).GetStableHashCode();
				}
			}
		}
		return num;
	}
}
