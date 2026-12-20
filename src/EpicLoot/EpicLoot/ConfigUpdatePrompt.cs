using System;
using System.Linq;
using Common;
using EpicLoot.Config;
using Jotunn.Managers;
using UnityEngine;

namespace EpicLoot;

public static class ConfigUpdatePrompt
{
	private const string QueueKey = "EpicLoot.ConfigUpdate";

	private static GameObject _panel;

	public static void Init()
	{
		if (ShouldPrompt())
		{
			ConfigUIStartupPopups.Enqueue("EpicLoot.ConfigUpdate", 200, TryOpen, IsOpen);
		}
	}

	private static bool IsOpen()
	{
		return _panel != null;
	}

	private static bool TryOpen()
	{
		ConfigVersionManager.PruneResolvedOutdated();
		FejdStartup instance = FejdStartup.instance;
		if (!ShouldPrompt() || instance == null)
		{
			return false;
		}
		try
		{
			ShowConfigMessage(instance.transform);
		}
		catch (Exception arg)
		{
			EpicLoot.LogWarningForce($"Could not show the Epic Loot config update prompt.\n{arg}");
		}
		return _panel != null;
	}

	private static bool ShouldPrompt()
	{
		if (!ConfigVersionManager.DetectionRan || !ConfigVersionManager.HasOutdatedConfigs)
		{
			return false;
		}
		if (GUIManager.IsHeadless())
		{
			return false;
		}
		if (EpicAssets.ConfigMessagePrefab == null)
		{
			EpicLoot.LogWarningForce("The ConfigMessage prefab is missing from the asset bundle, so outdated configs can only be reported in the log.");
			return false;
		}
		return true;
	}

	private static void ShowConfigMessage(Transform parentTransform)
	{
		_panel = UnityEngine.Object.Instantiate(EpicAssets.ConfigMessagePrefab, parentTransform, worldPositionStays: false);
		_panel.name = "ConfigMessage";
		_panel.AddComponent<ConfigMessage>().SetMessage(Localization.instance.Localize("$el_configupdate_title"), BuildBody());
	}

	private static string BuildBody()
	{
		string arg = string.Join("\n", from x in ConfigVersionManager.OutdatedConfigs.OrderBy((string x) => x, StringComparer.OrdinalIgnoreCase)
			select " - " + x + ".json");
		return string.Format(Localization.instance.Localize("$el_configupdate_body"), "0.16.1", arg);
	}
}
