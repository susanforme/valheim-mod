using System;
using System.Collections.Generic;
using System.Linq;
using EpicLoot.Config;
using EpicLoot.GatedItemType;
using EpicLoot.ShardStones;
using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.Crafting;

public static class TransferMagicalEffects
{
	[HarmonyPatch(typeof(InventoryGui), "DoCrafting")]
	private static class InventoryGuiDoCraftingPatch
	{
		[UsedImplicitly]
		private static void Prefix()
		{
			IsDoCraft = true;
		}

		[UsedImplicitly]
		private static void Postfix()
		{
			TransferMagicToCraftedItem();
		}

		[UsedImplicitly]
		private static Exception Finalizer(Exception __exception)
		{
			IsDoCraft = false;
			CraftedItem = null;
			ConsumedMagicItems.Clear();
			return __exception;
		}
	}

	[HarmonyPatch(typeof(Inventory), "AddItem", new Type[]
	{
		typeof(string),
		typeof(int),
		typeof(int),
		typeof(int),
		typeof(long),
		typeof(string),
		typeof(Vector2i),
		typeof(bool),
		typeof(bool),
		typeof(bool)
	})]
	private static class InventoryAddItemPatch
	{
		[UsedImplicitly]
		private static void Postfix(Inventory __instance, ref ItemDrop.ItemData __result)
		{
			if (IsDoCraft)
			{
				CraftedItem = __result;
			}
		}
	}

	private sealed class RemovalState
	{
		public Player Wearer;

		public List<ItemDrop.ItemData> Order;

		public readonly List<(ItemDrop.ItemData Item, int Stack)> Watched = new List<(ItemDrop.ItemData, int)>();
	}

	[HarmonyPatch(typeof(Inventory), "RemoveItem", new Type[]
	{
		typeof(string),
		typeof(int),
		typeof(int),
		typeof(bool)
	})]
	private static class InventoryRemoveItemPatch
	{
		[UsedImplicitly]
		private static void Prefix(Inventory __instance, string name, out RemovalState __state)
		{
			__state = null;
			if (!IsDoCraft || __instance == null)
			{
				return;
			}
			__state = new RemovalState();
			List<ItemDrop.ItemData> inventory = __instance.m_inventory;
			Player player = Player.m_localPlayer;
			if (player != null && player.GetInventory() == __instance)
			{
				__state.Wearer = player;
				if (inventory.Any((ItemDrop.ItemData item) => item.m_shared.m_name == name && IsWorn(player, item)))
				{
					__state.Order = new List<ItemDrop.ItemData>(inventory);
					inventory.Clear();
					inventory.AddRange(__state.Order.Where((ItemDrop.ItemData item) => !IsWorn(player, item)));
					inventory.AddRange(__state.Order.Where((ItemDrop.ItemData item) => IsWorn(player, item)));
				}
			}
			foreach (ItemDrop.ItemData item in inventory)
			{
				if (item.IsMagic() || (__state.Wearer != null && IsWorn(__state.Wearer, item)))
				{
					__state.Watched.Add((item, item.m_stack));
				}
			}
		}

		[UsedImplicitly]
		private static void Postfix(Inventory __instance, RemovalState __state)
		{
			if (__state == null)
			{
				return;
			}
			List<ItemDrop.ItemData> inventory = __instance.m_inventory;
			if (__state.Order != null)
			{
				HashSet<ItemDrop.ItemData> before = new HashSet<ItemDrop.ItemData>(__state.Order);
				HashSet<ItemDrop.ItemData> hashSet = new HashSet<ItemDrop.ItemData>(inventory);
				List<ItemDrop.ItemData> collection = __state.Order.Where(hashSet.Contains).Concat(inventory.Where((ItemDrop.ItemData item3) => !before.Contains(item3))).ToList();
				inventory.Clear();
				inventory.AddRange(collection);
			}
			foreach (var item3 in __state.Watched)
			{
				ItemDrop.ItemData item = item3.Item;
				int item2 = item3.Stack;
				bool flag = !inventory.Contains(item);
				if (flag || item.m_stack < item2)
				{
					if (item.IsMagic() && !ConsumedMagicItems.Contains(item))
					{
						ConsumedMagicItems.Add(item);
					}
					if (flag && __state.Wearer != null && IsWorn(__state.Wearer, item))
					{
						__state.Wearer.UnequipItem(item);
					}
				}
			}
		}

