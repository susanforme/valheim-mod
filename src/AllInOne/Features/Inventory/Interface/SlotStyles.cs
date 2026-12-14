// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using UnityEngine;

namespace AllInOne;

internal static class SlotStyles
{
	private static readonly Color[] QualityTint = new Color[5]
	{
		Color.white,
		new Color(0.45f, 0.95f, 0.45f),
		new Color(0.4f, 0.7f, 1f),
		new Color(0.8f, 0.5f, 1f),
		new Color(1f, 0.65f, 0.2f)
	};

	internal static bool Quality
	{
		get
		{
			if (AllInOnePlugin.QualityColors != null)
			{
				return AllInOnePlugin.QualityColors.Value;
			}
			return false;
		}
	}

	internal static bool Durability
	{
		get
		{
			if (AllInOnePlugin.DurabilityColors != null)
			{
				return AllInOnePlugin.DurabilityColors.Value;
			}
			return false;
		}
	}

	internal static bool Ammo
	{
		get
		{
			if (AllInOnePlugin.HotbarAmmoCount != null)
			{
				return AllInOnePlugin.HotbarAmmoCount.Value;
			}
			return false;
		}
	}

	internal static Color QualityColor(int q)
	{
		int num = Mathf.Clamp(q, 1, QualityTint.Length) - 1;
		return QualityTint[num];
	}

	internal static Color DurabilityColor(float pct)
	{
		if (pct > 0.5f)
		{
			return Color.Lerp(new Color(1f, 0.85f, 0.2f), new Color(0.35f, 0.9f, 0.35f), (pct - 0.5f) * 2f);
		}
		return Color.Lerp(new Color(0.95f, 0.25f, 0.2f), new Color(1f, 0.85f, 0.2f), pct * 2f);
	}

	internal static int AmmoCount(Inventory inv, ItemDrop.ItemData weapon)
	{
		if (inv == null || weapon == null || string.IsNullOrEmpty(weapon.m_shared.m_ammoType))
		{
			return -1;
		}
		ItemDrop.ItemData.ItemType itemType = weapon.m_shared.m_itemType;
		if (itemType == ItemDrop.ItemData.ItemType.Ammo || itemType == ItemDrop.ItemData.ItemType.AmmoNonEquipable)
		{
			return -1;
		}
		int num = 0;
		foreach (ItemDrop.ItemData allItem in inv.GetAllItems())
		{
			ItemDrop.ItemData.ItemType itemType2 = allItem.m_shared.m_itemType;
			if ((itemType2 == ItemDrop.ItemData.ItemType.Ammo || itemType2 == ItemDrop.ItemData.ItemType.AmmoNonEquipable) && allItem.m_shared.m_ammoType == weapon.m_shared.m_ammoType)
			{
				num += allItem.m_stack;
			}
		}
		return num;
	}

	internal static void ApplyGrid(InventoryGrid grid)
	{
		bool quality = Quality, durability = Durability;
		if (!quality && !durability) return;
		Inventory inventory = grid.m_inventory;
		var list = grid.m_elements;
		int width = inventory.GetWidth();
		foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
		{
			int num = allItem.m_gridPos.y * width + allItem.m_gridPos.x;
			if (num < 0 || num >= list.Count)
			{
				continue;
			}
			InventoryElement inventoryElement = list[num];
			if (!(inventoryElement == null))
			{
				if (quality && inventoryElement.m_quality != null && allItem.m_shared.m_maxQuality > 1)
				{
					inventoryElement.m_quality.color = SlotStyles.QualityColor(allItem.m_quality);
				}
				if (durability && inventoryElement.m_durability != null && inventoryElement.m_durability.gameObject.activeSelf && allItem.m_durability > 0f)
				{
					inventoryElement.m_durability.SetColor(SlotStyles.DurabilityColor(allItem.GetDurabilityPercentage()));
				}
			}
		}
	}

	internal static void ApplyBar(HotkeyBar bar, Player player)
	{
		bool durability = Durability, ammo = Ammo;
		if ((!durability && !ammo) || !player || bar.m_elements == null || bar.m_items == null) return;
		var inventory = player.GetInventory();
		foreach (var item in bar.m_items)
		{
			if (item == null) continue;
			int x = item.m_gridPos.x;
			if (x < 0 || x >= bar.m_elements.Count) continue;
			var element = bar.m_elements[x];
			if (element == null || !element.m_used) continue;
			if (durability && item.m_durability > 0f && element.m_durability && element.m_durability.gameObject.activeSelf)
				element.m_durability.SetColor(DurabilityColor(item.GetDurabilityPercentage()));
			if (!ammo || !element.m_amount) continue;
			int count = AmmoCount(inventory, item);
			if (count < 0) continue;
			if (!element.m_amount.gameObject.activeSelf) element.m_amount.gameObject.SetActive(true);
			if (element.m_stackText != count) element.m_amount.SetText(count.ToFastString());
			element.m_stackText = count;
		}
	}
}
