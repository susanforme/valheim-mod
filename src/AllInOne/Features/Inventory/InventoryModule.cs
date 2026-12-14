using System;
using ExtraSlots;
using AllInOne.InventoryFeatures;
using HarmonyLib;
using SlotSettings = ExtraSlots.ExtraSlots;

namespace AllInOne;

internal static class InventoryModule
{
	internal static void Initialize(AllInOnePlugin host, Harmony harmony)
	{
		Wardrobe.Bind();
		SlotSettings.Bind(host, harmony);
		CompatibilityHelper.BindSettings();
		PathOfValheimanCompat.BindSettings();
		if (!Settings.Dedicated) SlotEditors.Register();
		Slots.InitializeSlots();
		if (!Settings.Dedicated)
		{
			EquipmentPanel.ReorderVanillaSlots();
			CompatibilityHelper.CheckForCompatibility();
		}
		BackpackRuntime.Initialize(harmony);
	}

	// The character owner handles local slots. A dedicated server can own unattended graves.
	internal static bool ServerPatch(Type type) => InventorySize.IsServerPatch(type)
		|| TombStoneInteraction.ServerPatch(type) || BackpackRuntime.ServerPatch(type);

	internal static bool OwnPatches(Type type) => BackpackRuntime.OwnPatches(type);

	internal static void Tick()
	{
		InventorySize.EnsurePrefabs();
		Wardrobe.Tick();
		if (!Settings.Dedicated && Settings.Ready) BackpackRuntime.Tick();
	}

	internal static void UpdatePlayer()
	{
		if (!SlotSession.ApplyPending()) return;
		SlotLock.HandleInput();
		QuickBars.UpdateItemUse();
		InventorySize.EnforceRows();
		InventorySize.EnforceStackSize();
	}

	internal static void LateTick()
	{
		if (Settings.Dedicated || !SlotSession.ApplyPending()) return;
		if (InventoryGui.instance && !SlotSettings.IsAwaitingForSlotsUpdate() && ItemsSlotsValidation.HasPendingValidation)
			ItemsSlotsValidation.Validate();
	}

	internal static void DrawBar() => QuickSlots.Draw();
	internal static void DrawWindow() => Wardrobe.Draw();

	internal static void ResetSession()
	{
		InventorySize.ResetStackRules();
		InventorySize.ResetRows();
		Wardrobe.Reset();
		BackpackRuntime.ResetSession();
		if (Settings.Dedicated) return;
		SlotSession.EndWorld();
		SlotLock.Reset();
		EquipmentRow.Reset();
		global::ExtraSlots.HotBars.HotbarRows.Reset();
	}

	internal static void Shutdown()
	{
		BackpackRuntime.Shutdown();
		if (SlotSettings.instance == null) return;
		if (!Settings.Dedicated)
		{
			SlotSettings.CancelPendingUpdate();
			BBHCompat.Restore();
			CompatibilityHelper.RestoreOverrides();
			PathOfValheimanCompat.Shutdown();
			EpicLootCompat.UnregisterCompatibility();
		}
		SlotSettings.instance = null;
	}
}
