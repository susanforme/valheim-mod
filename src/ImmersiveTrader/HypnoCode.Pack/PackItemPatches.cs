using System;
using System.Collections.Generic;
using HarmonyLib;
using HypnoCode.Dungeons;

namespace HypnoCode.Pack;

internal static class PackItemPatches
{
	[HarmonyPatch(typeof(Humanoid), "UseItem")]
	internal static class Use
	{
		private static bool Prefix(Humanoid __instance, Inventory inventory, ItemDrop.ItemData item)
		{
			Player player = __instance as Player;
			if (player == null || player != Player.m_localPlayer || PackKind.Of(item) == null || ZNet.instance == null)
			{
				return true;
			}
			Inventory inventory2 = player.GetInventory();
			if ((inventory != null && inventory != inventory2) || !inventory2.ContainsItem(item))
			{
				return true;
			}
			PackSummon.Use(player, item);
			return false;
		}
	}

	[HarmonyPatch(typeof(ItemDrop.ItemData), "GetTooltip", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(int),
		typeof(bool),
		typeof(float),
		typeof(int),
		typeof(bool)
	})]
	internal static class LifeTip
	{
		private static void Postfix(ItemDrop.ItemData item, ref string __result)
		{
			if (item != null && PackKind.Of(item) != null && !(ZNet.instance == null))
			{
				__result = __result + "\n" + PackBeast.LifeText(PackItem.LifeNow(item));
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnSelectedItem")]
	internal static class Select
	{
		private static readonly AccessTools.FieldRef<InventoryGui, ItemDrop.ItemData> Dragged = AccessTools.FieldRefAccess<InventoryGui, ItemDrop.ItemData>("m_dragItem");

		private static bool Prefix(InventoryGui __instance, ItemDrop.ItemData item)
		{
			if (!PackItem.Locked(item) && !PackItem.Locked(Dragged(__instance)))
			{
				return true;
			}
			Say("$td_juki_locked");
			return false;
		}
	}

	[HarmonyPatch(typeof(InventoryGrid), "DropItem")]
	internal static class GridDrop
	{
		private static bool Prefix(InventoryGrid __instance, ItemDrop.ItemData item, Vector2i pos, ref bool __result)
		{
			Inventory inventory = __instance.GetInventory();
			if (!PackItem.Locked(item) && (inventory == null || !PackItem.Locked(inventory.GetItemAt(pos.x, pos.y))))
			{
				return true;
			}
			Say("$td_juki_locked");
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Humanoid), "DropItem")]
	internal static class Drop
	{
		private static bool Prefix(ItemDrop.ItemData item, ref bool __result)
		{
			if (!PackItem.Locked(item))
			{
				return true;
			}
			Say("$td_juki_locked");
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Inventory), "MoveItemToThis", new Type[]
	{
		typeof(Inventory),
		typeof(ItemDrop.ItemData)
	})]
	internal static class Move
	{
		private static bool Prefix(ItemDrop.ItemData item)
		{
			if (!PackItem.Locked(item))
			{
				return true;
			}
			Say("$td_juki_locked");
			return false;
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
	internal static class MoveAmount
	{
		private static bool Prefix(ItemDrop.ItemData item, ref bool __result)
		{
			if (!PackItem.Locked(item))
			{
				return true;
			}
			Say("$td_juki_locked");
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Inventory), "AddItem", new Type[] { typeof(ItemDrop.ItemData) })]
	internal static class IntoOther
	{
		private static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
		{
			if (!Elsewhere(__instance, item))
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Inventory), "AddItem", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(Vector2i)
	})]
	internal static class IntoOtherAt
	{
		private static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
		{
			if (!Elsewhere(__instance, item))
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Inventory), "AddItem", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(int),
		typeof(int),
		typeof(int),
		typeof(bool)
	})]
	internal static class IntoOtherAmount
	{
		private static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
		{
			if (!Elsewhere(__instance, item))
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Inventory), "MoveInventoryToGrave")]
	internal static class Grave
	{
		private static void Prefix(Inventory original, out List<ItemDrop.ItemData> __state)
		{
			Keep(original, out __state);
		}

		private static void Postfix(Inventory original, List<ItemDrop.ItemData> __state)
		{
			Give(original, __state);
		}
	}

	[HarmonyPatch(typeof(Inventory), "RemoveUnequipped")]
	internal static class Unequipped
	{
		private static void Prefix(Inventory __instance, out List<ItemDrop.ItemData> __state)
		{
			Keep(__instance, out __state);
		}

		private static void Postfix(Inventory __instance, List<ItemDrop.ItemData> __state)
		{
			Give(__instance, __state);
		}
	}

	[HarmonyPatch(typeof(Game), "Shutdown")]
	internal static class Leaving
	{
		private static void Prefix(Game __instance, bool saveWorld)
		{
			if (!saveWorld || __instance.IsShuttingDown())
			{
				return;
			}
			try
			{
				PackManager.StoreAtLogout(Player.m_localPlayer);
			}
			catch (Exception ex)
			{
				Host.Log.LogError("[juki] storing at logout: " + ex);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "OnDeath")]
	internal static class Died
	{
		private static void Prefix(Player __instance)
		{
			if (__instance == Player.m_localPlayer)
			{
				PackSummon.Cancel();
			}
		}

		private static void Postfix(Player __instance)
		{
			if (!(__instance != Player.m_localPlayer))
			{
				ItemDrop.ItemData itemData = PackItem.Active(__instance);
				if (itemData != null)
				{
					PackNet.Ask(PackItem.Out(itemData), "grave");
				}
			}
		}
	}

	private const string Stays = "$td_juki_locked";

	internal static Type[] Types => new Type[14]
	{
		typeof(Use),
		typeof(LifeTip),
		typeof(Select),
		typeof(GridDrop),
		typeof(Drop),
		typeof(Move),
		typeof(MoveAmount),
		typeof(IntoOther),
		typeof(IntoOtherAt),
		typeof(IntoOtherAmount),
		typeof(Grave),
		typeof(Unequipped),
		typeof(Died),
		typeof(Leaving)
	};

	private static void Say(string text)
	{
		if (Player.m_localPlayer != null)
		{
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, text);
		}
	}

	private static bool Elsewhere(Inventory into, ItemDrop.ItemData item)
	{
		if (PackStore.Loading == 0 && Player.m_localPlayer != null && into != Player.m_localPlayer.GetInventory() && PackItem.Locked(item))
		{
			return Player.m_localPlayer.GetInventory().ContainsItem(item);
		}
		return false;
	}

	private static void Keep(Inventory inventory, out List<ItemDrop.ItemData> kept)
	{
		kept = new List<ItemDrop.ItemData>();
		List<ItemDrop.ItemData> allItems = inventory.GetAllItems();
		for (int num = allItems.Count - 1; num >= 0; num--)
		{
			if (PackItem.Locked(allItems[num]))
			{
				kept.Add(allItems[num]);
				allItems.RemoveAt(num);
			}
		}
	}

	private static void Give(Inventory inventory, List<ItemDrop.ItemData> kept)
	{
		if (kept != null && kept.Count != 0)
		{
			inventory.GetAllItems().AddRange(kept);
			AccessTools.Method(typeof(Inventory), "Changed").Invoke(inventory, new object[2] { false, false });
		}
	}
}
