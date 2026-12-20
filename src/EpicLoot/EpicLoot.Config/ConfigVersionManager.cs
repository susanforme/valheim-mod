using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using EpicLoot.Patching;
using EpicLoot.Magic;

namespace EpicLoot.Config;

public static class ConfigVersionManager
{
	public static readonly List<string> OutdatedConfigs = new List<string>();

	private static ConfigVersionState _state;

	private static readonly Dictionary<string, string> _pendingSourceHashes = new Dictionary<string, string>();

	private static readonly List<string> _stampAfterInit = new List<string>();

	private static bool _enabled;

	private static bool _detectionRan;

	public static bool HasOutdatedConfigs => OutdatedConfigs.Count > 0;

	public static bool DetectionRan => _detectionRan;

	private static string BackupDirPath => Path.Combine(Paths.ConfigPath, "EpicLoot", "baseconfig-backup");

	// Snapshot the original files before the first pack run. Never overwrite
	// the snapshot on a restart or after an interrupted copy.
	internal static void BackupBeforePackUpgrade()
	{
		string source = ELConfig.GetOverhaulDirectoryPath();
		string target = Path.Combine(BackupDirPath, "pre-pack-0.16.101");
		if (Directory.Exists(target)) return;
		string staging = target + "." + Guid.NewGuid().ToString("N");
		foreach (string file in AutoAddEnchantableItems.RewrittenConfigFiles)
		{
			string path = Path.Combine(source, file);
			if (!File.Exists(path)) continue;
			Directory.CreateDirectory(staging);
			File.Copy(path, Path.Combine(staging, file));
		}
		if (Directory.Exists(staging))
		{
			Directory.Move(staging, target);
			EpicLoot.LogForce("Backed up previous equipment and loot configs to " + target);
		}
	}

	internal static bool IsGenerated(string name) =>
		_enabled && _state != null && !IsPlayerModified(name) &&
		FilePatching.PatchesPerFile.GetValues(name, returnEmptySet: true).Count == 0;

	public static void RefreshUnmodifiedConfigs()
	{
		OutdatedConfigs.Clear();
		_pendingSourceHashes.Clear();
		_stampAfterInit.Clear();
		_enabled = !ELConfig.AlwaysRefreshCoreConfigs.Value;
		if (!_enabled)
		{
			EpicLoot.Log("'Always Refresh Core Configs' is enabled, skipping config version checks.");
			return;
		}
		_state = ConfigVersionState.Load();
		string overhaulDirectoryPath;
		try
		{
			overhaulDirectoryPath = ELConfig.GetOverhaulDirectoryPath();
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarningForce("Could not open the baseconfig directory, skipping config version checks.\n" + ex.Message);
			_enabled = false;
			return;
		}
		bool flag = false;
		foreach (string configFileName in FilePatching.ConfigFileNames)
		{
			string embeddedHash = GetEmbeddedHash(configFileName, out var variant, out var embedded);
			if (string.IsNullOrEmpty(embeddedHash))
			{
				continue;
			}
			string text = Path.Combine(overhaulDirectoryPath, configFileName + ".json");
			if (!File.Exists(text) || FilePatching.PatchesPerFile.GetValues(configFileName, returnEmptySet: true).Count > 0)
			{
				_stampAfterInit.Add(configFileName);
				continue;
			}
			ConfigVersionEntry configVersionEntry = _state.Get(configFileName);
			if (configVersionEntry != null && configVersionEntry.SourceHash == embeddedHash && configVersionEntry.Variant == (variant ?? ""))
			{
				if (configVersionEntry.Version != "0.16.1")
				{
					_state.TouchVersion(configFileName);
					flag = true;
				}
				continue;
			}
			string text2 = TryHashFile(text);
			if (string.IsNullOrEmpty(text2))
			{
				continue;
			}
			if (text2 == embeddedHash)
			{
				_state.Stamp(configFileName, embeddedHash, text2, variant);
				flag = true;
			}
			else if (configVersionEntry != null && text2 == configVersionEntry.WrittenHash)
			{
				if (TryWriteDefault(configFileName, text, embedded))
				{
					_state.Stamp(configFileName, embeddedHash, embeddedHash, variant);
					flag = true;
					EpicLoot.Log("Refreshed unmodified config " + configFileName + ".json to version 0.16.1.");
				}
			}
			else if (configVersionEntry != null && configVersionEntry.DeclinedSourceHash == embeddedHash)
			{
				EpicLoot.Log("Config " + configFileName + ".json differs from the current default, but an update was already declined for this version.");
			}
			else
			{
				EpicLoot.Log("Config " + configFileName + ".json was written by version " + ((configVersionEntry == null || string.IsNullOrEmpty(configVersionEntry.Version)) ? "<unknown>" : configVersionEntry.Version) + ", has local changes, and its shipped default has changed since.");
				OutdatedConfigs.Add(configFileName);
				_pendingSourceHashes[configFileName] = embeddedHash;
			}
		}
		if (flag)
		{
			_state.Save();
		}
	}

