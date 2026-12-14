// AAABuildMenu 1.0.6 (Azumatt), integrated into the Valheim 1.0 build UI.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AllInOne.BuildMenu.Hammers;
using AllInOne.RecipePins;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using Newtonsoft.Json;
using UnityEngine;

namespace AllInOne.BuildMenu;

[HarmonyPatch]
internal static class MenuModule
{
	private const string Section = "BuildMenu - Display";
	private static readonly string Group = Loc.T("MenuModule.Enhanced_build_menu");
	private static readonly string[] SortOptions = { Loc.T("MenuModule.value_Vanilla"), Loc.T("MenuModule.value_Alphabetical"), Loc.T("MenuModule.Fewest_materials_first"), Loc.T("MenuModule.value_UsageFrequency") };
	private static ConfigEntry<string> order;
	private static ConfigEntry<bool> showCounts, customTags, enablePinning, showIndicator, showPinned;
	private static ConfigEntry<KeyboardShortcut> focusSearch, favorite, pin;
	private static Player owner;
	private static Dictionary<string, int> usage = new();
	private static bool changed;
	private static BuildUi ui;
	private static readonly HashSet<BuildUiPieceButton> Subscribed = new();

	internal static Piece HoveredPiece
	{
		get
		{
			if (!ui || !ui.isActiveAndEnabled || ui.SearchFieldFocused || !Settings.Ready) return null;
			var button = ui.m_currentHoveredPieceButton;
			if (!button || !button.isActiveAndEnabled || !button.Piece) return null;
			return Special(button.Piece) ? null : button.Piece;
		}
	}

	internal static void Initialize()
	{
		HammerTables.Initialize();
		order = Display("Default Sort Mode", SortOptions[0], Loc.T("MenuModule.Sorting_type"), Loc.T("MenuModule.Sort_by_use_or_material_Click_beside"), new AcceptableValueList<string>(SortOptions));
		customTags = Display("Custom Category Tags", true, Loc.T("MenuModule.Custom_category_tabs"), Loc.T("MenuModule.Show_custom_and_merged_hammer_categories_in"));
		showCounts = Display("Show Material Counts", true, Loc.T("MenuModule.Show_Material_Counts"), Loc.T("MenuModule.Show_available_quantities_using_the_same_chest"));
		enablePinning = Display("Enable Recipe Pinning", false, Loc.T("MenuModule.Pin_from_build_menu"), Loc.T("MenuModule.Allow_modifier_clicks_pin_markers_and_the"));
		showIndicator = Display("Show Pin Indicator", false, Loc.T("MenuModule.Show_Pin_Indicator"), Loc.T("MenuModule.Mark_pinned_pieces_in_gold_at_the"));
		showPinned = Display("Pinned Tab", false, Loc.T("MenuModule.Pinned_tab"), Loc.T("MenuModule.Show_tracked_pieces_when_menu_pinning_is"));
		focusSearch = Display("Focus Search Hotkey", new KeyboardShortcut(KeyCode.F, KeyCode.LeftControl), Loc.T("MenuModule.Focus_search"), Loc.T("MenuModule.Search_the_build_menu_by_name_resource"));
		favorite = Display("Quick Favorite Modifier", new KeyboardShortcut(KeyCode.LeftShift), Loc.T("MenuModule.Favorite_modifier"), Loc.T("MenuModule.Hold_and_click_to_toggle_favorites_Middle"));
		pin = Display("Quick Pin Modifier", new KeyboardShortcut(KeyCode.LeftAlt), Loc.T("MenuModule.Pin_modifier"), Loc.T("MenuModule.Hold_and_click_to_toggle_a_piece"));
		Window.Initialize();
	}

	internal static ConfigEntry<T> Display<T>(string key, T value, string label, string help, AcceptableValueBase range = null)
	{
		var entry = Settings.Module(Section, key, value, Group, label, help, local: true, range: range);
		entry.SettingChanged += (_, _) => Refresh();
		return entry;
	}

