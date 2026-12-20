using EpicLoot.Config;
using EpicLoot.Crafting;
using EpicLoot.GatedItemType;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.ShardStones;

public static class ShardSlotChisel
{
	[HarmonyPatch(typeof(InventoryGui), "OnSelectedItem")]
	public static class InventoryGui_OnSelectedItem_Patch
	{
		[UsedImplicitly]
		private static bool Prefix(InventoryGui __instance, InventoryGrid grid, Vector2i pos)
		{
			if (InventoryPromptHost.IsOpen)
			{
				return false;
			}
			if (__instance.m_dragGo == null || grid == null)
			{
				return true;
			}
			ItemDrop.ItemData dragItem = __instance.m_dragItem;
			if (dragItem == null || !dragItem.IsShardSlotChisel())
			{
				return true;
			}
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer == null)
			{
				return true;
			}
			Inventory inventory = localPlayer.GetInventory();
			if (grid.GetInventory() != inventory || __instance.m_dragInventory != inventory)
			{
				return true;
			}
			ItemDrop.ItemData itemAt = inventory.GetItemAt(pos.x, pos.y);
			if (itemAt == null || itemAt == dragItem)
			{
				return true;
			}
			if (!EpicLoot.CanBeMagicItem(itemAt))
			{
				return true;
			}
			__instance.SetupDragItem((ItemDrop.ItemData)null, (Inventory)null, 1);
			if (!CanApply(dragItem, itemAt, out var slotsGranted, out var reason))
			{
				ShardUI.ShowSocketMessage(reason);
				return false;
			}
			OpenPrompt(__instance, inventory, dragItem, itemAt, slotsGranted);
			return false;
		}
	}

	public const string LegendaryPrefab = "ShardSlotChiselLegendary";

	public const string MythicPrefab = "ShardSlotChiselMythic";

	public const string AncientPrefab = "ShardSlotChiselAncient";

	private static int SlotsAddedBy(ItemRarity chiselRarity)
	{
		return chiselRarity switch
		{
			ItemRarity.Ancient => ELConfig.AncientGiftSlotsAdded.Value,
			ItemRarity.Mythic => ELConfig.MythicGiftSlotsAdded.Value,
			_ => ELConfig.LegendaryGiftSlotsAdded.Value,
		};
	}

	private static float SuccessChanceFor(ItemRarity chiselRarity)
	{
		return chiselRarity switch
		{
			ItemRarity.Ancient => ELConfig.AncientGiftSuccessChance.Value,
			ItemRarity.Mythic => ELConfig.MythicGiftSuccessChance.Value,
			_ => ELConfig.LegendaryGiftSuccessChance.Value,
		};
	}

	public static bool CanApply(ItemDrop.ItemData chisel, ItemDrop.ItemData target, out int slotsGranted, out string reason)
	{
		slotsGranted = 0;
		reason = null;
		if (chisel == null || target == null)
		{
			reason = "$mod_epicloot_slotchisel_notmagic";
			return false;
		}
		if (!GatedItemTypeHelper.IsSocketable(target))
		{
			reason = "$mod_epicloot_socket_unavailable";
			return false;
		}
		if (!EpicLoot.CanBeMagicItem(target) || !target.IsMagic(out var magicItem))
		{
			reason = "$mod_epicloot_slotchisel_notmagic";
			return false;
		}
		ItemRarity shardSlotChiselRarity = chisel.GetShardSlotChiselRarity();
		if (shardSlotChiselRarity < magicItem.Rarity)
		{
			reason = "$mod_epicloot_slotchisel_raritytoolow";
			return false;
		}
		if (!ELConfig.AllowGiftOnItemsWithSlots.Value && magicItem.SocketCount > 0)
		{
			reason = "$mod_epicloot_slotchisel_hasslots";
			return false;
		}
		int maxSocketCountForRarity = LootRoller.GetMaxSocketCountForRarity(magicItem.Rarity);
		slotsGranted = Mathf.Min(SlotsAddedBy(shardSlotChiselRarity), maxSocketCountForRarity - magicItem.SocketCount);
		if (slotsGranted <= 0)
		{
			slotsGranted = 0;
			reason = "$mod_epicloot_slotchisel_atmax";
			return false;
		}
		return true;
	}

	private static void OpenPrompt(InventoryGui invGui, Inventory sourceInv, ItemDrop.ItemData chisel, ItemDrop.ItemData target, int slotsGranted)
	{
		MagicItem magicItem = target.GetMagicItem();
		string body = string.Format(Localization.instance.Localize("$mod_epicloot_slotchisel_confirm_body"), Localization.instance.Localize(target.m_shared.m_name), magicItem.SocketCount, magicItem.SocketCount + slotsGranted, SuccessChanceFor(chisel.GetShardSlotChiselRarity()).ToString("0.##"));
		if (!InventoryPromptHost.Open(ShardSlotChiselPrompt.Create(invGui.transform, Localization.instance.Localize("$mod_epicloot_slotchisel_confirm_title"), body), () =>
		{
			Apply(invGui, sourceInv, chisel, target);
		}))
		{
			ShardUI.ShowSocketMessage("$mod_epicloot_socket_unavailable");
		}
	}

	private static void Apply(InventoryGui invGui, Inventory sourceInv, ItemDrop.ItemData chisel, ItemDrop.ItemData target)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || invGui == null || sourceInv == null || chisel == null || target == null)
		{
			return;
		}
		if (!sourceInv.ContainsItem(chisel) || !localPlayer.GetInventory().ContainsItem(target))
		{
			ShardUI.ShowSocketMessage("$mod_epicloot_socket_unavailable");
			return;
		}
		if (!CanApply(chisel, target, out var slotsGranted, out var reason))
		{
			ShardUI.ShowSocketMessage(reason);
			return;
		}
		ItemRarity shardSlotChiselRarity = chisel.GetShardSlotChiselRarity();
		if (ShardUI.IsOpenFor(target))
		{
			ShardUI.Close();
		}
		sourceInv.RemoveItem(chisel, 1);
		invGui.m_moveItemEffects.Create(invGui.transform.position, Quaternion.identity);
		if (Random.Range(0f, 100f) >= SuccessChanceFor(shardSlotChiselRarity))
		{
			ShardUI.ShowSocketMessage("$mod_epicloot_slotchisel_failed");
			return;
		}
		MagicItem magicItem = target.GetMagicItem();
		magicItem.SocketCount += slotsGranted;
		API.WithChangeReason("AddSocket", () =>
		{
			target.SaveMagicItem(magicItem);
		});
		localPlayer.Message(MessageHud.MessageType.Center, string.Format(Localization.instance.Localize("$mod_epicloot_slotchisel_success"), Localization.instance.Localize(target.m_shared.m_name), slotsGranted));
	}
}