	public static void StampInitializedConfigs()
	{
		_detectionRan = true;
		if (!_enabled || _state == null)
		{
			return;
		}
		bool flag = false;
		string overhaulDirectoryPath = ELConfig.GetOverhaulDirectoryPath();
		foreach (string item in _stampAfterInit)
		{
			string embeddedHash = GetEmbeddedHash(item, out var variant, out var _);
			if (!string.IsNullOrEmpty(embeddedHash))
			{
				string text = TryHashFile(Path.Combine(overhaulDirectoryPath, item + ".json"));
				if (!string.IsNullOrEmpty(text))
				{
					_state.Stamp(item, embeddedHash, text, variant);
					flag = true;
				}
			}
		}
		if (flag)
		{
			_state.Save();
		}
		if (HasOutdatedConfigs)
		{
			EpicLoot.LogWarningForce($"{OutdatedConfigs.Count} Epic Loot config file(s) have local changes and " + "were not written by version 0.16.1: " + string.Join(", ", OutdatedConfigs) + ". They will not pick up new content or balance changes until they are updated.");
		}
	}

	public static void RecordWrittenContent(string configName, string contents, string previousContents)
	{
		if (!_enabled || _state == null)
		{
			return;
		}
		try
		{
			string embeddedHash = GetEmbeddedHash(configName, out var variant, out var _);
			if (string.IsNullOrEmpty(embeddedHash))
			{
				return;
			}
			if (previousContents != null && _state.Files.TryGetValue(configName, out var value))
			{
				if (string.IsNullOrEmpty(value.WrittenHash) || ConfigVersionState.HashConfigText(previousContents) != value.WrittenHash)
				{
					EpicLoot.Log("Config " + configName + ".json was rewritten on top of a player-modified baseline; keeping it flagged as player-owned.");
					return;
				}
			}
			else if (previousContents != null)
			{
				return;
			}
			_state.Stamp(configName, embeddedHash, ConfigVersionState.HashConfigText(contents), variant);
			_state.Save();
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarning("Could not record written content for " + configName + ".json.\n" + ex.Message);
		}
	}

	public static void PruneResolvedOutdated()
	{
		if (!_enabled || _state == null || !HasOutdatedConfigs)
		{
			return;
		}
		string baseConfigDir = ELConfig.GetOverhaulDirectoryPath();
		OutdatedConfigs.RemoveAll((string name) =>
		{
			string embeddedHash = GetEmbeddedHash(name, out var variant, out var _);
			if (string.IsNullOrEmpty(embeddedHash))
			{
				return false;
			}
			string text = TryHashFile(Path.Combine(baseConfigDir, name + ".json"));
			if (string.IsNullOrEmpty(text))
			{
				return false;
			}
			if (text == embeddedHash)
			{
				return true;
			}
			ConfigVersionEntry configVersionEntry = _state.Get(name);
			return configVersionEntry != null && configVersionEntry.SourceHash == embeddedHash && configVersionEntry.Variant == (variant ?? "") && text == configVersionEntry.WrittenHash;
		});
	}

