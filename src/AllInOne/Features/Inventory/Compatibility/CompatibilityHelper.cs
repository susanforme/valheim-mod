using SlotSettings = ExtraSlots.ExtraSlots;
using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

internal static class CompatibilityHelper
{
	internal static ConfigEntry<bool> InventoryChangedBatching { get; private set; }

	// Older inventory plugins own their settings. Suppress conflicting features in memory only.
	private static readonly Dictionary<ConfigEntryBase, object> originals = new();
	private static bool restoring;

	internal static void Override(ConfigEntryBase entry, object value)
	{
		if (restoring || Equals(entry.BoxedValue, value)) return;
		originals[entry] = entry.BoxedValue;
		SetWithoutSaving(entry, value);
	}

	private static void SetWithoutSaving(ConfigEntryBase entry, object value)
	{
		var file = entry.ConfigFile;
		bool save = file.SaveOnConfigSet;
		file.SaveOnConfigSet = false;
		try { entry.BoxedValue = value; }
		finally { file.SaveOnConfigSet = save; }
	}

	internal static void RestoreOverrides()
	{
		restoring = true;
		try
		{
			foreach (var pair in originals) SetWithoutSaving(pair.Key, pair.Value);
			originals.Clear();
		}
		finally { restoring = false; }
	}

	internal static void BindSettings()
	{
		if (InventoryChangedBatching == null)
		{
			InventoryChangedBatching = AllInOne.Settings.Module("ExtraSlots - Mods compatibility", "Inventory Changed batching", true, Loc.T("CompatibilityHelper.Extra_slots_Mod_compatibility"), Loc.T("CompatibilityHelper.Inventory_Changed_batching"), Loc.T("config.CompatibilityHelper.Inventory_Changed_batching.help"), local: true);
		}
	}

	internal static void CheckForCompatibility()
	{
		EpicLootCompat.CheckForCompatibility();
		BetterArcheryCompat.CheckForCompatibility();
		PlantEasilyCompat.CheckForCompatibility();
		ValheimPlusCompat.CheckForCompatibility();
		BetterProgressionCompat.CheckForCompatibility();
		BBHCompat.CheckForCompatibility();
		Recycle_N_Reclaim.CheckForCompatibility();
		RequipMeCompat.CheckForCompatibility();
		ZenUICompat.CheckForCompatibility();
		PathOfValheimanCompat.CheckForCompatibility();
	}

	internal static void RemoveHarmonyPatch(this Assembly assembly, Type patchedType, string patchedMethod, string patcherClassName, string patcherClassMethod, string reason)
	{
		Type type = assembly.GetType(patcherClassName);
		if (type == null)
		{
			SlotSettings.LogInfo(patcherClassName + " is not found.");
			return;
		}
		MethodInfo methodInfo = AccessTools.Method(patchedType, patchedMethod);
		if ((object)methodInfo == null)
		{
			SlotSettings.LogInfo("Method " + patchedType.Name + "." + patchedMethod + " is not found.");
			return;
		}
		MethodInfo methodInfo2 = AccessTools.Method(type, patcherClassMethod);
		if ((object)methodInfo2 == null)
		{
			SlotSettings.LogInfo("Patch " + type.Name + "." + patcherClassMethod + " is not found.");
		}
		else
		{
			SlotSettings.instance.harmony.Unpatch(methodInfo, methodInfo2);
			SlotSettings.LogInfo(patcherClassName + ":" + patcherClassMethod + " was unpatched to " + reason + ".");
		}
	}

	internal static void RemoveHarmonyPatch(this Assembly assembly, MethodBase method, string patcherClassName, string patcherClassMethod, string reason)
	{
		Type type = assembly.GetType(patcherClassName);
		if (type == null)
		{
			SlotSettings.LogInfo(patcherClassName + " is not found.");
			return;
		}
		MethodInfo methodInfo = AccessTools.Method(type, patcherClassMethod);
		if ((object)methodInfo == null)
		{
			SlotSettings.LogInfo("Patch " + type.Name + "." + patcherClassMethod + " is not found.");
		}
		else
		{
			SlotSettings.instance.harmony.Unpatch(method, methodInfo);
			SlotSettings.LogInfo(patcherClassName + ":" + patcherClassMethod + " was unpatched to " + reason + ".");
		}
	}

	internal static void TryAddMethodToPatch(this Assembly assembly, List<MethodBase> list, string methodClassName, string methodName, string reason)
	{
		Type type = assembly.GetType(methodClassName);
		if (type == null)
		{
			SlotSettings.LogInfo(methodClassName + " is not found.");
			return;
		}
		MethodInfo methodInfo = AccessTools.Method(type, methodName);
		if ((object)methodInfo == null)
		{
			SlotSettings.LogInfo("Method " + type.Name + "." + methodName + " is not found.");
		}
		else
		{
			list.Add(methodInfo);
			SlotSettings.LogInfo(methodClassName + ":" + methodName + " is patched to " + reason + ".");
		}
	}
}
