// More Vanilla Build Prefabs 1.7.3 by Searica. ServerSync owns the session, including the piece rules.
using System;
using System.Collections.Generic;
using System.Linq;
using AllInOne;
using BepInEx.Configuration;
using HarmonyLib;
using Jotunn.Managers;
using MVBP.PieceManagement;
using MVBP.PrefabManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using PackSettings = AllInOne.Settings;

namespace MVBP;

internal static class Log
{
	internal enum InfoLevel { Low, Medium, High }
	internal static ConfigEntry<InfoLevel> Verbosity;
	internal static void LogInfo(object data, InfoLevel level = InfoLevel.Low)
	{
		if (Verbosity.Value >= level) AllInOnePlugin.Log.LogInfo(data);
	}
	internal static void LogDebug(object data) => AllInOnePlugin.Log.LogDebug(data);
	internal static void LogWarning(object data) => AllInOnePlugin.Log.LogWarning(data);
	internal static void LogError(object data) => AllInOnePlugin.Log.LogError(data);
}

[HarmonyPatch]
internal static class MorePrefabs
{
	private static ConfigEntry<bool> creative, all, adminsOnly, adminRemoval, crops, comfort, seasonal,
		playerBase, fortress, portal, wood, beds, barrels;
	private static ConfigEntry<string> support;
	private static bool initialized, inWorld, valid;
	private static float rate;
	internal static readonly HashSet<string> IgnoreWearNTearPatchesSet = new(StringComparer.Ordinal);
	internal static bool Dirty;
	internal static bool Ready => inWorld && valid && PackSettings.Ready && !Dirty;
	internal static bool AllowsBlueprint(GameObject prefab, bool admin)
	{
		if (!prefab) return false;
		if (IsSeasonal(prefab)) return Ready && SeasonalPiecePatchesEnabled;
		return !PrefabConfigManager.TryGetPrefabConfig(prefab, out var config, true) || Ready && Enabled(config, admin);
	}

	internal static bool IsSeasonal(GameObject prefab) =>
		SeasonalPieceMananger.SeasonalPiecePrefabMap.TryGetValue(prefab.name, out var seasonalPrefab) && seasonalPrefab;
	internal static bool IsAdminDeconstructOtherPlayers => adminRemoval.Value;
	internal static bool ComfortPatchesEnabled => comfort.Value;
	internal static bool SeasonalPiecePatchesEnabled => valid && inWorld && seasonal.Value;
	internal static bool PlayerBasePatchesEnabled => playerBase.Value;
	internal static bool FortressPiecePatchesEnabeld => fortress.Value;
	internal static bool PatchPortalTexture => !PackSettings.Dedicated && portal.Value;
	internal static bool PatchDvergrWoodTexture => !PackSettings.Dedicated && wood.Value;
	internal static bool IsEnableBedPatches => beds.Value;
	internal static bool IsEnableFermenterPatches => barrels.Value;

	internal static bool Enabled(PrefabConfig config, bool admin) =>
		valid && inWorld && config.ResourcesAvailable && (config.Rule.Enabled || all.Value) &&
		(!config.Rule.CreativeMode || creative.Value && (!adminsOnly.Value || admin)) &&
		(crops.Value || config.PieceGroup != PieceClassification.VanillaCrop);

	private static ConfigEntry<T> Bind<T>(string key, T value, string label, string help, bool local = false)
	{
		var entry = PackSettings.Module("MorePrefabs - General", key, value, Loc.T("MorePrefabs.More_vanilla_build_pieces"), label, help, local);
		entry.SettingChanged += (_, _) => Dirty = true;
		return entry;
	}

