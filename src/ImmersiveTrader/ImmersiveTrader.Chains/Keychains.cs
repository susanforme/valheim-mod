using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using ImmersiveTrader.Quests;

namespace ImmersiveTrader.Chains;

internal static class Keychains
{
	[HarmonyPatch(typeof(Player), "GetAvailableRecipes")]
	internal static class MadeOncePatch
	{
		[HarmonyPriority(0)]
		private static void Postfix(Player __instance, ref List<Recipe> available)
		{
			if (!(__instance != Player.m_localPlayer) && available != null)
			{
				available.RemoveAll((Recipe r) => TrophyChains.IsRecipe(r) && Owns(__instance, r.m_item.gameObject.name));
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "DoCrafting")]
	internal static class MadePatch
	{
		private static void Postfix(InventoryGui __instance, Player player)
		{
			if (!(player == null) && player.GetInventory().GetAllItems().Any(Is))
			{
				Sweep(player);
				AccessTools.Method(typeof(InventoryGui), "UpdateCraftingPanel").Invoke(__instance, new object[1] { false });
			}
		}
	}

	[HarmonyPatch(typeof(Inventory), "MoveItemToThis", new Type[]
	{
		typeof(Inventory),
		typeof(ItemDrop.ItemData),
		typeof(int),
		typeof(int),
		typeof(int)
	})]
	internal static class MoveAtPatch
	{
		private static bool Prefix(Inventory __instance, Inventory fromInventory, ItemDrop.ItemData item, ref bool __result)
		{
			if (!Refused(__instance, fromInventory, item))
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Inventory), "MoveItemToThis", new Type[]
	{
		typeof(Inventory),
		typeof(ItemDrop.ItemData)
	})]
	internal static class MovePatch
	{
		private static bool Prefix(Inventory __instance, Inventory fromInventory, ItemDrop.ItemData item)
		{
			return !Refused(__instance, fromInventory, item);
		}
	}

