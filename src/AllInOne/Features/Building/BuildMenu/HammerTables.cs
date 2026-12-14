// HammerTime 0.3.11 (MSchmoecker) integration for Valheim 1.0.
using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.BuildMenu.Hammers;

// The server supplies the table selection and recipe policy. Each peer applies them to
// its own prefab database. No copies of tools, pieces, or network objects are spawned.
[HarmonyPatch]
internal static class HammerTables
{
	private const string Section = "BuildMenu - HammerTime";
	private static readonly string Group = Loc.T("HammerTables.Hammer_integration");
	private static ConfigEntry<bool> enabled, disableRecipes;
	private static ConfigEntry<string> excluded, included, categoryNames;
	private static readonly Dictionary<Piece, string> Labels = new();
	private static readonly HashSet<Piece> Overrides = new();
	private static readonly HashSet<Recipe> Disabled = new();
	private static readonly List<(PieceTable source, int index, GameObject prefab)> Moved = new();
	private static readonly HashSet<GameObject> Added = new();
	private static PieceTable hammer;
	private static ObjectDB database;
	private static ZNet world;
	private static bool dirty;

	internal static void Initialize()
	{
		enabled = Rule("Enabled", true, Loc.T("HammerTables.Enabled"), Loc.T("config.HammerTables.Enabled.help"));
		disableRecipes = Rule("Disable Hammer Recipes", true, Loc.T("HammerTables.Disable_Hammer_Recipes"), Loc.T("config.HammerTables.Disable_Hammer_Recipes.help"));
		excluded = Rule("Excluded Tables", "", Loc.T("HammerTables.Excluded_Tables"), Loc.T("config.HammerTables.Excluded_Tables.help"));
		included = Rule("Additional Tables", "", Loc.T("HammerTables.Additional_Tables"), Loc.T("config.HammerTables.Additional_Tables.help"));
		categoryNames = Rule("Combined Categories", "", Loc.T("HammerTables.Combine_Categories"), Loc.T("config.HammerTables.Combined_Categories.help"));
	}

	private static ConfigEntry<T> Rule<T>(string key, T value, string name, string help)
	{
		var entry = Settings.Module(Section, key, value, Group, name, help, local: false);
		entry.SettingChanged += (_, _) => dirty = true;
		return entry;
	}

	private static HashSet<string> Names(string text) =>
		new(text.Split(',').Select(s => s.Trim()).Where(s => s.Length > 0), StringComparer.OrdinalIgnoreCase);

	// These tools have distinct placement/consumption rules and must never be reparented.
	private static bool Independent(string table, string item) =>
		table is "_HammerPieceTable" or "_FeasterPieceTable" or "_ServingTrayPieceTable" or "_CultivatorPieceTable"
			or "_HoePieceTable" or "_DirtyHoePieceTable" or "_ShovelPieceTable" or "_RuneFocusPieceTable"
			or "_BlueprintPieceTable" or "_PlanHammerPieceTable" or "IT_DepotPieceTable" or "IT_ShipRepairKitPieceTable"
		|| item is "Hammer" or "Hoe" or "Cultivator" or "Feaster" or "ATM_Shovel" or "MyDirtyHoe" or "PlanHammer";

	internal static void Tick()
	{
		if (!Settings.Ready || !ZNet.instance || !ZNetScene.instance || !ObjectDB.instance)
		{
			if (!ReferenceEquals(database, null) || Moved.Count != 0) Reset();
			return;
		}
		if (!dirty && database == ObjectDB.instance && world == ZNet.instance) return;
		Reset();
		database = ObjectDB.instance;
		world = ZNet.instance;
		dirty = false;
		try
		{
			if (enabled.Value) Merge();
		}
		catch (Exception error)
		{
			Restore();
			AllInOnePlugin.Log.LogError(Loc.T("HammerTables.Hammer_integration_failed_Restored_original_tables", error));
		}
		if (Settings.Dedicated || !Player.m_localPlayer || !ZoneSystem.instance) return;
		var player = Player.m_localPlayer;
		player.UpdateKnownRecipesList();
		if (player.m_buildPieces) player.UpdateAvailablePiecesList();
		MenuModule.Refresh();
		if (InventoryGui.instance && InventoryGui.IsVisible()) InventoryGui.instance.UpdateCraftingPanel();
	}

	[HarmonyPostfix, HarmonyPatch(typeof(DungeonDB), nameof(DungeonDB.Start)), HarmonyPriority(Priority.Last)]
	private static void Registered() => dirty = true;

	[HarmonyPrefix, HarmonyPatch(typeof(Game), nameof(Game.Shutdown))]
	internal static void Reset()
	{
		Restore();
		database = null;
		world = null;
	}

