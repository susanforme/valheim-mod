using System;
using System.Collections.Generic;
using System.IO;
using EpicLoot.Config;
using EpicLoot.Patching;

namespace EpicLoot.QuickConfig;

internal static class BalancePreset
{
	private struct DropMix
	{
		internal float Item;

		internal float Unidentified;

		internal float Materials;

		internal float ShardStone;
	}

	internal const string MagicEffectsFile = "magiceffects.json";

	internal static readonly string[] Names = new string[3] { "balanced", "minimal", "legendary" };

	private static readonly Dictionary<string, DropMix> Mixes = new Dictionary<string, DropMix>(StringComparer.Ordinal)
	{
		{
			"balanced",
			new DropMix
			{
				Item = 0.6f,
				Unidentified = 0.3f,
				Materials = 0.15f,
				ShardStone = 0.1f
			}
		},
		{
			"minimal",
			new DropMix
			{
				Item = 0.1f,
				Unidentified = 0.5f,
				Materials = 0.25f,
				ShardStone = 0.1f
			}
		},
		{
			"legendary",
			new DropMix
			{
				Item = 1f,
				Unidentified = 0.1f,
				Materials = 0f,
				ShardStone = 0.1f
			}
		}
	};

	internal static string Normalize(string value)
	{
		string text = (value ?? "").Trim().ToLowerInvariant();
		if (Array.IndexOf(Names, text) < 0)
		{
			return "balanced";
		}
		return text;
	}

	internal static string ApplyToStaged(StagedConfig staged, string name)
	{
		if (staged == null || !Mixes.TryGetValue(name, out var value))
		{
			return null;
		}
		staged.Set("BalanceConfigurationType", name);
		staged.Set("ItemDropRatio", value.Item);
		staged.Set("ItemsUnidentifiedDropRatio", value.Unidentified);
		staged.Set("MaterialsDropRatio", value.Materials);
		staged.Set("ShardStoneDropRatio", value.ShardStone);
		staged.PresetPressed = name;
		ReloadTemplateFiles(staged);
		return QuickConfigureTool.L("$mod_epicloot_cfg_preset_resets_effects");
	}

	internal static void ReloadTemplateFiles(StagedConfig config)
	{
		config.Reload((ConfigSlot slot) => slot is JsonSlot jsonSlot && ELConfig.IsBalanceTemplateFile(jsonSlot.File));
	}

	internal static bool AnyTemplateFilePlayerModified()
	{
		string[] balanceTemplateFiles = ELConfig.BalanceTemplateFiles;
		for (int i = 0; i < balanceTemplateFiles.Length; i++)
		{
			if (ConfigVersionManager.IsPlayerModified(Path.GetFileNameWithoutExtension(balanceTemplateFiles[i])))
			{
				return true;
			}
		}
		return false;
	}

	internal static bool IsPatched(string configName)
	{
		return FilePatching.PatchesPerFile.GetValues(configName, returnEmptySet: true).Count > 0;
	}

	internal static bool NeedsOverhaulRewrite(StagedConfig staged, StagedConfig baseline)
	{
		if (staged == null || baseline == null || !QuickConfigBindings.CanEditFiles())
		{
			return false;
		}
		if (staged.PresetPressed != null)
		{
			return true;
		}
		return staged.Get("BalanceConfigurationType", "balanced") != baseline.Get("BalanceConfigurationType", "balanced");
	}

	internal static bool ApplyOverhaulRewrite(bool backupFirst, out string message)
	{
		message = "";
		string value = ELConfig.BalanceConfigurationType.Value;
		string[] balanceTemplateFiles = ELConfig.BalanceTemplateFiles;
		string text = ((balanceTemplateFiles.Length > 1) ? (string.Join(", ", balanceTemplateFiles, 0, balanceTemplateFiles.Length - 1) + " and " + balanceTemplateFiles[balanceTemplateFiles.Length - 1]) : balanceTemplateFiles[0]);
		try
		{
			string text2 = null;
			string[] balanceTemplateFiles2 = ELConfig.BalanceTemplateFiles;
			foreach (string text3 in balanceTemplateFiles2)
			{
				string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(text3);
				string text4 = Path.Combine(ELConfig.GetOverhaulDirectoryPath(), text3);
				string text5 = (File.Exists(text4) ? File.ReadAllText(text4) : null);
				bool flag = backupFirst && text5 != null && ConfigVersionManager.IsPlayerModified(fileNameWithoutExtension);
				if (flag)
				{
					text2 = ConfigVersionManager.BackupConfigFile(fileNameWithoutExtension, text2);
				}
				if (IsPatched(fileNameWithoutExtension))
				{
					FilePatching.LoadPatchedJSON(fileNameWithoutExtension);
				}
				else
				{
					ELConfig.CreateBaseConfigurations(text4, text3);
				}
				string contents = File.ReadAllText(text4);
				ConfigVersionManager.RecordWrittenContent(fileNameWithoutExtension, contents, flag ? null : text5);
			}
			ELConfig.ReloadBaseConfigsFromDisk(ELConfig.BalanceTemplateFiles);
			message = text + " rewritten from the " + value + " template" + ((text2 != null) ? ("; the edited files were backed up to " + text2) : "") + ".";
			EpicLoot.LogForce("Quick Configure: " + message);
			return true;
		}
		catch (Exception ex)
		{
			EpicLoot.LogErrorForce($"Quick Configure could not rewrite {text} from the {value} template: {ex}");
			message = text + " were not rewritten: " + ex.Message;
			return false;
		}
	}
}
