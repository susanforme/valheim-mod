using SlotSettings = ExtraSlots.ExtraSlots;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

public static class BBHCompat
{
	[HarmonyPatch(typeof(Inventory), "GetAmmoItem")]
	internal static class Inventory_GetAmmoItem_BBHFix
	{
		private static void Postfix(Inventory __instance, string ammoName, string matchPrefabName, ref ItemDrop.ItemData __result)
		{
			if (!isEnabled || __instance != Player.m_localPlayer?.GetInventory() || (__result != null && __result == Player.m_localPlayer.GetAmmoItem()))
			{
				return;
			}
			Inventory quiverBarInventory = GetQuiverBarInventory(Player.m_localPlayer);
			if (quiverBarInventory == null || quiverBarInventory.m_temoraryInventory || quiverBarInventory.m_inventory == null)
			{
				return;
			}
			ItemDrop.ItemData itemData = null;
			foreach (ItemDrop.ItemData item in quiverBarInventory.m_inventory.Where((ItemDrop.ItemData item) => IsItemFitsFilter(item, ammoName, matchPrefabName)))
			{
				if (itemData == null)
				{
					itemData = item;
				}
				if (item.m_equipped)
				{
					__result = item;
					return;
				}
			}
			if (itemData != null)
			{
				__result = itemData;
			}
		}

		private static bool IsItemFitsFilter(ItemDrop.ItemData item, string ammoName, string matchPrefabName = null)
		{
			return item?.m_shared != null && (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Ammo || item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.AmmoNonEquipable || item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Consumable) && item.m_shared.m_ammoType == ammoName && (matchPrefabName == null || item.m_dropPrefab?.name == matchPrefabName);
		}
	}

	[HarmonyPatch(typeof(Inventory), "CountItems")]
	internal static class Inventory_CountItems_BBHFix
	{
		private static void Postfix(Inventory __instance, string name, ref int __result, int quality = -1, bool matchWorldLevel = true)
		{
			if (!isEnabled || __instance != Player.m_localPlayer?.GetInventory())
			{
				return;
			}
			Inventory quiverBarInventory = GetQuiverBarInventory(Player.m_localPlayer);
			if (quiverBarInventory != null && !quiverBarInventory.m_temoraryInventory && quiverBarInventory.m_inventory != null)
			{
				__result += quiverBarInventory.m_inventory.Where((ItemDrop.ItemData itemData) => IsItemFitsFilter(itemData, name, quality, matchWorldLevel)).Sum((ItemDrop.ItemData itemData) => itemData.m_stack);
			}
		}

		private static bool IsItemFitsFilter(ItemDrop.ItemData item, string name, int quality = -1, bool matchWorldLevel = true)
		{
			return item?.m_shared != null && (name == null || item.m_shared.m_name == name) && (quality < 0 || quality == item.m_quality) && (!matchWorldLevel || item.m_worldLevel >= Game.m_worldLevel);
		}
	}

	[HarmonyPatch(typeof(Humanoid), "UnequipItem")]
	public static class Humanoid_UnequipItem_QuiverInventoryCache
	{
		private static void Postfix(Humanoid __instance)
		{
			if (isEnabled && __instance == Player.m_localPlayer)
			{
				quiverInventoryCached = false;
			}
		}
	}

	[HarmonyPatch(typeof(Humanoid), "EquipItem")]
	public static class Humanoid_EquipItem_QuiverInventoryCache
	{
		private static void Postfix(Humanoid __instance)
		{
			if (isEnabled && __instance == Player.m_localPlayer)
			{
				quiverInventoryCached = false;
			}
		}
	}

	public const string GUID = "Azumatt.BowsBeforeHoes";

	public static PluginInfo BBHPlugin;

	public static Assembly assembly;

	public static bool isEnabled;

	private static Func<Player, Inventory> _getQuiverBarInventory;

	private static bool quiverInventoryCached;

