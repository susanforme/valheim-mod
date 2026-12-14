using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;

namespace AllInOne.InventoryFeatures;

public static class ZenUICompat
{
	public const string GUID = "ZenDragon.ZenUI";

	public static Assembly assembly;

	public static PluginInfo plugin;

	public static void CheckForCompatibility()
	{
		if (Chainloader.PluginInfos.TryGetValue("ZenDragon.ZenUI", out plugin))
		{
			if ((object)assembly == null)
			{
				assembly = Assembly.GetAssembly(plugin.Instance.GetType());
			}
			assembly.RemoveHarmonyPatch(typeof(Humanoid), "EquipItem", "ZenUI.Section.InventoryEquip", "Humanoid_EquipItem", "prevent item from going into assigned slot on equip");
			assembly.RemoveHarmonyPatch(typeof(InventoryGrid), "DropItem", "ZenUI.Section.InventoryEquip", "InventoryGrid_DropItem", "disable check if item in assigned slot");
		}
	}
}
