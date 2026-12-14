using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AllInOne.TerrainTools;

internal sealed class Tool(string id, string source, string name, string description)
{
	internal readonly string Id = id, Source = source, Name = name, Description = description;
	internal readonly int Key = id.GetStableHashCode();
	internal readonly bool Square = id.EndsWith("_square", StringComparison.Ordinal) ||
		id is "mud_road_v2_sq" or "remove_terrain_mods" or "raise_v2_precise";
	internal readonly string Item = id == "lower_v2" ? "ATM_Shovel" :
		source is "cultivate_v2" or "replant_v2" ? "Cultivator" : "Hoe";
	internal bool Precise => Id == "raise_v2_precise";
	internal bool Custom => Id != Source;
	internal bool Allowed => TerrainModule.Active && (!Custom || Option.Value);
	internal ConfigEntry<bool> Option;
	internal TerrainOp Operation;
	internal PieceTable Table;
	internal string OriginalDescription;
}

[HarmonyPatch]
internal static class TerrainCatalog
{
	internal static readonly Tool[] Tools =
	{
		new("mud_road_v2", "mud_road_v2", "", "$aio_mud_road_v2_desc"),
		new("raise_v2", "raise_v2", "", "$aio_raise_v2_desc"),
		new("path_v2", "path_v2", "", "$aio_path_v2_desc"),
		new("paved_road_v2", "paved_road_v2", "", "$aio_paved_road_v2_desc"),
		new("cultivate_v2", "cultivate_v2", "", "$aio_cultivate_v2_desc"),
		new("replant_v2", "replant_v2", "", "$aio_replant_v2_desc"),
		new("mud_road_v2_sq", "mud_road_v2", "$aio_mud_road_v2_sq_name", "$aio_mud_road_v2_sq_desc"),
		new("raise_v2_precise", "raise_v2", "$aio_raise_v2_precise_name", "$aio_raise_v2_precise_desc"),
		new("lower_v2", "raise_v2", "$aio_lower_v2_name", "$aio_lower_v2_desc"),
		new("path_v2_square", "path_v2", "$aio_path_v2_square_name", "$aio_path_v2_square_desc"),
		new("paved_road_v2_square", "paved_road_v2", "$aio_paved_road_v2_square_name", "$aio_paved_road_v2_square_desc"),
		new("paved_road_v2_path", "paved_road_v2", "$aio_paved_road_v2_path_name", "$aio_paved_road_v2_path_desc"),
		new("paved_road_v2_path_square", "paved_road_v2", "$aio_paved_road_v2_path_square_name", "$aio_paved_road_v2_path_square_desc"),
		new("remove_terrain_mods", "mud_road_v2", "$aio_remove_terrain_mods_name", "$aio_remove_terrain_mods_desc"),
		new("cultivate_v2_square", "cultivate_v2", "$aio_cultivate_v2_square_name", "$aio_cultivate_v2_square_desc"),
		new("cultivate_v2_path", "cultivate_v2", "$aio_cultivate_v2_path_name", "$aio_cultivate_v2_path_desc"),
		new("cultivate_v2_path_square", "cultivate_v2", "$aio_cultivate_v2_path_square_name", "$aio_cultivate_v2_path_square_desc"),
		new("replant_v2_square", "replant_v2", "$aio_replant_v2_square_name", "$aio_replant_v2_square_desc"),
	};
	private static readonly Dictionary<int, Tool> Index = Tools.ToDictionary(x => x.Key);
	private static class Access
	{
		internal static readonly AccessTools.FieldRef<ObjectDB, Dictionary<int, TerrainOp>> TerrainByHash =
			AccessTools.FieldRefAccess<ObjectDB, Dictionary<int, TerrainOp>>("m_terrainOpsByHash");
		internal static readonly AccessTools.FieldRef<ZNetScene, Dictionary<int, GameObject>> Named =
			AccessTools.FieldRefAccess<ZNetScene, Dictionary<int, GameObject>>("m_namedPrefabs");
	}
	private static GameObject root, shovel;
	private static Recipe recipe;
	private static bool installing;
	private static ZNetScene installedScene;
	private static ObjectDB installedDatabase;
	private static float nextTry;

	internal static void EnsureInstalled()
	{
		if (!ObjectDB.instance || !ZNetScene.instance || installedScene == ZNetScene.instance && installedDatabase == ObjectDB.instance ||
			Time.unscaledTime < nextTry) return;
		nextTry = Time.unscaledTime + 1f;
		Install();
	}