	[HarmonyPatch(typeof(InventoryGrid), "DropItem")]
	internal static class DropPatch
	{
		private static bool Prefix(InventoryGrid __instance, Inventory fromInventory, ItemDrop.ItemData item, Vector2i pos, ref bool __result)
		{
			Inventory inventory = __instance.GetInventory();
			if (inventory == null || item == null)
			{
				return true;
			}
			ItemDrop.ItemData itemAt = inventory.GetItemAt(pos.x, pos.y);
			if (!Refused(inventory, fromInventory, item) && (itemAt == null || itemAt == item || !Refused(fromInventory, inventory, itemAt)))
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Humanoid), "DropItem", new Type[]
	{
		typeof(Inventory),
		typeof(ItemDrop.ItemData),
		typeof(int)
	})]
	internal static class ThrowPatch
	{
		private static bool Prefix(Inventory inventory, ref bool __result)
		{
			if (!IsOurs(inventory))
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	internal const int Places = 1;

	internal const int ListWidth = 6;

	private const int PlacesBefore = 2;

	private const string Key = "it.keychains.";

	private const string ListKey = "it.keychains.list.";

	private static Player? owner;

	private static string world = string.Empty;

	private static Inventory? slots;

	private static Inventory? list;

	private static bool kept;

	private static readonly ConditionalWeakTable<Inventory, object> Ours = new ConditionalWeakTable<Inventory, object>();

	internal static int ListHeight => (TrophyChains.All.Length + 6 - 1) / 6;

	internal static bool Is(ItemDrop.ItemData? item)
	{
		if (item != null && item.m_dropPrefab != null)
		{
			return item.m_dropPrefab.name.StartsWith("IT_TrophyChain_", StringComparison.Ordinal);
		}
		return false;
	}

	internal static bool IsOurs(Inventory? inventory)
	{
		object value;
		if (inventory != null)
		{
			return Ours.TryGetValue(inventory, out value);
		}
		return false;
	}

	internal static Inventory? Of(Player player)
	{
		if (!Read(player))
		{
			return null;
		}
		return slots;
	}

	internal static Inventory? Available(Player player)
	{
		if (!Read(player))
		{
			return null;
		}
		return list;
	}

	private static bool Read(Player player)
	{
		if (player == null || player != Player.m_localPlayer || ZNet.instance == null || ObjectDB.instance == null)
		{
			return false;
		}
		string tag = QuestProgress.Tag;
		if (player == owner && tag == world && slots != null && list != null)
		{
			return !kept;
		}
		owner = player;
		world = tag;
		kept = false;
		Inventory stored = Load(player, "it.keychains." + tag, "IT_KeychainsStored", 2, 1);
		slots = new Inventory("IT_Keychains", null, 1, 1);
		Ours.Add(slots, slots);
		list = Load(player, "it.keychains.list." + tag, "IT_KeychainList", 6, ListHeight);
		if (kept)
		{
			return false;
		}
		Keep(player, "it.keychains." + tag, slots);
		Keep(player, "it.keychains.list." + tag, list);
		Share(player, stored, slots, list);
		Adopt(player, slots);
		return true;
	}

	private static void Share(Player player, Inventory stored, Inventory place, Inventory rest)
	{
		foreach (ItemDrop.ItemData item in (from i in stored.GetAllItems()
			orderby i.m_gridPos.x
			select i).ToList())
		{
			if (place.GetItemAt(0, 0) == null && place.AddItem(item.Clone(), new Vector2i(0, 0)))
			{
				continue;
			}
			bool flag = false;
			for (int num = 0; num < rest.GetHeight(); num++)
			{
				if (flag)
				{
					break;
				}
				for (int num2 = 0; num2 < rest.GetWidth(); num2++)
				{
					if (flag)
					{
						break;
					}
					if (rest.GetItemAt(num2, num) == null)
					{
						flag = rest.AddItem(item.Clone(), new Vector2i(num2, num));
					}
				}
			}
			if (!flag)
			{
				player.GetInventory().AddItem(item.Clone());
			}
		}
	}

	private static Inventory Load(Player player, string key, string name, int width, int height)
	{
		Inventory inventory = new Inventory(name, null, width, height);
		Ours.Add(inventory, inventory);
		if (!player.m_customData.TryGetValue(key, out var value) || value.Length == 0)
		{
			return inventory;
		}
		try
		{
			int num = value.IndexOf('|');
			int num2 = int.Parse(value.Substring(0, num));
			inventory.Load(new ZPackage(value.Substring(num + 1)));
			if (inventory.NrOfItems() != num2)
			{
				throw new InvalidOperationException(num2 + " stored, " + inventory.NrOfItems() + " read");
			}
		}
		catch (Exception ex)
		{
			kept = true;
			Plugin.Log.LogError("Keychains: the stored chains could not be read, they are left as they are: " + ex.Message);
		}
		return inventory;
	}

	private static void Keep(Player player, string key, Inventory inventory)
	{
		inventory.m_onChanged = (Action)Delegate.Combine(inventory.m_onChanged, (Action)(() =>
		{
			if (!(player == null) && !kept)
			{
				ZPackage zPackage = new ZPackage();
				inventory.Save(zPackage);
				player.m_customData[key] = inventory.NrOfItems() + "|" + zPackage.GetBase64();
			}
		}));
	}

	private static void Adopt(Player player, Inventory into)
	{
		foreach (ItemDrop.ItemData item in (from i in player.GetInventory().GetAllItems()
			where i.m_equipped && Is(i)
			select i).ToList())
		{
			item.m_equipped = false;
			for (int num = 0; num < 1; num++)
			{
				if (into.GetItemAt(num, 0) == null)
				{
					into.MoveItemToThis(player.GetInventory(), item, item.m_stack, num, 0);
					break;
				}
			}
		}
	}

	internal static void Sweep(Player player)
	{
		Inventory inventory = Available(player);
		if (inventory == null || player.IsDead())
		{
			return;
		}
		foreach (ItemDrop.ItemData item in player.GetInventory().GetAllItems().Where(Is)
			.ToList())
		{
			item.m_equipped = false;
			bool flag = false;
			for (int i = 0; i < inventory.GetHeight(); i++)
			{
				if (flag)
				{
					break;
				}
				for (int j = 0; j < inventory.GetWidth(); j++)
				{
					if (flag)
					{
						break;
					}
					if (inventory.GetItemAt(j, i) == null)
					{
						flag = inventory.MoveItemToThis(player.GetInventory(), item, item.m_stack, j, i);
					}
				}
			}
		}
	}

	internal static bool Owns(Player player, string prefab)
	{
		if (!Has(Of(player)) && !Has(Available(player)))
		{
			if (player != null)
			{
				return Has(player.GetInventory());
			}
			return false;
		}
		return true;
		bool Has(Inventory? inventory)
		{
			return inventory?.GetAllItems().Any((ItemDrop.ItemData i) => i.m_dropPrefab != null && i.m_dropPrefab.name == prefab) ?? false;
		}
	}

	internal static string[] Worn(Player player)
	{
		string[] array = Enumerable.Repeat(string.Empty, 1).ToArray();
		Inventory inventory = Of(player);
		if (inventory == null)
		{
			return array;
		}
		foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
		{
			if (Is(allItem) && allItem.m_gridPos.x >= 0 && allItem.m_gridPos.x < 1)
			{
				array[allItem.m_gridPos.x] = allItem.m_dropPrefab.name;
			}
		}
		return array;
	}

	private static bool Refused(Inventory into, Inventory from, ItemDrop.ItemData item)
	{
		if (!IsOurs(into))
		{
			return IsOurs(from);
		}
		return !Is(item);
	}
}
