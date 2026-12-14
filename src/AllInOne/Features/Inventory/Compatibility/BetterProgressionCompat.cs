using SlotSettings = ExtraSlots.ExtraSlots;
using System;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

public static class BetterProgressionCompat
{
	[HarmonyPatch(typeof(FejdStartup), "Start")]
	private static class FejdStartup_Start_DisableBetterProgressionQuiver
	{
		private static void Postfix()
		{
			ClearInventoryRowList();
			DisableInventoryRows(toggleInventoryRowFeature);
		}
	}

	public const string GUID = "Revel.BetterProgression";

	public static PluginInfo betterProgressionPlugin;

	public static object toggleOff;

	public static object toggleOn;

	public static Assembly assembly;

	public static ConfigEntryBase toggleInventoryRowFeature;

	public static ConfigDefinition definitionInventoryRowFeature = new ConfigDefinition("1 - General", "Enable Inventory Row Feature");

	public static ConfigEntry<string> addInventoryRowList;

	public static void CheckForCompatibility()
	{
		if (!Chainloader.PluginInfos.TryGetValue("Revel.BetterProgression", out betterProgressionPlugin))
		{
			return;
		}
		if ((object)assembly == null)
		{
			assembly = Assembly.GetAssembly(betterProgressionPlugin.Instance.GetType());
		}
		Type type = assembly.GetType("BetterProgression.BetterProgressionPlugin+Toggle");
		toggleOff = type.GetEnumValues().GetValue(0);
		toggleOn = type.GetEnumValues().GetValue(1);
		toggleInventoryRowFeature = betterProgressionPlugin.Instance.Config[definitionInventoryRowFeature];
		betterProgressionPlugin.Instance.Config.SettingChanged += delegate(object s, SettingChangedEventArgs e)
		{
			DisableInventoryRows(e.ChangedSetting);
		};
		if (betterProgressionPlugin.Instance.Config.TryGetEntry("4 - Inventory", "Add Inventory Row", out addInventoryRowList))
		{
			addInventoryRowList.SettingChanged += delegate
			{
				ClearInventoryRowList();
			};
		}
		AccessTools.Field(assembly.GetType("BetterProgression.InventoryUpdate"), "isAzuEPILoaded").SetValue(null, true);
		assembly.RemoveHarmonyPatch(typeof(InventoryGui), "Update", "BetterProgression.InventoryUpdate+InventoryGui_Update_Patch", "Postfix", "prevent inventory mess");
		assembly.RemoveHarmonyPatch(typeof(Container), "RPC_TakeAllResponse", "BetterProgression.InventoryUpdate+ContainerRPCRequestTakeAllPatch", "Postfix", "prevent inventory mess");
		assembly.RemoveHarmonyPatch(typeof(Inventory), "MoveAll", "BetterProgression.InventoryUpdate+MoveAllToPatch", "Postfix", "prevent inventory mess");
	}

	private static void ClearInventoryRowList()
	{
		if (betterProgressionPlugin != null && addInventoryRowList != null && !addInventoryRowList.Value.IsNullOrWhiteSpace())
		{
			CompatibilityHelper.Override(addInventoryRowList, "");
			SlotSettings.LogWarning("BetterProgression's Add Inventory Row was cleared to prevent issues with inventory grid.");
		}
	}

	private static void DisableInventoryRows(ConfigEntryBase configEntryBase)
	{
		if (configEntryBase != null && configEntryBase == toggleInventoryRowFeature && configEntryBase.BoxedValue.Equals(toggleOn))
		{
			CompatibilityHelper.Override(configEntryBase, toggleOff);
			SlotSettings.LogWarning("BetterProgression's Inventory Row Feature was disabled to prevent issues with inventory grid.");
		}
	}
}
