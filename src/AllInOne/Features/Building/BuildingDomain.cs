using System;
using BuildingPieces;
using BuildingPlacement;
using ExtraSnapsMadeEasy;
using ExtraSnapsMadeEasy.ExtraSnapPoints;
using PlanBuild;

namespace AllInOne;

internal static class BuildingDomain
{
	private static readonly BuildCameraController Camera = new();
	private static ZNetScene scene;

	internal static void Initialize(AllInOnePlugin plugin)
	{
		new ExtraSnapsPlugin().Initialize();
		Camera.Initialize();
		PlanningModule.Initialize(plugin);
		TerrainTools.LandscapeTools.Initialize(plugin);
		PieceCatalog.Initialize();
		BuildMenu.MenuModule.Initialize();
		TerrainTools.TerrainModule.Initialize();
		Furniture.MoveModule.Initialize();
	}

	internal static bool OwnPatches(Type type) => type.Namespace == "PlanBuild" ||
		type.Namespace?.StartsWith("PlanBuild.", StringComparison.Ordinal) == true;

	internal static bool IsServerPatch(Type type) =>
		type.Namespace is "AllInOne.BuildMenu.Hammers" or "AllInOne.TerrainTools" or "BuildingPieces"
		|| type.Namespace?.StartsWith("BuildingPieces.", StringComparison.Ordinal) == true
		|| type == typeof(Patch_WearNTear_HaveSupport) || type == typeof(Furniture.SyncMovedPiece)
		|| type == typeof(Patch_Location_IsInsideNoBuildLocation) || type == typeof(Patch_CraftingStation_GetExtensions);

	internal static void Tick()
	{
		if (!ReferenceEquals(scene, ZNetScene.instance))
		{
			scene = ZNetScene.instance;
			BuildingCatalog.Reset();
			if (scene) BuildingCatalog.TablesChanged();
		}
		PieceCatalog.Tick();
		TerrainTools.LandscapeTools.Tick();
		TerrainTools.TerrainModule.Tick();
		BuildMenu.MenuModule.Tick();
		Furniture.MoveModule.Tick();
		if (!Settings.Ready || !scene || !ZNet.instance || ZNet.instance.HaveStopped || !ObjectDB.instance) return;
		BuildingCatalog.Flush(Settings.Dedicated, !Settings.Dedicated && ExtraSnapsPlugin.Instance.ShouldUpdateExtraSnaps,
			RefreshPlans, RefreshSnaps, RefreshMenu);
	}

	private static void RefreshPlans()
	{
		try { PlanningModule.UpdateScanPieces(); }
		catch (Exception error) { LogRefreshFailure(error); }
	}

	private static void RefreshSnaps()
	{
		try { ExtraSnapsAdder.AddExtraSnapPoints(Loc.T("MorePrefabs.Refresh_vanilla_piece_snap_points"), true); }
		catch (Exception error) { LogRefreshFailure(error); }
	}

	private static void LogRefreshFailure(Exception error) =>
		AllInOnePlugin.Log.LogWarning(Loc.T("MorePrefabs.Failed_to_refresh_snap_points_or_blueprints") + error);

	private static void RefreshMenu()
	{
		var player = Player.m_localPlayer;
		if (!player || !ZoneSystem.instance) return;
		player.UpdateKnownRecipesList();
		if (player.m_buildPieces) player.UpdateAvailablePiecesList();
		BuildMenu.MenuModule.Refresh();
		if (InventoryGui.instance && InventoryGui.IsVisible()) InventoryGui.instance.UpdateCraftingPanel();
	}

	internal static void TickClient()
	{
		PlanningModule.Tick();
		Camera.Tick();
		if (!ZNet.instance || ZNet.instance.HaveStopped) return;
		BuildTilt.HandleInput();
		AutoDoors.Poll();
		BlueprintTool.HandleInput();
		BlueprintTool.UpdatePaste();
		BlueprintTool.UpdatePreview();
	}

	internal static void Draw()
	{
		TerrainTools.TerrainModule.Draw();
		BlueprintTool.Draw();
	}

	internal static void Shutdown()
	{
		Furniture.MoveModule.Shutdown();
		TerrainTools.TerrainModule.Shutdown();
		BuildMenu.MenuModule.Shutdown();
		TerrainTools.LandscapeTools.Shutdown();
		PlanningModule.Shutdown();
		if (!Settings.Dedicated) Camera.Shutdown();
		scene = null;
		BuildingCatalog.Reset();
	}
}
