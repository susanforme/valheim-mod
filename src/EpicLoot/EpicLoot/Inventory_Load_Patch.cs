using System;
using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(Inventory), "Load", new Type[] { typeof(ZPackage) })]
public static class Inventory_Load_Patch
{
	public static void Postfix(Inventory __instance)
	{
		foreach (ItemDrop.ItemData item in __instance.m_inventory)
		{
			item.InitializeCustomData();
		}
	}
}
