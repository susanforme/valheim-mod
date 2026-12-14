using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using Jotunn;
using Jotunn.Configs;
using Jotunn.Utils;
using BuildingPieces.PieceManagement;
using Newtonsoft.Json;
using UnityEngine;
using PackSettings = AllInOne.Settings;

namespace BuildingPieces.PrefabManagement;

// Unity's Vector3 properties recurse under JSON serialization. Store the three axes explicitly.
internal sealed class PieceRule
{
	public bool Enabled, CreativeMode, AllowedInDungeons, ClipEverything, ClipGround, PlacementPatch, OffsetPatch;
	public string PieceTable, Category, CraftingStation, Requirements;
	public float X, Y, Z;
	[JsonIgnore] public Vector3 PlacementOffset => new(X, Y, Z);

	internal PieceRule Copy() => (PieceRule)MemberwiseClone();
	internal bool Valid() =>
		!string.IsNullOrWhiteSpace(PieceTable) && !string.IsNullOrWhiteSpace(Category) &&
		!string.IsNullOrWhiteSpace(CraftingStation) && Requirements != null &&
		PlacementOffset.sqrMagnitude < float.PositiveInfinity &&
		Requirements.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).All(row =>
		{
			var parts = row.Split(',');
			return parts.Length == 2 &&
				!string.IsNullOrWhiteSpace(parts[0]) &&
				int.TryParse(parts[1], out int amount) && amount > 0;
		});
}

internal sealed class PrefabConfig
{
	internal readonly string Name, PieceName, SpawnOnDestroyed;
	internal string PieceDesc;
	internal readonly PieceClassification PieceGroup;
	internal readonly bool PlayerBasePatch;
	internal readonly uint? InvWidth, InvHeight;
	internal readonly Piece.ComfortGroup? _comfortGroup;
	internal readonly PieceRule Default;
	internal PieceRule Rule;
	internal bool ResourcesAvailable;
	internal GameObject Prefab;
	internal Piece Piece;
	internal bool IsBound => Prefab && Piece;
	private int comfort;
	private Piece.ComfortGroup group;
	private bool enabled, canRemove, inDungeons, clipAll, clipGround;
	private Piece.PieceCategory category;
	private CraftingStation station;
	private string name, description;

	internal PrefabConfig(string name, bool enabled = false, bool creativeMode = true, bool allowedInDungeons = false,
		string pieceTable = "Hammer", string category = "CreatorShop", string craftingStation = "None", string requirements = "",
		bool clipEverything = false, bool clipGround = false, bool placementPatch = false, bool offsetPatch = false,
		Vector3 placementOffset = default, string pieceName = null, string pieceDesc = null,
		PieceClassification pieceGroup = PieceClassification.None, bool playerBasePatch = false, string spawnOnDestroyed = null,
		uint? invWidth = null, uint? invHeight = null, Piece.ComfortGroup? comfortGroup = null)
	{
		Name = name;
		PieceName = pieceName;
		PieceDesc = pieceDesc;
		PieceGroup = pieceGroup;
		PlayerBasePatch = playerBasePatch;
		SpawnOnDestroyed = spawnOnDestroyed;
		InvWidth = invWidth;
		InvHeight = invHeight;
		_comfortGroup = comfortGroup;
		Rule = Default = new PieceRule
		{
			Enabled = enabled, CreativeMode = creativeMode, AllowedInDungeons = allowedInDungeons,
			PieceTable = pieceTable, Category = category, CraftingStation = craftingStation, Requirements = requirements,
			ClipEverything = clipEverything, ClipGround = clipGround, PlacementPatch = placementPatch,
			OffsetPatch = offsetPatch, X = placementOffset.x, Y = placementOffset.y, Z = placementOffset.z
		};
	}

	internal void Bind(GameObject prefab, Piece piece)
	{
		Prefab = prefab;
		Piece = piece;
		comfort = piece.m_comfort;
		group = piece.m_comfortGroup;
		enabled = piece.m_enabled;
		canRemove = piece.m_canBeRemoved;
		inDungeons = piece.m_allowedInDungeons;
		clipAll = piece.m_clipEverything;
		clipGround = piece.m_clipGround;
		category = piece.m_category;
		station = piece.m_craftingStation;
		name = piece.m_name;
		description = piece.m_description;
	}

	internal void Restore()
	{
		Rule = Default;
		RestoreComfort();
		Piece.m_enabled = enabled;
		Piece.m_canBeRemoved = canRemove;
		Piece.m_allowedInDungeons = inDungeons;
		Piece.m_clipEverything = clipAll;
		Piece.m_clipGround = clipGround;
		Piece.m_category = category;
		Piece.m_craftingStation = station;
		Piece.m_name = name;
		Piece.m_description = description;
		if (PiecePrefabRegistry.TryGetVanillaPieceResources(Prefab, out var costs)) Piece.m_resources = costs;
	}