	internal static void Tick()
	{
		HammerTables.Tick();
		if (Settings.Dedicated) return;
		// Some game builds have no BuildUi.OnDestroy. Unity invalidates the wrapper on destruction.
		if (!ReferenceEquals(ui, null) && !ui) ReleaseButtons();
		if (!ReferenceEquals(owner, Player.m_localPlayer))
		{
			SaveUsage(owner);
			owner = null;
			usage.Clear();
			changed = false;
		}
		if (!Settings.Ready || !Player.m_localPlayer || !ui || !ui.isActiveAndEnabled) return;
		if (focusSearch.Value.IsDown() && !ui.SearchFieldFocused && ui.m_searchField)
		{
			ui.m_searchField.Select();
			ui.m_searchField.ActivateInputField();
		}
	}

	internal static void Shutdown()
	{
		HammerTables.Reset();
		Clear();
	}

	[HarmonyPrefix, HarmonyPatch(typeof(Game), nameof(Game.Shutdown))]
	private static void Clear()
	{
		ReleaseButtons();
		SaveUsage(owner);
		owner = null;
		usage.Clear();
		changed = false;
	}

	private static void LoadUsage()
	{
		var player = Player.m_localPlayer;
		if (!player || owner == player) return;
		owner = player;
		usage.Clear();
		changed = false;
		try
		{
			if (!player.m_customData.TryGetValue(SaveKeys.BuildUsage, out var json))
			{
				var old = Path.Combine(Paths.ConfigPath, "Azumatt.AAABuildMenu.cfg");
				if (!File.Exists(old)) return;
				json = "{}";
				foreach (var line in File.ReadLines(old))
				{
					if (line.StartsWith("Usage Statistics =", StringComparison.Ordinal))
						json = line.Substring(line.IndexOf('=') + 1).Trim();
					else if (ui && line.StartsWith("Favorites Data =", StringComparison.Ordinal))
						ImportFavorites(line.Substring(line.IndexOf('=') + 1).Trim(), player.GetPlayerName());
				}
				changed = true;
			}
			usage = JsonConvert.DeserializeObject<Dictionary<string, int>>(json) ?? new();
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
		{
			changed = false;
			AllInOnePlugin.Log.LogWarning(Loc.T("MenuModule.Could_not_read_build_counts") + e.Message);
		}
	}

	// The classic menu saved optional per-character groups as name:piece,piece|...
	// Native favorites may already have user-defined tags. Never replace them.
	private static void ImportFavorites(string data, string playerName)
	{
		var favorites = ui.m_favoritePieceList;
		foreach (var group in data.Split('|'))
		{
			int divider = group.IndexOf(':');
			if (divider >= 0 && group.Substring(0, divider) != playerName) continue;
			foreach (var prefab in group.Substring(divider + 1).Split(',').Select(s => s.Trim()))
				if (prefab.Length > 0 && !favorites.IsFavorite(prefab)) favorites.AddPiece(prefab);
		}
	}

	[HarmonyPrefix, HarmonyPatch(typeof(Player), nameof(Player.Save))]
	private static void SaveUsage(Player __instance)
	{
		if (!changed || !__instance || owner != __instance) return;
		__instance.m_customData[SaveKeys.BuildUsage] = JsonConvert.SerializeObject(usage);
		changed = false;
	}

	[HarmonyPostfix, HarmonyPatch(typeof(Player), nameof(Player.PlacePiece),
		typeof(Piece), typeof(Vector3), typeof(Quaternion), typeof(bool), typeof(bool))]
	private static void Track(Player __instance, Piece piece, bool __runOriginal)
	{
		if (!__runOriginal || !Settings.Ready || __instance != Player.m_localPlayer || !piece || Special(piece)) return;
		LoadUsage();
		var key = Utils.GetPrefabName(piece.gameObject);
		usage.TryGetValue(key, out int previous);
		usage[key] = Math.Max(0, Math.Min(int.MaxValue - 1, previous)) + 1;
		changed = true;
	}

	internal static int Count(Piece piece) => usage.TryGetValue(Utils.GetPrefabName(piece.gameObject), out int count) ? count : 0;
	internal static bool Special(Piece piece) => piece.m_removePiece || piece.m_repairPiece;
	internal static string Name(Piece piece) => Localization.instance.Localize(piece.m_name);
	internal static void Refresh()
	{
		if (Settings.Dedicated || !ui) return;
		ui.m_availablePieceCount = -1;
		Window.Apply(ui);
	}

	internal static int SortIndex => Array.IndexOf(SortOptions, order.Value);
	internal static void Cycle() => order.Value = SortOptions[(SortIndex + 1) % SortOptions.Length];
	internal static bool CustomTags => customTags.Value;
	internal static IEnumerable<Piece> Sort(IEnumerable<Piece> pieces) => SortIndex switch
	{
		1 => pieces.OrderBy(Name, StringComparer.CurrentCultureIgnoreCase),
		2 => pieces.OrderBy(p => p.m_resources?.Sum(r => r?.m_amount ?? 0) ?? 0),
		3 => pieces.OrderByDescending(Count),
		_ => pieces
	};

	// A replacement HUD may awake before the next tick. Detach the old buttons
	// before the new menu can subscribe any of its own during Awake.
	[HarmonyPrefix, HarmonyPatch(typeof(BuildUi), nameof(BuildUi.Awake))]
	private static void Attach(BuildUi __instance)
	{
		if (ReferenceEquals(ui, __instance)) return;
		ReleaseButtons();
		ui = __instance;
	}

	[HarmonyPostfix, HarmonyPatch(typeof(BuildUi), nameof(BuildUi.Awake)), HarmonyPriority(Priority.Last)]
	[HarmonyAfter("org.bepinex.helpers.PieceManager", "com.jotunn.jotunn")]
	private static void Setup(BuildUi __instance)
	{
		if (!ui.m_tabHandler || ui.m_pieceLists.Count == 0 || ui.m_pieceLists.Count != ui.m_tabHandler.m_tabs.Count ||
			ui.m_tabButtons.Count != ui.m_pieceLists.Count || ui.m_pieceLists[0] is not ByUsagePieceList byUsage)
		{
			AllInOnePlugin.Log.LogWarning(Loc.T("MenuModule.Another_mod_changed_the_tabs_Existing_tabs"));
			return;
		}
		ui.m_pieceLists[0] = new PieceList(Filter.Usage, byUsage);
		Window.AddTab(ui, new PieceList(Filter.Buildable, byUsage));
		Window.AddTab(ui, new PieceList(Filter.Frequent, byUsage));
		if (enablePinning.Value && showPinned.Value) Window.AddTab(ui, new PieceList(Filter.Pinned, byUsage));
	}

	[HarmonyPrefix, HarmonyPatch(typeof(BuildUi), nameof(BuildUi.OpenBuildMenu))]
	private static void Open() => LoadUsage();

	[HarmonyPostfix, HarmonyPatch(typeof(BuildUi), nameof(BuildUi.OpenBuildMenu))]
	private static void Layout(BuildUi __instance) => Window.Apply(__instance);

	[HarmonyPrefix, HarmonyPatch(typeof(BuildUiPieceButton), nameof(BuildUiPieceButton.OnClickButton))]
	private static bool Click(BuildUiPieceButton __instance)
	{
		var piece = __instance.Piece;
		if (!piece || Special(piece) || !Settings.Ready || !ui || ui != __instance.m_buildUi ||
			!ui.m_currentBuildTool || ui.m_currentBuildTool.m_hideAdvancedMenu || PinModule.DialogOpen) return true;
		if (enablePinning.Value && pin.Value.IsPressed() && PinModule.Enabled)
		{
			if (PinModule.IsPinned(piece)) PinModule.Unpin(piece);
			else PinModule.Pin(piece);
			Refresh();
			return false;
		}
		if (!favorite.Value.IsPressed()) return true;
		if (ui.IsFavoritePiece(piece)) ui.RemoveFromFavorites(piece);
		else ui.ToggleFavorite(piece);
		return false;
	}

	[HarmonyPostfix, HarmonyPatch(typeof(BuildUiPieceButton), nameof(BuildUiPieceButton.Setup))]
	private static void MarkPinned(BuildUiPieceButton __instance)
	{
		Window.MarkPinned(__instance, enablePinning.Value && showIndicator.Value && PinModule.IsPinned(__instance.Piece));
	}

	[HarmonyPrefix, HarmonyPatch(typeof(BuildUiPieceButton), nameof(BuildUiPieceButton.Setup))]
	private static void Reuse(BuildUiPieceButton __instance)
	{
		if (!Subscribed.Add(__instance)) Localization.OnLanguageChange -= __instance.RefreshSearchTerm;
	}

	private static void ReleaseButtons()
	{
		foreach (var button in Subscribed) Localization.OnLanguageChange -= button.RefreshSearchTerm;
		Subscribed.Clear();
		ui = null;
	}

	[HarmonyPrefix, HarmonyPatch(typeof(BuildUi), nameof(BuildUi.UpdatePieceButtons))]
	private static void RecycleSpecial(BuildUi __instance)
	{
		var special = __instance.m_specialPieceButton;
		if (special && Subscribed.Remove(special)) Localization.OnLanguageChange -= special.RefreshSearchTerm;
	}

	[HarmonyPostfix, HarmonyPatch(typeof(BuildUi), nameof(BuildUi.UpdatePieceButtons))]
	private static void ShowHint(BuildUi __instance)
	{
		var list = __instance.m_pieceLists[__instance.m_currentPieceList] as PieceList;
		Window.ShowHint(__instance, __instance.m_pieceButtons.Count == 0 ? list?.EmptyHint : null);
	}

	[HarmonyPostfix, HarmonyPatch(typeof(BuildUiPieceButton), nameof(BuildUiPieceButton.RefreshSearchTerm))]
	private static void Search(BuildUiPieceButton __instance)
	{
		var piece = __instance.Piece;
		if (!piece || !__instance.m_buildUi) return;
		var terms = __instance.m_localizedSearchTerms;
		void Add(string text)
		{
			if (!string.IsNullOrWhiteSpace(text)) terms.Add(Localization.instance.Localize(text).ToLowerInvariant().Replace(" ", ""));
		}
		Add(Utils.GetPrefabName(piece.gameObject));
		if (piece.m_craftingStation) Add(piece.m_craftingStation.m_name);
		if (__instance.m_buildUi.m_currentBuildTool) Add(HammerTables.Category(__instance.m_buildUi.m_currentBuildTool, piece));
	}

	[HarmonyPostfix, HarmonyPatch(typeof(ByMaterialPieceList), nameof(ByMaterialPieceList.GetAvailablePiecesWithTag))]
	private static void SortMaterials(IList<Piece> resultOut)
	{
		if (SortIndex == 0 || resultOut.Count < 2) return;
		var ordered = Sort(resultOut).ToArray();
		for (int i = 0; i < ordered.Length; i++) resultOut[i] = ordered[i];
	}

	[HarmonyPostfix, HarmonyPatch(typeof(ByMaterialPieceList), nameof(ByMaterialPieceList.GetTagDisplayName))]
	private static void MaterialCount(ByMaterialPieceList __instance, int index, ref string __result)
	{
		if (!showCounts.Value || !Settings.Ready || !Player.m_localPlayer) return;
		var item = __instance.GetTagById(__instance.GetTagIdByIndex(index))?.m_resItem;
		if (item) __result += "  " + PinModule.GetTrackerCount(item.m_itemData.m_shared.m_name);
	}

	// Also guard a craft that was queued just before the server changed its settings.
	[HarmonyPrefix, HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.OnCraftPressed)), HarmonyPriority(Priority.First)]
	private static bool CanStart(InventoryGui __instance) => !HammerTables.Blocked(__instance.m_selectedRecipe.Recipe);

	[HarmonyPrefix, HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.DoCrafting)), HarmonyPriority(Priority.First)]
	private static bool CanFinish(Recipe ___m_craftRecipe) => !HammerTables.Blocked(___m_craftRecipe);
}
