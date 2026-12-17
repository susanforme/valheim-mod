using SlotSettings = ExtraSlots.ExtraSlots;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

public static class BetterArcheryCompat
{
	[HarmonyPatch(typeof(FejdStartup), "Start")]
	private static class FejdStartup_Start_DisableBetterArcheryQuiver
	{
		private static void Postfix()
		{
			DisableQuiver();
		}
	}

	public const string GUID = "ishid4.mods.betterarchery";

	public static Assembly assembly;

	public static PluginInfo betterArcheryPlugin;

	public static ConfigEntry<bool> baEnableQuiver;

	public static void CheckForCompatibility()
	{
		if (!Chainloader.PluginInfos.TryGetValue("ishid4.mods.betterarchery", out betterArcheryPlugin))
		{
			return;
		}
		if (betterArcheryPlugin.Instance.Config.TryGetEntry("Quiver", "Enable Quiver", out baEnableQuiver))
		{
			baEnableQuiver.SettingChanged += delegate
			{
				DisableQuiver();
			};
		}
		if ((object)assembly == null)
		{
			assembly = Assembly.GetAssembly(betterArcheryPlugin.Instance.GetType());
		}
		assembly.RemoveHarmonyPatch(typeof(TombStone), "OnTakeAllSuccess", "BetterArchery.Tombstone+TombStone_OnTakeAllSuccess_Patch", "Postfix", "prevent inventory mess");
	}

	private static void DisableQuiver()
	{
		if (betterArcheryPlugin != null && baEnableQuiver != null && baEnableQuiver.Value)
		{
			CompatibilityHelper.Override(baEnableQuiver, false);
			SlotSettings.LogWarning(string.Format("Disabled the separate BetterArchery {0} quiver to avoid Extra Slots conflicts.", betterArcheryPlugin.Metadata.Version));
		}
	}
}
