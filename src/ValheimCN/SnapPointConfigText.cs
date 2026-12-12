using System;
using System.Collections.Generic;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace ValheimCN;

internal static class SnapPointConfigText
{
	internal const string PluginGuid = "Searica.Valheim.ExtraSnapPointsMadeEasy";
	private static readonly Dictionary<string, string> PieceNames = new(StringComparer.Ordinal);
	private static readonly Dictionary<string, string> DisplayNames = new(StringComparer.Ordinal);
	private static string cachedLanguage;
	private static int cachedEpoch = -1;
	private static bool installAttempted;

	internal static void TryLateInstall()
	{
		if (installAttempted || !Chainloader.PluginInfos.TryGetValue(PluginGuid, out var plugin) || plugin.Instance == null)
			return;

		installAttempted = true;
		var method = AccessTools.DeclaredMethod(plugin.Instance.GetType(), "LoadPrefabConfig", new[] { typeof(GameObject) });
		if (method == null)
			return;
		try
		{
			ValheimCNPlugin.HarmonyInstance.Patch(method,
				postfix: new HarmonyMethod(typeof(SnapPointConfigText), nameof(RememberPieceName)));
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Warn("未能读取额外吸附点的部件名称：" + ex.Message);
		}
	}

	private static void RememberPieceName(GameObject __0, ConfigEntry<bool> __result)
	{
		if (__result == null || __0 == null || !__0.TryGetComponent(out Piece piece) || string.IsNullOrEmpty(piece.m_name))
			return;

		string key = __result.Definition.Key;
		if (!PieceNames.TryGetValue(key, out string existing) || existing != piece.m_name)
		{
			PieceNames[key] = piece.m_name;
			DisplayNames.Remove(key);
		}
	}

	internal static string TryTranslate(ConfigDefinition definition)
	{
		if (definition.Section is not ("4 - Individual Snap Point Settings" or "Individual Snap Point Settings") ||
			!LocEngine.ConfigUiEnabled || !PieceNames.TryGetValue(definition.Key, out string name))
			return null;
		string language = LocEngine.CurrentLanguage();
		if (cachedLanguage != language || cachedEpoch != LocEngine.CfgEpoch)
		{
			DisplayNames.Clear();
			cachedLanguage = language;
			cachedEpoch = LocEngine.CfgEpoch;
		}
		if (DisplayNames.TryGetValue(definition.Key, out string display))
			return display;

		string translated = PrefabDisplayText.TryTranslate(name) ?? Localization.instance?.Localize(name);
		if (!LocalizeCapture.ContainsCJK(translated))
			return null;

		// The prefab identifier distinguishes different entries that have the same in-game name.
		display = $"{translated}（{definition.Key}）";
		DisplayNames[definition.Key] = display;
		return display;
	}
}