	internal void RestoreComfort()
	{
		Piece.m_comfort = comfort;
		Piece.m_comfortGroup = group;
	}

	internal List<RequirementConfig> ReadRequirements()
	{
		var list = new List<RequirementConfig>();
		foreach (string row in Rule.Requirements.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
		{
			var parts = row.Split(',');
			list.Add(new RequirementConfig(parts[0].Trim(), parts.Length > 1 && int.TryParse(parts[1], out int amount) ? amount : 1));
		}
		return list;
	}
}

// The set of prefabs depends on the installed mods. Synchronizing the complete override map
// under one fixed key keeps ServerSync's handshake independent of scene and discovery order.
internal static class PieceRules
{
	private static ConfigEntry<string> overrides;
	private static Dictionary<string, PieceRule> values = new();
	private static List<PrefabConfig> matches;
	private static string query = "", error = "";
	private static int selected;
	private static PieceRule draft;
	private static string x, y, z;

	internal static void Bind()
	{
		overrides = PackSettings.Module("MorePrefabs - Pieces", "Overrides", "{}", Loc.T("MorePrefabs.More_vanilla_build_pieces"),
			Loc.T("Rules.Per_piece_settings"), Loc.T("Rules.Search_by_display_or_prefab_name_Edit"));
		if (!PackSettings.Dedicated)
			overrides.Description.Tags.OfType<ServerSync.ConfigurationManagerAttributes>().Single().CustomDrawer = Draw;
		overrides.SettingChanged += (_, _) => { PieceCatalog.Dirty = true; Clear(); };
	}

	internal static void Clear()
	{
		matches = null;
		selected = 0;
		error = "";
		draft = null;
	}

	internal static void Reset()
	{
		values.Clear();
		query = "";
		Clear();
	}

	internal static bool Apply()
	{
		try
		{
			var parsed = JsonConvert.DeserializeObject<Dictionary<string, PieceRule>>(overrides.Value);
			if (parsed == null || parsed.Values.Any(r => r == null || !r.Valid()))
				throw new FormatException(Loc.T("Rules.Incomplete_rules_invalid_offset_or_invalid_resource"));
			values = parsed;
			foreach (var config in PrefabConfigManager.GetPrefabConfigs(false))
				config.Rule = values.TryGetValue(config.Name, out var custom) ? custom : config.Default;
			Clear();
			return true;
		}
		catch (Exception e)
		{
			error = Loc.T("Rules.Invalid_piece_settings_Check_Overrides_to_resume") + e.Message;
			Log.LogError(error);
			return false;
		}
	}

