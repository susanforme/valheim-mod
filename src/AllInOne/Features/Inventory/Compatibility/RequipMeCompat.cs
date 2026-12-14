using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;

namespace AllInOne.InventoryFeatures;

public static class RequipMeCompat
{
	public const string GUID = "neobotics.valheim_mod.requipme";

	public static Assembly assembly;

	public static PluginInfo plugin;

	public static void CheckForCompatibility()
	{
		if (Chainloader.PluginInfos.TryGetValue("neobotics.valheim_mod.requipme", out plugin))
		{
			if ((object)assembly == null)
			{
				assembly = Assembly.GetAssembly(plugin.Instance.GetType());
			}
			assembly.RemoveHarmonyPatch(typeof(TombStone), "OnTakeAllSuccess", "neobotics.ValheimMods.RequipMe+On_Take_All_Success_Patch", "Postfix", "prevent inventory mess on tombstone equip");
			assembly.RemoveHarmonyPatch(typeof(TombStone), "EasyFitInInventory", "neobotics.ValheimMods.RequipMe+EasyFitInInventory_Patch", "Postfix", "prevent inventory mess on tombstone equip");
		}
	}
}
