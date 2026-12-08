using System;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;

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
		try
		{
			var assembly = plugin.Instance.GetType().Assembly;
			var itemType = assembly.GetType("VNEI.Logic.ItemType");
			if (itemType == null)
				return;

			var constructor = assembly.GetType("VNEI.Logic.Item")?.GetConstructor(new[]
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
