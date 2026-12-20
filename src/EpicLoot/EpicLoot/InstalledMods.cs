using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using BepInEx;
using BepInEx.Bootstrap;

namespace EpicLoot;

internal static class InstalledMods
{
	internal static string Describe()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append(Version.GetVersionString(includeMercurialHash: true)).Append('\n');
		foreach (PluginInfo item in Chainloader.PluginInfos.Values.Where((PluginInfo p) => p?.Metadata != null).OrderBy((PluginInfo p) => p.Metadata.GUID, StringComparer.Ordinal))
		{
			stringBuilder.Append(item.Metadata.GUID).Append('@').Append(item.Metadata.Version);
			AppendFileStamp(stringBuilder, item.Location);
			stringBuilder.Append('\n');
		}
		return stringBuilder.ToString();
	}

	internal static void AppendFileStamp(StringBuilder text, string path)
	{
		try
		{
			FileInfo fileInfo = (string.IsNullOrEmpty(path) ? null : new FileInfo(path));
			if (fileInfo != null && fileInfo.Exists)
			{
				text.Append('|').Append(fileInfo.Length).Append('|')
					.Append(fileInfo.LastWriteTimeUtc.Ticks);
			}
		}
		catch (Exception)
		{
		}
	}

	internal static string Hash(string text)
	{
		using SHA256 sHA = SHA256.Create();
		return BitConverter.ToString(sHA.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "");
	}
}
