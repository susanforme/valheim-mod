using System;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimCN;

internal static class VneiDisplayPatch
{
	private const string PluginGuid = "com.maxsch.valheim.vnei";
	private static bool installAttempted;

	internal static void TryLateInstall()
	{
		if (installAttempted || !Chainloader.PluginInfos.TryGetValue(PluginGuid, out var plugin) || plugin.Instance == null)
			return;

		installAttempted = true;
		var assembly = plugin.Instance.GetType().Assembly;
		try
		{
			var itemType = assembly.GetType("VNEI.Logic.ItemType");
			var constructor = itemType == null ? null : assembly.GetType("VNEI.Logic.Item")?.GetConstructor(new[]
			{
				typeof(string), typeof(string), typeof(string), typeof(Sprite), itemType, typeof(GameObject), typeof(int)
			});
			if (constructor != null)
				ValheimCNPlugin.HarmonyInstance.Patch(constructor, new HarmonyMethod(typeof(VneiDisplayPatch), nameof(ItemNamePrefix)));
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Warn("未能启用 VNEI 物品显示名修正：" + ex.Message);
		}

		try
		{
			var selectTest = assembly.GetType("VNEI.UI.SelectUITest");
			if (selectTest != null && AccessTools.DeclaredField(selectTest, "select")?.FieldType == typeof(Button) &&
				AccessTools.DeclaredField(selectTest, "text")?.FieldType == typeof(Text) &&
				AccessTools.DeclaredMethod(selectTest, "Start", Type.EmptyTypes) is { } start)
				ValheimCNPlugin.HarmonyInstance.Patch(start,
					postfix: new HarmonyMethod(typeof(VneiDisplayPatch), nameof(TranslateSelectionTest)));
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Warn("未能启用 VNEI 物品选择测试面板汉化：" + ex.Message);
		}
	}

	private static void TranslateSelectionTest(Button ___select, Text ___text)
	{
		if (!LocEngine.ShouldTranslate() || LocEngine.Get(PluginGuid) is not { Active: true } dictionary)
			return;

		var label = ___select != null ? ___select.GetComponentInChildren<Text>(true) : null;
		if (label != null && label.text == "Select" &&
			dictionary.DeclaredTokens.TryGetValue("valheimcn_vnei_select_test_button", out var select))
			label.text = select;
		if (___text != null && ___text.text == "New Text" &&
			dictionary.DeclaredTokens.TryGetValue("valheimcn_vnei_select_test_empty", out var empty))
			___text.text = empty;
	}

	// VNEI keeps the first argument as the copyable item ID and the second as the display name.
	private static void ItemNamePrefix(string __0, ref string __1, GameObject __5)
	{
		if (string.IsNullOrEmpty(__0) || !LocEngine.ShouldTranslate() || !OfficialKeyBridge.Enabled)
			return;

		string displayToken = ResolveItemName(__0, __1, __5);
		if (displayToken != null)
			__1 = displayToken;
	}

	private static string ResolveItemName(string id, string displayName, GameObject prefab)
	{
		string rawToken = "$" + id;
		if (displayName != id && displayName != rawToken && !string.IsNullOrEmpty(displayName))
			return null;

		if (prefab != null && prefab.TryGetComponent<ItemDrop>(out var drop))
		{
			string officialToken = drop.m_itemData?.m_shared?.m_name;
			if (!string.IsNullOrEmpty(officialToken) && officialToken[0] == '$' && officialToken != rawToken)
				return officialToken;
		}

		return id switch
		{
			"chest_hildir1" => "$item_chest_hildir1",
			"chest_hildir2" => "$item_chest_hildir2",
			"chest_hildir3" => "$item_chest_hildir3",
			_ => null
		};
	}
}