	internal static bool TryGet(Piece piece, out Tool tool) =>
		Index.TryGetValue(piece.name.GetStableHashCode(), out tool) && tool.Id == piece.name &&
		tool.Operation && piece.gameObject == tool.Operation.gameObject;

	internal static Tool Find(int key) => Index.TryGetValue(key, out var tool) && tool.Operation ? tool : null;

	[HarmonyPostfix, HarmonyPatch(typeof(ZNetScene), "Awake"), HarmonyPriority(Priority.Last)]
	private static void Scene() => Install();

	[HarmonyPostfix, HarmonyPatch(typeof(ObjectDB), "Awake"), HarmonyPriority(Priority.Last)]
	private static void StartDatabase() => Install();

	[HarmonyPostfix, HarmonyPatch(typeof(ObjectDB), "CopyOtherDB"), HarmonyPriority(Priority.Last)]
	private static void Database() => Install();

	[HarmonyPostfix, HarmonyPatch(typeof(ObjectDB), nameof(ObjectDB.UpdateRegisters))]
	private static void RegisterTerrain(ObjectDB __instance)
	{
		if (!root || __instance.m_terrainOps == null || Access.TerrainByHash(__instance) == null) return;
		foreach (var tool in Tools)
		{
			if (!tool.Custom || !tool.Operation || Access.TerrainByHash(__instance).ContainsKey(tool.Key)) continue;
			if (!__instance.m_terrainOps.Contains(tool.Operation)) __instance.m_terrainOps.Add(tool.Operation);
			Access.TerrainByHash(__instance).Add(tool.Key, tool.Operation);
		}
	}

	private static void Install()
	{
		var db = ObjectDB.instance;
		var scene = ZNetScene.instance;
		if (installing || !db || !db.GetItemPrefab("Hoe") || !db.GetItemPrefab("Cultivator") ||
			!db.GetItemPrefab("Iron") || !db.GetItemPrefab("Wood")) return;
		installing = true;
		try
		{
			TerrainRadius.Restore();
			if (!root)
			{
				root = new GameObject("AllInOne.Terrain");
				root.SetActive(false);
				Object.DontDestroyOnLoad(root);
				CreateShovel(db);
			}
			// Character selection can load an inventory before a network scene exists.
			// Preserve the old item even when the recipe or the entire module is disabled.
			if (!db.m_items.Contains(shovel)) db.m_items.Add(shovel);
			if (!scene || !scene.GetPrefab("forge"))
			{
				db.UpdateRegisters();
				return;
			}
			Register(scene, shovel);
			recipe.m_craftingStation = recipe.m_repairStation = scene.GetPrefab("forge").GetComponent<CraftingStation>();
			if (!db.m_recipes.Contains(recipe)) db.m_recipes.Add(recipe);
			foreach (var tool in Tools)
			{
				var item = tool.Item == "ATM_Shovel" ? shovel : db.GetItemPrefab(tool.Item);
				tool.Table = item.GetComponent<ItemDrop>().m_itemData.m_shared.m_buildPieces;
				var table = tool.Item == "ATM_Shovel" ? db.GetItemPrefab("Hoe").GetComponent<ItemDrop>().m_itemData.m_shared.m_buildPieces : tool.Table;
				var source = table.m_pieces.Find(p => p && p.name == tool.Source);
				if (!source || !source.GetComponent<TerrainOp>())
				{
					AllInOnePlugin.Log.LogWarning(Loc.T("TerrainCatalog.Missing_terrain_tool") + tool.Source);
					continue;
				}
				if (!tool.Custom)
				{
					if (!tool.Operation || tool.Operation.gameObject != source)
						tool.OriginalDescription = source.GetComponent<Piece>().m_description;
					tool.Operation = source.GetComponent<TerrainOp>();
					continue;
				}
				if (!tool.Operation) Clone(tool, source);
				Register(scene, tool.Operation.gameObject);
			}
			Refresh();
			db.UpdateRegisters();
			installedScene = scene;
			installedDatabase = db;
		}
		finally { installing = false; }
	}

	private static void Register(ZNetScene scene, GameObject go)
	{
		int hash = go.name.GetStableHashCode();
		if (Access.Named(scene).ContainsKey(hash)) return;
		Access.Named(scene).Add(hash, go);
		if (!scene.m_prefabs.Contains(go)) scene.m_prefabs.Add(go);
	}

