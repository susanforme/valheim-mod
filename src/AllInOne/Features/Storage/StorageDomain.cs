using System;
using AllInOne.Logistics;
using AllInOne.MultiUser;
using AllInOne.Storage;
using UnityEngine;

namespace AllInOne;

internal static class StorageDomain
{
	internal static void BindInventory() => StorageSettings.LoadConfig();

	internal static void Initialize()
	{
		ChestModule.Initialize();
		LogisticsModule.Bind();
		GroundStorage.Bind();
		CargoExtras.Bind();
		NearbyStorageWindow.Initialize();
		Signs.SignModule.Initialize();
	}

	internal static void InitializeClient()
	{
		Loc.Changed += ButtonRenderer.RefreshLabels;
		Loc.Changed += TrashDialog.Cancel;
		CompatibilitySupport.InitializeSlots();
		const string prefix = "QuickStackStore.Resources.";
		BorderRenderer.border = Helper.LoadSprite(prefix + "border.png", new Rect(0, 0, 1024, 1024));
		TrashModule.trashSprite = Helper.LoadSprite(prefix + "trash.png", new Rect(0, 0, 64, 64));
		TrashModule.bgSprite = Helper.LoadSprite(prefix + "trashmask.png", new Rect(0, 0, 96, 112));
	}

	internal static bool IsServerPatch(Type type) =>
		type.Namespace == typeof(ChestModule).Namespace || type == typeof(LogisticsLocks) ||
		type == typeof(CargoExtras) || type == typeof(Patch_Container_Awake_Register) || type == typeof(ContainerPatch);

	internal static void Tick()
	{
		FoodBarrelRules.Initialize();
		ChestModule.Tick();
		GroundStorage.Tick();
		LogisticsAuthority.Tick();
		Signs.SignModule.Tick();
	}

	internal static void TickClient()
	{
		NearbyStorageWindow.Tick();
		GridSelection.Tick();
		if (Settings.Ready && ZNet.instance && !ZNet.instance.HaveStopped) ChestSizes.Poll();
	}

	internal static void LateTick() => LogisticsAuthority.LateTick();

	internal static void ResetSession()
	{
		StorageTransfers.ResetSession();
		ChestHandoff.Reset();
		ContainerScanner.Reset();
		ChestModule.ResetSession();
		LogisticsAuthority.Reset();
		if (!Settings.Dedicated) { TrashDialog.Cancel(); GridSelection.Clear(); NearbyStorageWindow.Close(); }
	}

	internal static void Shutdown()
	{
		FoodBarrelRules.Shutdown();
		if (!Settings.Dedicated) { TrashDialog.Cancel(); GridSelection.Clear(); NearbyStorageWindow.Close(); }
		Loc.Changed -= ButtonRenderer.RefreshLabels;
		Loc.Changed -= TrashDialog.Cancel;
		GroundStorage.Reset();
		Signs.SignModule.Shutdown();
	}
}