	public static void DeclineOutdatedConfigs()
	{
		if (_state == null)
		{
			return;
		}
		foreach (string outdatedConfig in OutdatedConfigs)
		{
			_state.RecordDecline(outdatedConfig, _pendingSourceHashes.TryGetValue(outdatedConfig, out var value) ? value : "");
		}
		_state.Save();
		EpicLoot.LogForce($"Epic Loot config update declined for {OutdatedConfigs.Count} file(s); " + "you will be asked again if their defaults change in a future update.");
		OutdatedConfigs.Clear();
	}

	public static void BackupAndResetOutdatedConfigs()
	{
		if (_state == null || !HasOutdatedConfigs)
		{
			return;
		}
		string text = NewBackupDirPath();
		string overhaulDirectoryPath = ELConfig.GetOverhaulDirectoryPath();
		List<string> list = new List<string>();
		foreach (string item in OutdatedConfigs.ToList())
		{
			string text2 = item + ".json";
			string baseCfgLocation = Path.Combine(overhaulDirectoryPath, text2);
			try
			{
				BackupConfigFile(item, text);
				string embeddedHash = GetEmbeddedHash(item, out var variant, out var _);
				ELConfig.CreateBaseConfigurations(baseCfgLocation, text2);
				_state.Stamp(item, embeddedHash, embeddedHash, variant);
				list.Add(item);
			}
			catch (Exception arg)
			{
				EpicLoot.LogErrorForce($"Failed to update config {text2}, it has been left unchanged.\n{arg}");
			}
		}
		foreach (string item2 in list)
		{
			OutdatedConfigs.Remove(item2);
		}
		_state.Save();
		ELConfig.ReloadBaseConfigsFromDisk(list.Select((string name) => name + ".json").ToList());
		EpicLoot.LogForce(string.Format("Updated {0} Epic Loot config file(s) to version {1}. ", list.Count, "0.16.1") + "The previous files were backed up to " + text);
	}

	private static string NewBackupDirPath()
	{
		return Path.Combine(BackupDirPath, string.Format("pre-{0}_{1:yyyyMMdd-HHmmss}", "0.16.1", DateTime.Now));
	}

	internal static string BackupConfigFile(string configName, string backupDir = null)
	{
		string path = configName + ".json";
		string text = Path.Combine(ELConfig.GetOverhaulDirectoryPath(), path);
		if (!File.Exists(text))
		{
			return null;
		}
		if (backupDir == null)
		{
			backupDir = NewBackupDirPath();
		}
		Directory.CreateDirectory(backupDir);
		File.Copy(text, Path.Combine(backupDir, path), overwrite: true);
		return backupDir;
	}

	internal static bool IsPlayerModified(string configName)
	{
		if (!_enabled || _state == null)
		{
			return false;
		}
		string path = Path.Combine(ELConfig.GetOverhaulDirectoryPath(), configName + ".json");
		if (!File.Exists(path))
		{
			return true;
		}
		ConfigVersionEntry configVersionEntry = _state.Get(configName);
		if (configVersionEntry == null || string.IsNullOrEmpty(configVersionEntry.WrittenHash))
		{
			return true;
		}
		string text = TryHashFile(path);
		if (!string.IsNullOrEmpty(text))
		{
			return text != configVersionEntry.WrittenHash;
		}
		return true;
	}

	private static bool TryWriteDefault(string configName, string configPath, string embedded)
	{
		try
		{
			File.WriteAllText(configPath, embedded);
			return true;
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarningForce("Could not refresh " + configName + ".json, it has been left unchanged.\n" + ex.Message);
			return false;
		}
	}

	private static string TryHashFile(string path)
	{
		try
		{
			return ConfigVersionState.HashConfigText(File.ReadAllText(path));
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarning("Could not read " + path + " for a config version check.\n" + ex.Message);
			return "";
		}
	}

	private static string GetEmbeddedHash(string configName, out string variant, out string embedded)
	{
		variant = (ELConfig.IsBalanceTemplateFile(configName + ".json") ? ELConfig.BalanceConfigurationType.Value : "");
		embedded = null;
		try
		{
			embedded = EpicLoot.ReadEmbeddedResourceFile(ELConfig.GetDefaultEmbeddedFileLocation(configName + ".json"));
			return ConfigVersionState.HashConfigText(embedded);
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarning("Could not read the embedded default for " + configName + ".json, skipping its version check.\n" + ex.Message);
			return "";
		}
	}
}