	private static void CreateShovel(ObjectDB db)
	{
		var parent = root.transform;
		shovel = Object.Instantiate(db.GetItemPrefab("Hoe"), parent, false);
		shovel.name = "ATM_Shovel";
		var drop = shovel.GetComponent<ItemDrop>();
		drop.m_itemData.m_dropPrefab = shovel;
		var shared = drop.m_itemData.m_shared;
		shared.m_name = "$aio_shovel";
		if (!Settings.Dedicated) shared.m_icons = new[] { TerrainPreview.Icon(Index["lower_v2".GetStableHashCode()]) };
		shared.m_description = "$aio_shovel_desc";
		var table = Object.Instantiate(shared.m_buildPieces, parent, false);
		table.name = "_ShovelPieceTable";
		table.m_pieces.Clear();
		table.m_canRemovePieces = false;
		shared.m_buildPieces = table;
		var blade = shovel.transform.Find("attach/visual/blade");
		if (blade)
		{
			blade.localPosition = new Vector3(0, -.01f, .815f);
			blade.localRotation = Quaternion.identity;
			blade.localScale = new Vector3(.225f, .08f, .6f);
		}
		recipe = ScriptableObject.CreateInstance<Recipe>();
		recipe.name = "Recipe_ATM_Shovel";
		recipe.m_item = drop;
		recipe.m_amount = recipe.m_minStationLevel = 1;
		recipe.m_enabled = false;
		recipe.m_resources = new[] { Material("Wood", 5), Material("Iron", 2) };
		Piece.Requirement Material(string id, int count) => new()
		{
			m_resItem = db.GetItemPrefab(id).GetComponent<ItemDrop>(), m_amount = count, m_amountPerLevel = 1, m_recover = true
		};
	}

	private static void Clone(Tool tool, GameObject source)
	{
		var go = Object.Instantiate(source, root.transform, false);
		go.name = tool.Id;
		var piece = go.GetComponent<Piece>();
		piece.m_name = tool.Name;
		if (!Settings.Dedicated) piece.m_icon = TerrainPreview.Icon(tool);
		piece.m_description = tool.Description;
		tool.Operation = go.GetComponent<TerrainOp>();
		var s = tool.Operation.m_settings;
		s.m_square = tool.Square;
		if (tool.Id.Contains("_path")) s.m_level = s.m_smooth = false;
		if (tool.Id == "remove_terrain_mods")
		{
			s.m_level = s.m_raise = s.m_smooth = s.m_paintCleared = false;
			piece.m_allowedInDeepSnow = true;
		}
		if (tool.Id == "lower_v2")
		{
			s.m_raiseDelta = -.5f;
			s.m_raiseRadius = 1.5f;
			s.m_raisePower = .5f;
			piece.m_resources = Array.Empty<Piece.Requirement>();
			tool.Operation.m_spawnOnPlaced = null;
			var ghost = go.transform.Find("_GhostOnly");
			if (ghost) ghost.localRotation = Quaternion.Euler(270, 0, 0);
		}
	}

	internal static void Refresh()
	{
		if (!root) return;
		if (recipe) recipe.m_enabled = TerrainModule.Active && TerrainModule.Shovel.Value;
		foreach (var tool in Tools)
		{
			if (!tool.Operation || !tool.Table) continue;
			var go = tool.Operation.gameObject;
			var piece = go.GetComponent<Piece>();
			if (!tool.Custom)
			{
				piece.m_description = tool.Allowed ? tool.Description : tool.OriginalDescription;
				continue;
			}
			piece.m_enabled = tool.Allowed;
			if (!tool.Allowed) tool.Table.m_pieces.Remove(go);
			else if (!tool.Table.m_pieces.Contains(go)) tool.Table.m_pieces.Add(go);
		}
		TerrainRadius.Apply();
		if (!installing && !Settings.Dedicated && Settings.Ready && Player.m_localPlayer)
		{
			Player.m_localPlayer.UpdateKnownRecipesList();
			if (Player.m_localPlayer.InPlaceMode()) Player.m_localPlayer.UpdateAvailablePiecesList();
		}
	}

	internal static void Shutdown()
	{
		foreach (var tool in Tools)
		{
			if (tool.Operation && tool.Table)
			{
				if (tool.Custom) tool.Table.m_pieces.Remove(tool.Operation.gameObject);
				else tool.Operation.GetComponent<Piece>().m_description = tool.OriginalDescription;
			}
			tool.Operation = null;
			tool.Table = null;
		}
		if (recipe) Object.Destroy(recipe);
		if (root) Object.Destroy(root);
	}
}