	internal static void Initialize()
	{
		creative = Bind("CreativeMode", false, Loc.T("MorePrefabs.Creative_Mode"), Loc.T("config.MorePrefabs.CreativeMode.help"));
		all = Bind("ForceAllPrefabs", false, Loc.T("MorePrefabs.Force_All_Prefabs"), Loc.T("config.MorePrefabs.ForceAllPrefabs.help"));
		adminsOnly = Bind("CreatorShopAdminOnly", false, Loc.T("MorePrefabs.Creator_Shop_Admin_Only"), Loc.T("config.MorePrefabs.CreatorShopAdminOnly.help"));
		adminRemoval = Bind("AdminDeconstructOtherPlayers", true, Loc.T("MorePrefabs.Admin_Deconstruct_Other_Players"), Loc.T("config.MorePrefabs.AdminDeconstructOtherPlayers.help"));
		crops = Bind("HammerCrops", false, Loc.T("MorePrefabs.Hammer_Crops"), Loc.T("config.MorePrefabs.HammerCrops.help"));
		comfort = Bind("ComfortPatches", true, Loc.T("MorePrefabs.Comfort_Patches"), Loc.T("config.MorePrefabs.ComfortPatches.help"));
		playerBase = Bind("PlayerBasePatches", true, Loc.T("MorePrefabs.Player_Base_Patches"), Loc.T("config.MorePrefabs.PlayerBasePatches.help"));
		seasonal = Bind("SeasonalPieces", true, Loc.T("MorePrefabs.Seasonal_Pieces"), Loc.T("config.MorePrefabs.SeasonalPieces.help"));
		fortress = Bind("FortressPieces", false, Loc.T("MorePrefabs.Fortress_Pieces"), Loc.T("config.MorePrefabs.FortressPieces.help"));
		support = Bind("IgnoreWearNTearPatches", "", Loc.T("MorePrefabs.Ignore_Wear_NTear_Patches"), Loc.T("config.MorePrefabs.IgnoreWearNTearPatches.help"));
		portal = Bind("PortalTexturePatch", false, Loc.T("MorePrefabs.Portal_Texture_Patch"), Loc.T("config.MorePrefabs.PortalTexturePatch.help"), true);
		wood = Bind("DvergrWoodPatch", false, Loc.T("MorePrefabs.Dvergr_Wood_Patch"), Loc.T("config.MorePrefabs.DvergrWoodPatch.help"), true);
		beds = Bind("BedPatches", false, Loc.T("MorePrefabs.Bed_Patches"), Loc.T("config.MorePrefabs.BedPatches.help"));
		barrels = Bind("FermenterPatches", false, Loc.T("MorePrefabs.Fermenter_Patches"), Loc.T("config.MorePrefabs.FermenterPatches.help"));
		Log.Verbosity = Bind("Verbosity", Log.InfoLevel.Low, Loc.T("MorePrefabs.Verbosity"), Loc.T("config.MorePrefabs.Verbosity.help"), true);
		PieceRules.Bind();
	}

	[HarmonyPrefix, HarmonyPriority(Priority.High), HarmonyPatch(typeof(ZoneSystem), "Start")]
	private static void Begin()
	{
		if (SceneManager.GetActiveScene().name != "main") return;
		inWorld = true;
		Dirty = true;
		Refresh();
	}

	[HarmonyPostfix, HarmonyPatch(typeof(ZNet), "Update")]
	private static void Poll()
	{
		if (!inWorld) return;
		PrefabAuthority.Poll();
		if (Dirty || rate != Game.m_resourceRate) Refresh();
	}

	private static void Refresh()
	{
		if (!PackSettings.Ready || !ZNetScene.instance || !ObjectDB.instance || !ZNet.instance) return;
		rate = Game.m_resourceRate;
		Dirty = false;
		valid = false;
		try
		{
			if (!initialized)
			{
				PieceCategoryManager.AddCustomPieceCategories();
				SeasonalPieceMananger.Initialize();
				SfxManager.Initialize();
				MVPrefabManager.Initialize();
				initialized = true;
			}
			else if (!PackSettings.Dedicated && IconManager.NeedsResume)
				IconManager.Resume();
			valid = PieceRules.Apply();
			IgnoreWearNTearPatchesSet.Clear();
			IgnoreWearNTearPatchesSet.UnionWith(support.Value.Split(',', ';').Select(s => s.Trim()));
			if (!PackSettings.Dedicated && Player.m_localPlayer && Player.m_localPlayer.GetRightItem()?.m_shared.m_buildPieces)
				Player.m_localPlayer.HideHandItems();
			MVPrefabManager.ApplyPrefabConfigSettings();
			var configs = PrefabConfigManager.GetPrefabConfigs();
			foreach (var table in PieceManager.Instance.GetPieceTables())
				if (table) PieceTableManager.UpdatePieceTable(table, configs);
			SeasonalPieceMananger.UpdateSeasonalPieces();
			try
			{
				global::PlanBuild.PlanningModule.UpdateScanPieces();
				if (!PackSettings.Dedicated)
					ExtraSnapsMadeEasy.ExtraSnapPoints.ExtraSnapsAdder.AddExtraSnapPoints(Loc.T("MorePrefabs.Refresh_vanilla_piece_snap_points"), true);
			}
			catch (Exception error) { Log.LogWarning(Loc.T("MorePrefabs.Failed_to_refresh_snap_points_or_blueprints") + error.Message); }
		}
		catch (Exception ex)
		{
			valid = false;
			Log.LogError(Loc.T("MorePrefabs.Build_pieces_failed_to_load_Building_paused") + ex);
		}
	}

	[HarmonyPrefix, HarmonyPatch(typeof(ZNet), "Shutdown")]
	private static void End()
	{
		inWorld = valid = false;
		PrefabAuthority.Reset();
		IgnoreWearNTearPatchesSet.Clear();
		PieceRules.Reset();
		if (!initialized) return;
		IconManager.Stop();
		SeasonalPieceMananger.UpdateSeasonalPieces();
		foreach (var table in PieceManager.Instance.GetPieceTables())
			if (table) PieceTableManager.UpdatePieceTable(table, new List<PrefabConfig>());
		foreach (var config in PrefabConfigManager.GetPrefabConfigs()) config.Restore();
	}
}