	private static int quiverInventoryCachedSecond;

	private static Inventory quiverInventoryFromCache;

	private static Player quiverInventoryPlayer;

	public static Inventory GetQuiverBarInventory(Player player)
	{
		if (!isEnabled || player == null || player != Player.m_localPlayer)
		{
			return null;
		}
		if (!ZNet.instance)
		{
			Inventory inventory = _getQuiverBarInventory?.Invoke(player);
			return (inventory != null && !inventory.m_temoraryInventory) ? inventory : null;
		}
		int num = (int)ZNet.instance.GetTimeSeconds();
		if ((object)quiverInventoryPlayer != player || num < quiverInventoryCachedSecond || (long)num - (long)quiverInventoryCachedSecond >= 5)
		{
			quiverInventoryCached = false;
		}
		if (!quiverInventoryCached)
		{
			quiverInventoryPlayer = player;
			quiverInventoryCachedSecond = num;
			quiverInventoryFromCache = _getQuiverBarInventory?.Invoke(player);
			Inventory inventory2 = quiverInventoryFromCache;
			if (inventory2 != null && inventory2.m_temoraryInventory)
			{
				quiverInventoryFromCache = null;
				return null;
			}
			quiverInventoryCached = true;
		}
		return quiverInventoryFromCache;
	}

	// A new server may choose the opposite rule. Keep the original patch owner and ordering.
	private static readonly List<(MethodInfo target, Patch patch)> suspended = new();

	private static void Suspend(Type type, string method, string source)
	{
		MethodInfo target = AccessTools.Method(type, method);
		var postfix = Harmony.GetPatchInfo(target)?.Postfixes.FirstOrDefault(patch =>
			patch.PatchMethod.DeclaringType?.FullName == source && patch.PatchMethod.Name == "Postfix");
		if (postfix == null) return;
		SlotSettings.instance.harmony.Unpatch(target, postfix.PatchMethod);
		suspended.Add((target, postfix));
	}

	internal static void Restore()
	{
		foreach (var (target, patch) in suspended)
		{
			new Harmony(patch.owner).Patch(target, postfix: new HarmonyMethod(patch.PatchMethod)
			{
				priority = patch.priority, before = patch.before, after = patch.after
			});
		}
		suspended.Clear();
		isEnabled = false;
		quiverInventoryCached = false;
		quiverInventoryFromCache = null;
		quiverInventoryPlayer = null;
	}

	public static void CheckForCompatibility()
	{
		quiverInventoryCached = false;
		quiverInventoryFromCache = null;
		quiverInventoryPlayer = null;
		if (!SlotSettings.bbhArrowsFindingAndCounting.Value)
		{
			Restore();
			return;
		}
		if (isEnabled = Chainloader.PluginInfos.TryGetValue(GUID, out BBHPlugin))
		{
			if ((object)assembly == null)
			{
				assembly = Assembly.GetAssembly(BBHPlugin.Instance.GetType());
			}
			MethodInfo methodInfo = AccessTools.Method(assembly.GetType("BowsBeforeHoes.Extensions.PlayerExtensions"), "GetQuiverBarInventory", new Type[1] { typeof(Player) });
			if (methodInfo != null)
			{
				_getQuiverBarInventory = (Func<Player, Inventory>)Delegate.CreateDelegate(typeof(Func<Player, Inventory>), methodInfo);
				Suspend(typeof(Inventory), "GetAmmoItem", "BowsBeforeHoes.QuiverDisplay.InventoryGetAmmoItemPatch");
				Suspend(typeof(Attack), "HaveAmmo", "BowsBeforeHoes.QuiverFunctionality.AttackHaveAmmoPatch");
			}
			else
			{
				SlotSettings.LogInfo("BowsBeforeHoes mod is loaded but BowsBeforeHoes.Extensions.PlayerExtensions:GetQuiverBarInventory is not found");
				isEnabled = false;
			}
		}
	}
}
