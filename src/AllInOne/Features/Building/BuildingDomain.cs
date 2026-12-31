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
	private static bool placementEnabled;

	internal static void Initialize(AllInOnePlugin plugin)
	{
		new ExtraSnapsPlugin().Initialize();
		Camera.Initialize();
		PlanningModule.Initialize(plugin);
		TerrainTools.LandscapeTools.Initialize(plugin);
		PieceCatalog.Initialize();
		TemporaryTorch.Initialize();
		BuildMenu.MenuModule.Initialize();
		TerrainTools.TerrainModule.Initialize();
		Furniture.MoveModule.Initialize();
	}

	internal static bool OwnPatches(Type type) => type.Namespace == "PlanBuild" ||
		type.Namespace?.StartsWith("PlanBuild.", StringComparison.Ordinal) == true;

	internal static bool IsServerPatch(Type type) =>
		type.Namespace is "AllInOne.BuildMenu.Hammers" or "AllInOne.TerrainTools" or "BuildingPieces"
		|| type.Namespace?.StartsWith("BuildingPieces.", StringComparison.Ordinal) == true
		|| type == typeof(TorchAuthority)
		|| type == typeof(Patch_WearNTear_HaveSupport) || type == typeof(Furniture.SyncMovedPiece)
		|| type == typeof(Patch_Location_IsInsideNoBuildLocation) || type == typeof(Patch_CraftingStation_GetExtensions);

	internal static void Tick()
	{
		if (!ReferenceEquals(scene, ZNetScene.instance))
		{
			if (!Settings.Dedicated)
			{
				ExtraSnapsPlugin.Instance.SetActive(false);
				BuildTilt.Reset();
			}
			scene = ZNetScene.instance;
			BuildingCatalog.Reset();
			if (scene) BuildingCatalog.TablesChanged();
		}
		PieceCatalog.Tick();
		TemporaryTorch.Tick();
		TerrainTools.LandscapeTools.Tick();
		TerrainTools.TerrainModule.Tick();
		BuildMenu.MenuModule.Tick();
		Furniture.MoveModule.Tick();
		bool ready = Settings.Ready && scene && ZNet.instance && !ZNet.instance.HaveStopped && ObjectDB.instance;
		bool snapping = ready && !Settings.Dedicated && PlacementRules.Enabled;
		if (!Settings.Dedicated) ExtraSnapsPlugin.Instance.SetActive(snapping);
		if (!ready) return;
		BuildingCatalog.Flush(Settings.Dedicated, snapping && ExtraSnapsPlugin.Instance.ShouldUpdateExtraSnaps,
			RefreshPieces, RefreshSnaps, RefreshMenu);
	}

	private static void RefreshPieces()
	{
		try { TemporaryTorch.BindHammer(); }
		catch (Exception error) { AllInOnePlugin.Log.LogError("Could not bind temporary torch to hammer. " + error); }
		try { PlanningModule.UpdateScanPieces(); }
		catch (Exception error) { LogRefreshFailure(error); }
	}

	private static void RefreshSnaps()
	{
		if (!PlacementRules.Enabled) return;
		try { ExtraSnapsAdder.AddExtraSnapPoints(Loc.T("MorePrefabs.Refresh_vanilla_piece_snap_points"), true); }
		catch (Exception error) { LogRefreshFailure(error); }
	}

	private static void LogRefreshFailure(Exception error) =>
		AllInOnePlugin.Log.LogWarning("Failed to refresh snap points or blueprints. " + error);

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
		if (placementEnabled != PlacementRules.Enabled)
		{
			placementEnabled = PlacementRules.Enabled;
			BuildTilt.Reset();
			PlanBuild.Blueprints.BlueprintMirror.ClearCorrections();
			PlanBuild.Blueprints.BlueprintManager.RefreshDistance();
		}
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
		if (!Settings.Dedicated) ExtraSnapsPlugin.Instance?.SetActive(false);
		placementEnabled = false;
		BuildTilt.Reset();
		TemporaryTorch.Shutdown();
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