	private static void Draw(ConfigEntryBase entry)
	{
		using var skin = AllInOne.GameSkin.Use();
		GUILayout.BeginVertical();
		if (error.Length != 0) GUILayout.Label(error);
		if (!PieceCatalog.Ready) { GUILayout.Label(Loc.T("Rules.Enter_a_world_and_wait_for_synchronization")); GUILayout.EndVertical(); return; }
		bool before = GUI.enabled;
		GUI.enabled = true;
		string search = GUILayout.TextField(query);
		if (search != query) { query = search; Clear(); }
		matches ??= PrefabConfigManager.GetPrefabConfigs().Where(c =>
			c.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 || Loc.PieceName(c.PieceName).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
			.OrderBy(c => c.Name, StringComparer.Ordinal).ToList();
		if (matches.Count == 0) GUILayout.Label(Loc.T("Rules.No_matching_pieces"));
		else
		{
			GUILayout.BeginHorizontal();
			int step = GUILayout.Button(Loc.T("Rules.Previous")) ? -1 : 0;
			GUILayout.Label($"{selected + 1} / {matches.Count}");
			if (GUILayout.Button(Loc.T("Rules.Next"))) step = 1;
			GUILayout.EndHorizontal();
			if (step != 0) { selected = (selected + step + matches.Count) % matches.Count; draft = null; error = ""; }
			var config = matches[selected];
			if (draft == null)
			{
				draft = config.Rule.Copy();
				if (draft.Requirements is "BeechSeeds,1,Wood,10" or "BeechSeeds,1,Wood,20")
					draft.Requirements = "BeechSeeds,1";
				x = draft.X.ToString(); y = draft.Y.ToString(); z = draft.Z.ToString();
			}
			GUILayout.Label($"{Loc.PieceName(config.PieceName)}  {config.Name}");
			GUI.enabled = before && !PackSettings.Remote;
			draft.Enabled = AllInOne.GameSkin.Toggle(draft.Enabled, Loc.T("Rules.Enabled"));
			draft.CreativeMode = AllInOne.GameSkin.Toggle(draft.CreativeMode, Loc.T("Rules.Creative_Mode"));
			draft.AllowedInDungeons = AllInOne.GameSkin.Toggle(draft.AllowedInDungeons, Loc.T("Rules.Allowed_In_Dungeons"));
			draft.PieceTable = Choice(Loc.T("Rules.Piece_Table"), draft.PieceTable, PieceTables.GetAcceptableValueList());
			draft.Category = Choice(Loc.T("Rules.Category"), draft.Category, PieceCategoryManager.GetAcceptableValueList());
			draft.CraftingStation = Choice(Loc.T("Rules.Crafting_Station"), draft.CraftingStation, CraftingStations.GetAcceptableValueList());
			GUILayout.Label(Loc.T("Rules.Materials_e_g_Wood_2_Stone_1"));
			draft.Requirements = GUILayout.TextField(draft.Requirements);
			draft.OffsetPatch = AllInOne.GameSkin.Toggle(draft.OffsetPatch, Loc.T("Rules.Center_automatically"));
			draft.PlacementPatch = AllInOne.GameSkin.Toggle(draft.PlacementPatch, Loc.T("Rules.Fix_placement_collision"));
			draft.ClipGround = AllInOne.GameSkin.Toggle(draft.ClipGround, Loc.T("Rules.Clip_Ground"));
			draft.ClipEverything = AllInOne.GameSkin.Toggle(draft.ClipEverything, Loc.T("Rules.Clip_Everything"));
			GUILayout.Label(Loc.T("Rules.Placement_offset_X_Y_Z"));
			GUILayout.BeginHorizontal();
			x = GUILayout.TextField(x); y = GUILayout.TextField(y); z = GUILayout.TextField(z);
			GUILayout.EndHorizontal();
			GUILayout.BeginHorizontal();
			if (GUILayout.Button(Loc.T("Rules.Save_piece")))
			{
				if (float.TryParse(x, out draft.X) && float.TryParse(y, out draft.Y) && float.TryParse(z, out draft.Z) && draft.Valid())
				{
					var next = new Dictionary<string, PieceRule>(values) { [config.Name] = draft };
					entry.BoxedValue = JsonConvert.SerializeObject(next);
				}
				else error = Loc.T("Rules.Check_coordinates_material_names_and_quantities");
			}
			if (GUILayout.Button(Loc.T("Rules.Restore_piece_defaults")))
			{
				var next = new Dictionary<string, PieceRule>(values);
				next.Remove(config.Name);
				entry.BoxedValue = JsonConvert.SerializeObject(next);
				draft = null;
			}
			GUILayout.EndHorizontal();
		}
		GUI.enabled = before;
		GUILayout.EndVertical();
	}

	internal static string Label(string key) => key switch
	{
		"Hammer" => Loc.T("Rules.Hammer"), "Hoe" => Loc.T("Rules.Hoe"), "Cultivator" => Loc.T("Rules.Cultivator"),
		"CreatorShop" => Loc.T("Rules.CreatorShop"), "Nature" => Loc.T("Rules.Nature"), "Plants" => Loc.T("Rules.Plants"), "Flora" => Loc.T("Rules.Flora"),
		"Rocks" => Loc.T("Rules.Rocks"), "Ore" => Loc.T("Rules.Ore"), "Ice" => Loc.T("Rules.Ice"), "Spawner" => Loc.T("Rules.Spawner"),
		"None" => Loc.T("MainConfig.value_None"), "Misc" => Loc.T("HammerTables.value_Misc"), "Crafting" => Loc.T("HammerTables.Crafting"), "Furniture" => Loc.T("HammerTables.value_Furniture"),
		"DeepNorth" => Loc.T("Rules.value_DeepNorth"), "Feasts" => Loc.T("HammerTables.value_Feasts"), "Food" => Loc.T("HammerTables.food"), "Meads" => Loc.T("HammerTables.mead"),
		"BuildingWorkbench" => Loc.T("HammerTables.Workbench_building"), "BuildingStonecutter" => Loc.T("HammerTables.Stonecutter_building"),
		"Forge" => Loc.T("Rules.value_Forge"), "Workbench" => Loc.T("Rules.value_Workbench"), "Stonecutter" => Loc.T("Rules.value_Stonecutter"), "BlackForge" => Loc.T("Rules.value_BlackForge"),
		"ArtisanTable" => Loc.T("Rules.value_ArtisanTable"), "Cauldron" => Loc.T("Rules.Cauldron"), "GaldrTable" => Loc.T("Rules.value_GaldrTable"),
		_ => key
	};

	private static string Choice(string label, string value, AcceptableValueList<string> list)
	{
		var choices = list.AcceptableValues;
		GUILayout.BeginHorizontal();
		GUILayout.Label(label);
		if (choices.Length > 0 && GUILayout.Button(Label(value) + " ›"))
			value = choices[(Array.IndexOf(choices, value) + 1) % choices.Length];
		GUILayout.EndHorizontal();
		return value;
	}
}
