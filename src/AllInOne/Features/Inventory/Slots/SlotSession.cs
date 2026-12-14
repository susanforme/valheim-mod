using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

[HarmonyPatch]
internal static class SlotSession
{
	private static readonly List<Action> pending = new();
	private static bool leaving;

	internal static bool Ready => !leaving && AllInOne.Settings.Ready;

	// ServerSync sets entries one by one. Never relocate items against an incomplete snapshot.
	internal static void Watch<T>(Action refresh, params ConfigEntry<T>[] entries)
	{
		foreach (var entry in entries)
		{
			entry.SettingChanged += (_, _) =>
			{
				if (Ready && !ServerSync.ConfigSync.ProcessingServerUpdate)
					refresh();
				else if (!pending.Contains(refresh))
					pending.Add(refresh);
			};
		}
	}

	[HarmonyPrefix, HarmonyPatch(typeof(Game), nameof(Game.FindSpawnPoint))]
	internal static bool ApplyPending()
	{
		if (!Ready || ServerSync.ConfigSync.ProcessingServerUpdate) return false;
		if (pending.Count == 0) return true;
		var callbacks = pending.ToArray();
		pending.Clear();
		foreach (var callback in callbacks) callback();
		return true;
	}

	[HarmonyPostfix, HarmonyPatch(typeof(ZNet), nameof(ZNet.Awake))]
	private static void BeginWorld() => leaving = false;

	[HarmonyPrefix, HarmonyPatch(typeof(FejdStartup), nameof(FejdStartup.SetupCharacterPreview))]
	private static void BeforePreview()
	{
		leaving = false;
		ApplyPending();
	}

	internal static void EndWorld()
	{
		leaving = true;
		pending.Clear();
		SlotSettings.CancelPendingUpdate();
		Slots.ClearCachedItems();
		SlotsProgression.ResetSession();
		DeferredInventory.ClearSession();
		ItemNameTokens.itemNames.Clear();
	}
}
