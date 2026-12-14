// ItemDrawers remembers a prefab even when the final stack is removed.
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Bootstrap;
using HarmonyLib;
using Item = ItemDrop.ItemData;

namespace AllInOne.MultiUser;

internal static class DrawerRules
{
	private static readonly Type Drawer = Chainloader.PluginInfos.ContainsKey("mkz.itemdrawers")
		? AccessTools.TypeByName("DrawerContainer, itemdrawers") : null;
	private static readonly FieldInfo Stored = Drawer == null ? null : AccessTools.Field(Drawer, "_item");

	internal static bool Accepts(Container box, Item offer)
	{
		if (offer == null || Stored == null || !Drawer.IsInstanceOfType(box)) return true;
		var stored = Stored.GetValue(box) as Item;
		return stored == null || stored.m_dropPrefab == offer.m_dropPrefab;
	}

	[HarmonyPatch]
	private static class Update
	{
		private static bool Prepare() => Stored != null;
		private static MethodBase TargetMethod() => AccessTools.Method(Drawer, "OnInventoryChanged");
		private static void Prefix(Container __instance)
		{
			if (ChestModule.Enabled && __instance.m_inventory.GetAllItems().Count > 0)
				Stored.SetValue(__instance, Clone(__instance.m_inventory.GetAllItems()[0]));
		}
	}

	private static Item Clone(Item item)
	{
		var copy = item.Clone();
		copy.m_shared = (Item.SharedData)AccessTools.Method(typeof(object), "MemberwiseClone").Invoke(item.m_shared, null);
		return copy;
	}

	[HarmonyPatch]
	private static class DetachedPrefab
	{
		private static bool Prepare() => Stored != null;
		private static MethodBase TargetMethod() => AccessTools.Method(Drawer, "AddItem");
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			bool prefab = false;
			foreach (var instruction in instructions)
			{
				if (prefab && instruction.StoresField(Stored))
					yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(DrawerRules), nameof(Clone)));
				prefab = instruction.LoadsField(AccessTools.Field(typeof(ItemDrop), "m_itemData"));
				yield return instruction;
			}
		}
	}

	[HarmonyPatch]
	private static class Admission
	{
		private static bool Prepare() => Stored != null;
		[HarmonyPrefix, HarmonyPriority(Priority.First)]
		[HarmonyPatch(typeof(Inventory), "CanAddItem", typeof(Item), typeof(int))]
		[HarmonyPatch(typeof(Inventory), "AddItem", typeof(Item))]
		[HarmonyPatch(typeof(Inventory), "AddItem", typeof(Item), typeof(int), typeof(int), typeof(int), typeof(bool))]
		private static bool Check(Inventory __instance, Item item)
		{
			if (!ChestModule.Enabled) return true;
			ChestModule.Remote(__instance, out var box);
			return !box || box.m_loading || Accepts(box, item);
		}
	}
}
