using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using BepInEx;
using Newtonsoft.Json;

namespace EpicLoot.Config;

[Serializable]
public class ConfigVersionState
{
	public Dictionary<string, ConfigVersionEntry> Files = new Dictionary<string, ConfigVersionEntry>();

	public static string FilePath => Path.Combine(Paths.ConfigPath, "EpicLoot", "configstate.json");

	public static ConfigVersionState Load()
	{
		try
		{
			if (File.Exists(FilePath))
			{
				ConfigVersionState configVersionState = JsonConvert.DeserializeObject<ConfigVersionState>(File.ReadAllText(FilePath));
				if (configVersionState != null)
				{
					ConfigVersionState configVersionState2 = configVersionState;
					if (configVersionState2.Files == null)
					{
						configVersionState2.Files = new Dictionary<string, ConfigVersionEntry>();
					}
					return configVersionState;
				}
			}
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarningForce("Could not read " + FilePath + ", treating config versions as unknown.\n" + ex.Message);
		}
		return new ConfigVersionState();
	}

	public void Save()
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
			File.WriteAllText(FilePath, JsonConvert.SerializeObject(this, Formatting.Indented));
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarningForce("Could not write " + FilePath + "! Config version tracking will not persist.\n" + ex.Message);
		}
	}

	public ConfigVersionEntry Get(string configName)
	{
		if (!Files.TryGetValue(configName, out var value))
		{
			return null;
		}
		return value;
	}

	public void Stamp(string configName, string sourceHash, string writtenHash, string variant)
	{
		Files.TryGetValue(configName, out var value);
		Files[configName] = new ConfigVersionEntry
		{
			Version = "0.16.1",
			SourceHash = sourceHash,
			WrittenHash = (writtenHash ?? ""),
			Variant = (variant ?? ""),
			DeclinedSourceHash = (value?.DeclinedSourceHash ?? ""),
			DeclinedVersion = (value?.DeclinedVersion ?? "")
		};
	}

	public void TouchVersion(string configName)
	{
		if (Files.TryGetValue(configName, out var value))
		{
			value.Version = "0.16.1";
		}
	}

	public void RecordDecline(string configName, string sourceHash)
	{
		if (!Files.TryGetValue(configName, out var value))
		{
			value = new ConfigVersionEntry();
			Files[configName] = value;
		}
		value.DeclinedSourceHash = sourceHash ?? "";
		value.DeclinedVersion = "0.16.1";
	}

	public static string HashConfigText(string text)
	{
		if (text == null)
		{
			return "";
		}
		string s = text.Replace("\ufeff", "").Replace("\r\n", "\n").Replace("\r", "\n")
			.Trim();
		using SHA256 sHA = SHA256.Create();
		byte[] array = sHA.ComputeHash(Encoding.UTF8.GetBytes(s));
		StringBuilder stringBuilder = new StringBuilder(array.Length * 2);
		byte[] array2 = array;
		foreach (byte b in array2)
		{
			stringBuilder.Append(b.ToString("x2"));
		}
		return stringBuilder.ToString();
	}
}