	private static void Merge()
	{
		var vanilla = database.GetItemPrefab("Hammer");
		if (!vanilla || !vanilla.TryGetComponent<ItemDrop>(out var tool)) return;
		hammer = tool.m_itemData.m_shared.m_buildPieces;
		if (!hammer) return;
		var skip = Names(excluded.Value);
		var include = Names(included.Value);
		var labels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (var pair in categoryNames.Value.Split(','))
		{
			int split = pair.IndexOf('=');
			if (split > 0 && split < pair.Length - 1) labels[pair.Substring(0, split).Trim()] = pair.Substring(split + 1).Trim();
		}
		var candidates = new HashSet<PieceTable>();
		var protectedTables = new HashSet<PieceTable>();
		foreach (var item in database.m_items)
		{
			if (!item || !item.TryGetComponent<ItemDrop>(out var drop)) continue;
			var table = drop.m_itemData?.m_shared?.m_buildPieces;
			if (!table || table == hammer) continue;
			string name = Utils.GetPrefabName(table.gameObject);
			if (Independent(name, item.name) || skip.Contains(name) || skip.Contains(item.name))
				protectedTables.Add(table);
			else if (name.IndexOf("Hammer", StringComparison.OrdinalIgnoreCase) >= 0 ||
				item.name.IndexOf("Hammer", StringComparison.OrdinalIgnoreCase) >= 0 ||
				include.Contains(name) || include.Contains(item.name))
				candidates.Add(table);
		}
		candidates.ExceptWith(protectedTables);
		var merged = new HashSet<PieceTable>();
		foreach (var table in candidates.OrderBy(t => t.name, StringComparer.Ordinal))
		{
			string name = Utils.GetPrefabName(table.gameObject);
			foreach (var prefab in table.m_pieces)
			{
				if (!prefab || !prefab.TryGetComponent<Piece>(out var piece) || piece.m_repairPiece || piece.m_removePiece) continue;
				if (!hammer.m_pieces.Contains(prefab))
				{
					hammer.m_pieces.Add(prefab);
					Added.Add(prefab);
				}
				if (!labels.TryGetValue(name + "/" + piece.m_category, out var label) && !labels.TryGetValue(name, out label))
					label = Category(table, piece);
				else Overrides.Add(piece);
				if (!string.IsNullOrWhiteSpace(label)) Labels[piece] = label;
			}
			// Walk backwards so undo can restore the original order, including duplicates.
			for (int i = table.m_pieces.Count - 1; i >= 0; --i)
			{
				var prefab = table.m_pieces[i];
				if (!prefab || !prefab.TryGetComponent<Piece>(out var piece) || piece.m_repairPiece || piece.m_removePiece) continue;
				Moved.Add((table, i, prefab));
				table.m_pieces.RemoveAt(i);
				merged.Add(table);
			}
		}
		if (!disableRecipes.Value) return;
		foreach (var recipe in database.m_recipes)
		{
			if (!recipe || !recipe.m_enabled || !recipe.m_item || !merged.Contains(recipe.m_item.m_itemData.m_shared.m_buildPieces)) continue;
			Disabled.Add(recipe);
			recipe.m_enabled = false;
		}
	}

	internal static bool Blocked(Recipe recipe)
	{
		if (!recipe || !recipe.m_item) return false;
		if (Disabled.Contains(recipe)) return true;
		if (Settings.Ready && !dirty && database == ObjectDB.instance && world == ZNet.instance) return false;
		var table = recipe.m_item.m_itemData?.m_shared?.m_buildPieces;
		return table && !Independent(Utils.GetPrefabName(table.gameObject), recipe.m_item.name);
	}

	internal static string Category(PieceTable table, Piece piece)
	{
		if (table == hammer && Labels.TryGetValue(piece, out string assigned)) return assigned;
		int index = table.m_categories.IndexOf(piece.m_category);
		if (index >= 0 && index < table.m_categoryLabels.Count && !string.IsNullOrWhiteSpace(table.m_categoryLabels[index]))
			return table.m_categoryLabels[index];
		return piece.m_category switch
		{
			Piece.PieceCategory.Misc => Loc.T("HammerTables.value_Misc"),
			Piece.PieceCategory.Crafting => Loc.T("HammerTables.Crafting"),
			Piece.PieceCategory.Furniture => Loc.T("HammerTables.value_Furniture"),
			Piece.PieceCategory.BuildingWorkbench => Loc.T("HammerTables.Workbench_building"),
			Piece.PieceCategory.BuildingStonecutter => Loc.T("HammerTables.Stonecutter_building"),
			Piece.PieceCategory.Feasts => Loc.T("HammerTables.value_Feasts"),
			Piece.PieceCategory.Food => Loc.T("HammerTables.food"),
			Piece.PieceCategory.Meads => Loc.T("HammerTables.mead"),
			Piece.PieceCategory.DeepNorth => ConfigLabels.Biome(Heightmap.Biome.DeepNorth),
			Piece.PieceCategory.All => Loc.T("common.all"),
			_ => piece.m_category.ToString()
		};
	}

	internal static bool HasLabel(Piece piece) => Labels.ContainsKey(piece);
	internal static bool Renamed(Piece piece) => Overrides.Contains(piece);

	private static void Restore()
	{
		foreach (var recipe in Disabled)
			if (recipe) recipe.m_enabled = true;
		Disabled.Clear();
		if (hammer) hammer.m_pieces.RemoveAll(Added.Contains);
		for (int i = Moved.Count - 1; i >= 0; --i)
		{
			var (source, index, prefab) = Moved[i];
			if (source && prefab) source.m_pieces.Insert(Math.Min(index, source.m_pieces.Count), prefab);
		}
		Moved.Clear();
		Added.Clear();
		Labels.Clear();
		Overrides.Clear();
		hammer = null;
	}
}
