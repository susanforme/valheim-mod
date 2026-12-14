using System.IO;
using System.Reflection;
using BepInEx;
using Jotunn.Managers;
using Jotunn.Utils;
using PlanBuild.Blueprints;
using PlanBuild.Plans;
using UnityEngine;

namespace PlanBuild;

// PlanBuild 0.20.0 (WTFPL), by MarcoPogo, Algorithman and Jules.
// https://github.com/sirskunkalot/PlanBuild
// Original prefab IDs and files are shared with the standalone release.
internal static class PlanningModule
{
	internal static AllInOne.AllInOnePlugin Instance { get; private set; }

	internal static void Initialize(AllInOne.AllInOnePlugin plugin)
	{
		Instance = plugin;
		Assembly assembly = typeof(PlanningModule).Assembly;
		Config.Init();
		AssetBundle assetBundle = AssetUtils.LoadAssetBundleFromResources("blueprints", assembly);
		BlueprintAssets.Load(assetBundle);
		assetBundle.Unload(unloadAllLoadedObjects: false);
		BlueprintManager.Init();
		AssetBundle assetBundle2 = AssetUtils.LoadAssetBundleFromResources("planbuild", assembly);
		PlanTotemPrefab.Create(assetBundle2);
		PlanCrystalPrefab.Create(assetBundle2);
		PlanHammerPrefab.Create(assetBundle2);
		assetBundle2.Unload(unloadAllLoadedObjects: false);
		PlanTotem.Init();
		PlanManager.Init();
		Patches.Apply();
	}

	internal static void Shutdown()
	{
		PlanAuthority.Clear();
		Patches.Harmony.UnpatchSelf();
		Instance = null;
	}

	internal static void Tick()
	{
		PlanAuthority.Tick();
		BlueprintSync.Tick();
		if (ZInput.instance != null && (!Settings.instance || !Settings.instance.isActiveAndEnabled))
		{
			if (BlueprintGUI.IsAvailable() && !SelectionSaveGUI.IsVisible() && !TerrainModGUI.IsVisible() && !SelectionGUI.IsVisible() && (PlanBuild.Config.AllowMarketHotkey.Value || PlanAuthority.Admin) && ZInput.GetButtonDown(PlanBuild.Config.MarketHotkeyButton.Name))
			{
				BlueprintGUI.Instance.Toggle();
			}
			if (BlueprintGUI.IsVisible() && !BlueprintGUI.TextFieldHasFocus() && ZInput.GetButtonDown("Use"))
			{
				BlueprintGUI.Instance.Toggle(shutWindow: true);
				ZInput.ResetButtonStatus("Use");
			}
		}
	}

	internal static void UpdateScanPieces()
	{
		if (Instance && ZNetScene.instance && PieceManager.Instance.GetPieceTable("_PlanHammerPieceTable"))
			PlanDB.Instance.ScanPieceTables();
	}
}
