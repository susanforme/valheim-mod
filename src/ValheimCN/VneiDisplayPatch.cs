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
			var item = assembly.GetType("VNEI.Logic.Item");
			var constructor = itemType == null ? null : item?.GetConstructor(new[]
			{
				typeof(string), typeof(string), typeof(string), typeof(Sprite), itemType, typeof(GameObject), typeof(int)
			});
			if (constructor != null)
				ValheimCNPlugin.HarmonyInstance.Patch(constructor, new HarmonyMethod(typeof(VneiDisplayPatch), nameof(ItemDisplayPrefix)));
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

	// "spawn" also names a console command. Translate it only in VNEI's rendered item name.
	private static void TranslateSpawnName(string ___internalName, ref string ___localizedName)
	{
		if (___localizedName != "spawn" || !LocEngine.ShouldTranslate() ||
			LocEngine.Get(PluginGuid) is not { Active: true } dictionary)
			return;

		string token = ___internalName switch
		{
			"ML_LightningStorm_Start" => "valheimcn_vnei_spawn_lightningstorm",
			"ML_MeteorShower_Start" => "valheimcn_vnei_spawn_meteorshower",
			_ => "valheimcn_vnei_spawn"
		};
		if (dictionary.DeclaredTokens.TryGetValue(token, out string translated))
			___localizedName = translated;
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
	private static void ItemDisplayPrefix(string __0, ref string __1, ref string __2, GameObject __5)
	{
		if (string.IsNullOrEmpty(__0) || !LocEngine.ShouldTranslate())
			return;

		// Only the real item tooltip has a quality to expand this paragraph. RecipeUI shows the catalog copy directly.
		if (__2 != null && __0.StartsWith("IT_Ship_", StringComparison.Ordinal))
			__2 = __2.Replace("\n\n@@IT_LEVEL@@\n\n", "\n\n");

		string displayToken = ResolveItemName(__0, __1, __5);
		if (displayToken != null)
			__1 = displayToken;
	}

	private static string ResolveItemName(string id, string displayName, GameObject prefab)
	{
		// VNEI reads MineRock5.m_name directly, bypassing the mining hover text.
		if (id == "ML_RedCrystal_Mineable" && displayName == "crystal" && OfficialKeyBridge.Enabled &&
			LocEngine.Get("MonsterLabZ") is { Active: true })
			return "$item_crystal";

		string rawToken = "$" + id;
		bool missing = string.IsNullOrWhiteSpace(displayName);
		if (!missing && displayName != id && displayName != rawToken && displayName != "[" + id + "]")
			return null;

		if (prefab != null && prefab.TryGetComponent<ItemDrop>(out var drop))
		{
			string officialToken = drop.m_itemData?.m_shared?.m_name;
			if (PrefabDisplayText.HasShipyardItem(officialToken) || OfficialKeyBridge.Enabled &&
				!string.IsNullOrEmpty(officialToken) && officialToken[0] == '$' && officialToken != rawToken)
				return officialToken;
			if (missing && !string.IsNullOrWhiteSpace(officialToken) && officialToken[0] != '$')
				return officialToken;
		}

		if (OfficialKeyBridge.Enabled && id is ("chest_hildir1" or "chest_hildir2" or "chest_hildir3"))
			return "$item_" + id;

		// Store a source name so VNEI can localize it again when the language changes.
		if (prefab != null && prefab.TryGetComponent<Piece>(out var piece) && !string.IsNullOrWhiteSpace(piece.m_name) &&
			piece.m_name != id && piece.m_name != rawToken)
			return piece.m_name;

		return missing && PrefabDisplayText.TryTranslate(id) != null ? id : null;
	}
}
