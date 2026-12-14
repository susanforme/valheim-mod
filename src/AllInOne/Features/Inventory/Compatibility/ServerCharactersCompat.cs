using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using System.Collections.Generic;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

internal static class ServerCharactersCompat
{
	private sealed class ItemSlotMetadata
	{
		internal ItemDrop.ItemData Item;

		internal bool HadPlayerId;

		internal string PlayerId;

		internal bool HadSlotId;

		internal string SlotId;
	}

	private sealed class SaveState
	{
		internal readonly List<ItemSlotMetadata> Items = new List<ItemSlotMetadata>();
	}

	[HarmonyPatch(typeof(Inventory), "Save")]
	private static class Inventory_Save_PersistSlotProvenance
	{
		[HarmonyPriority(800)]
		private static void Prefix(Inventory __instance, out SaveState __state)
		{
			__state = null;
			if (__instance == null || __instance.m_temoraryInventory || __instance != Slots.PlayerInventory || !Game.instance || (!SlotSettings.HasServerCharactersActive && !ServerManagerCompat.IsManagedProfile))
			{
				return;
			}
			PlayerProfile playerProfile = Game.instance.GetPlayerProfile();
			if (playerProfile == null)
			{
				return;
			}
			SaveState saveState = (__state = new SaveState());
			HashSet<ItemDrop.ItemData> hashSet = new HashSet<ItemDrop.ItemData>();
			string value = playerProfile.GetPlayerID().ToString();
			foreach (ItemDrop.ItemData item in __instance.m_inventory)
			{
				if (item?.m_customData != null && hashSet.Add(item))
				{
					Slots.Slot slotInGrid = Slots.GetSlotInGrid(item.m_gridPos);
					if (slotInGrid != null && !slotInGrid.IsEmptySlot)
					{
						string value2;
						bool hadPlayerId = item.m_customData.TryGetValue(AllInOne.SaveKeys.ExtraSlotsEquippedBy, out value2);
						string value3;
						bool hadSlotId = item.m_customData.TryGetValue(AllInOne.SaveKeys.ExtraSlotsEquippedSlot, out value3);
						saveState.Items.Add(new ItemSlotMetadata
						{
							Item = item,
							HadPlayerId = hadPlayerId,
							PlayerId = value2,
							HadSlotId = hadSlotId,
							SlotId = value3
						});
						item.m_customData[AllInOne.SaveKeys.ExtraSlotsEquippedBy] = value;
						item.m_customData[AllInOne.SaveKeys.ExtraSlotsEquippedSlot] = slotInGrid.ID;
					}
				}
			}
		}

		[HarmonyFinalizer]
		[HarmonyPriority(0)]
		private static void Finalizer(SaveState __state)
		{
			if (__state == null)
			{
				return;
			}
			foreach (ItemSlotMetadata item in __state.Items)
			{
				if (item.Item?.m_customData != null)
				{
					if (item.HadPlayerId)
					{
						item.Item.m_customData[AllInOne.SaveKeys.ExtraSlotsEquippedBy] = item.PlayerId;
					}
					else
					{
						item.Item.m_customData.Remove(AllInOne.SaveKeys.ExtraSlotsEquippedBy);
					}
					if (item.HadSlotId)
					{
						item.Item.m_customData[AllInOne.SaveKeys.ExtraSlotsEquippedSlot] = item.SlotId;
					}
					else
					{
						item.Item.m_customData.Remove(AllInOne.SaveKeys.ExtraSlotsEquippedSlot);
					}
				}
			}
		}
	}

	internal const string GUID = "org.bepinex.plugins.servercharacters";
}
