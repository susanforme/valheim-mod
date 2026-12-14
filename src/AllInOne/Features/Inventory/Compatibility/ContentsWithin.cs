using AllInOne.InventoryFeatures.Storage;
using System;
using System.Reflection;
using AdventureBackpacks.Extensions;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace AllInOne.InventoryFeatures.Compatibility;

public static class ContentsWithin
{
	private static PluginInfo _plugin;

	private static Assembly _assembly;

	public static Type Main;

	public static Type InventoryGuiPatch;

	public static void Awake(Harmony harmony, string guidID)
	{
		if (!PlayerExtensions.IsDedicatedOrHeadless() && Chainloader.PluginInfos.TryGetValue(guidID, out _plugin))
		{
			_assembly = Assembly.LoadFile(_plugin.Location);
			Main = _assembly.GetType("ContentsWithin.ContentsWithin");
			InventoryGuiPatch = Main.GetNestedType("InventoryGuiPatch");
			MethodInfo original = AccessTools.Method(InventoryGuiPatch, "HasContainerAccess");
			if (InventoryGuiPatch != null)
			{
				harmony.Patch(original, new HarmonyMethod(typeof(ContentsWithin), "ContainerAccessPrefix"));
			}
		}
	}

	private static bool ContainerAccessPrefix(Container container, ref bool __result)
	{
		if (container == null || !container.IsBackpackProxy())
		{
			return true;
		}
		__result = false;
		return false;
	}
}