		private static bool IsWorn(Humanoid wearer, ItemDrop.ItemData item)
		{
			if (!wearer.IsItemEquiped(item) && item != wearer.m_hiddenLeftItem)
			{
				return item == wearer.m_hiddenRightItem;
			}
			return true;
		}
	}

	private static bool IsDoCraft;

	private static ItemDrop.ItemData CraftedItem = null;

	private static readonly List<ItemDrop.ItemData> ConsumedMagicItems = new List<ItemDrop.ItemData>();

	private static void TransferMagicToCraftedItem()
	{
		if (!IsDoCraft || !ELConfig.TransferMagicItemToCrafts.Value || CraftedItem == null || ConsumedMagicItems.Count == 0 || CraftedItem.GetMagicItem() != null)
		{
			return;
		}
		List<MagicItem> list = (from x in ConsumedMagicItems
			select x.GetMagicItem() into m
			where m != null
			orderby m.Rarity descending
			select m).ToList();
		if (list.Count == 0)
		{
			return;
		}
		MagicItem newMagicItem = new MagicItem
		{
			Rarity = list[0].Rarity
		};
		foreach (MagicItem item in list)
		{
			foreach (MagicItemEffect effect in item.Effects)
			{
				if (MagicItemEffectDefinitions.TryGet(effect.EffectType, out var effectDef) && effectDef.Requirements.CheckRequirements(CraftedItem, newMagicItem, effect.EffectType, checklootroll: false))
				{
					newMagicItem.Effects.Add(new MagicItemEffect(effect.EffectType, effect.EffectValue));
				}
			}
		}
		MagicItem magicItem = (from m in list
			orderby m.SocketCount descending, m.Rarity descending
			select m).FirstOrDefault();
		if (magicItem != null && magicItem.SocketCount > 0 && GatedItemTypeHelper.IsSocketable(CraftedItem))
		{
			newMagicItem.SocketCount = magicItem.SocketCount;
			foreach (SocketedEffect socket in magicItem.Sockets)
			{
				if (socket != null)
				{
					SocketedEffect socketedEffect = new SocketedEffect(null, socket.SourcePrefab, socket.SourceRarity)
					{
						ShardType = socket.ShardType
					};
					if (socket.ShardType == ShardType.None && socket.Effect != null)
					{
						socketedEffect.Effect = new MagicItemEffect(socket.Effect.EffectType, socket.Effect.EffectValue);
					}
					newMagicItem.Sockets.Add(socketedEffect);
				}
			}
			ShardSocketManager.RecomputeSocketValues(CraftedItem, newMagicItem);
			DropInvalidRuneEffects(CraftedItem, newMagicItem);
		}
		if (newMagicItem.Effects.Count != 0 || newMagicItem.SocketCount != 0)
		{
			newMagicItem.DisplayName = MagicItemNames.GetNameForItem(CraftedItem, newMagicItem);
			API.WithChangeReason("Transfer", () =>
			{
				CraftedItem.SaveMagicItem(newMagicItem);
			});
		}
	}

	private static void DropInvalidRuneEffects(ItemDrop.ItemData item, MagicItem magicItem)
	{
		bool flag;
		do
		{
			flag = false;
			for (int i = 0; i < magicItem.Sockets.Count; i++)
			{
				SocketedEffect socketedEffect = magicItem.Sockets[i];
				if (socketedEffect.ShardType != ShardType.None || socketedEffect.Effect == null)
				{
					continue;
				}
				List<string> list = new List<string>();
				for (int j = 0; j < magicItem.Sockets.Count; j++)
				{
					if (j != i && magicItem.Sockets[j].Effect != null)
					{
						list.Add(magicItem.Sockets[j].Effect.EffectType);
					}
				}
				if (!MagicItemEffectDefinitions.TryGet(socketedEffect.Effect.EffectType, out var effectDef) || !effectDef.Requirements.CheckRequirements(item, magicItem, out var _, out var _, socketedEffect.Effect.EffectType, checklootroll: false, checkaugmentroll: false, checkruneroll: false, checkItemTypeGating: true, list))
				{
					socketedEffect.Effect = null;
					flag = true;
				}
			}
		}
		while (flag);
	}
}
