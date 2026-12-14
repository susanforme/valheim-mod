using AllInOne.InventoryFeatures.Interface;
using AllInOne.InventoryFeatures.Items;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using AdventureBackpacks.Assets.Effects;
using AdventureBackpacks.Assets.Factories;
using AdventureBackpacks.Components;
using AdventureBackpacks.Extensions;
using UnityEngine;
using Vapok.Common.Abstractions;
using Vapok.Common.Managers;
using Vapok.Common.Managers.StatusEffects;
using Vapok.Common.Shared;

namespace AdventureBackpacks.Assets;

public static class Backpacks
{
	private static ILogIt _log = AdventureBackpacks.Log;

	private static readonly Dictionary<string, BackpackItem> ByName = new(StringComparer.Ordinal);

	private static List<string> _backpackTypes = new List<string>();

	private static HashSet<string> _backpackTypesSet = new HashSet<string>();

	public static List<string> BackpackTypes => _backpackTypes;

	public static void LoadBackpackTypes(List<string> backpackTypes)
	{
		_backpackTypes = backpackTypes ?? new List<string>();
		_backpackTypesSet = new HashSet<string>(_backpackTypes);
		ByName.Clear();
		foreach (var bag in BackpackFactory.BackpackItems)
			if (!string.IsNullOrEmpty(bag?.ItemName)) ByName[bag.ItemName] = bag;
	}

	public static bool IsBackpackType(string name)
	{
		if (!string.IsNullOrEmpty(name))
		{
			return _backpackTypesSet.Contains(name);
		}
		return false;
	}

	internal static bool TryGetBackpackItem(this ItemDrop.ItemData itemData, out BackpackItem backpack)
	{
		backpack = null;
		if (itemData == null || itemData.m_shared?.m_name == null)
		{
			return false;
		}
		return TryGetBackpackItemByName(itemData.m_shared.m_name, out backpack);
	}

	internal static bool TryGetBackpackItemByName(string name, out BackpackItem backpack)
	{
		backpack = null;
		if (string.IsNullOrWhiteSpace(name) || BackpackFactory.BackpackItems == null)
		{
			return false;
		}
		if (ByName.TryGetValue(name, out backpack)) return true;
		if (ByName.Count != 0) return false;
		// During asset registration the lookup has not yet been populated.
		foreach (var bag in BackpackFactory.BackpackItems)
			if (bag?.ItemName == name) { backpack = bag; return true; }
		return false;
	}

	private static bool pendingRefresh;
	public static void UpdateItemDataConfigValues(object sender, EventArgs e) => pendingRefresh = true;

	// A full sync may update hundreds of entries. Refresh the active bag once.
	internal static void FlushChanges()
	{
		if (!pendingRefresh) return;
		pendingRefresh = false;
		Player player;
		if (!(Player.m_localPlayer == null) && Player.m_localPlayer.GetInventory() != null)
		{
			player = Player.m_localPlayer;
			if (InventoryGui.instance != null)
			{
				InventoryGui.instance.Hide();
			}
			Inventory inventory = Player.m_localPlayer.GetInventory();
			if (inventory != null)
			{
				SearchInventory(inventory.m_inventory);
			}
			List<ItemDrop.ItemData> equippedItems = Player.m_localPlayer.GetInventory().GetEquippedItems();
			if (equippedItems != null)
			{
				SearchInventory(equippedItems);
			}
			Player.m_localPlayer.UpdateEquipmentStatusEffects();
		}
		void SearchInventory(List<ItemDrop.ItemData> list)
		{
			if (list == null)
			{
				return;
			}
			foreach (ItemDrop.ItemData item in list)
			{
				if (item != null && item.IsBackpack() && item.TryGetBackpackItem(out var backpack))
				{
					BackpackComponent orCreate = item.Data().GetOrCreate<BackpackComponent>();
					Vector2i inventorySize = backpack.GetInventorySize(orCreate.Item.m_quality);
					if (orCreate.InventoryNeedsValidating(inventorySize))
					{
						ValidateBackpackInventorySizing(player, item);
					}
					UpdateStatusEffects(item);
				}
			}
		}
	}

	public static Inventory NewInventoryInstance(string name, int itemMQuality = 1)
	{
		string name2 = $"{name} $vapok_mod_level {itemMQuality}";
		if (!TryGetBackpackItemByName(name, out var backpack))
		{
			return null;
		}
		Vector2i inventorySize = backpack.GetInventorySize(itemMQuality);
		return new Inventory(name2, null, inventorySize.x, inventorySize.y);
	}

	public static Vector2 ValidateMinMaxChestSize(float x, float y)
	{
		if (x > 8f)
		{
			x = 8f;
		}
		if (x < 1f)
		{
			x = 1f;
		}
		if (y < 1f)
		{
			y = 1f;
		}
		return new Vector2(x, y);
	}

	public static Vector2i ValidateMinMaxChestSizeInt(int x, int y)
	{
		if (x > 8)
		{
			x = 8;
		}
		if (x < 1)
		{
			x = 1;
		}
		if (y < 1)
		{
			y = 1;
		}
		return new Vector2i(x, y);
	}

	public static void ValidateBackpackInventorySizing(Player player, ItemDrop.ItemData currentBackpack)
	{
		if (player == null || currentBackpack?.m_shared == null)
		{
			return;
		}
		if (!currentBackpack.TryGetBackpackItem(out var backpack))
		{
			return;
		}
		Vector2i inventorySize = backpack.GetInventorySize(currentBackpack.m_quality);
		int x = inventorySize.x;
		int y = inventorySize.y;
		int num = x * y;
		AdventureBackpacks.Log.Debug($"[{currentBackpack.m_shared.m_name}]### Backpack Slot Size: {num}");
		BackpackComponent orCreate = currentBackpack.Data().GetOrCreate<BackpackComponent>();
		Inventory inventory = orCreate.GetInventory();
		if (inventory == null)
		{
			AdventureBackpacks.Log.Warning("[" + currentBackpack.m_shared.m_name + "] ValidateBackpackInventorySizing: backpack inventory was null; skipping.");
			return;
		}
		AdventureBackpacks.Log.Debug(string.Format("[{0}]### Current Inventory Dimensions: {1}x{2}, Slot Count: {3}", new object[4]
		{
			currentBackpack.m_shared.m_name,
			inventory.m_width,
			inventory.m_height,
			inventory.m_inventory.Count
		}));
		if (inventory.m_width != x || inventory.m_height != y)
		{
			AdventureBackpacks.Log.Debug(string.Format("[{0}] Resizing backpack inventory from ({1}x{2}) to ({3}x{4})", new object[5]
			{
				currentBackpack.m_shared.m_name,
				inventory.m_width,
				inventory.m_height,
				x,
				y
			}));
			if (num < inventory.m_inventory.Count)
			{
				player.Message(MessageHud.MessageType.Center, Loc.T("extensions.invalidBag", currentBackpack.m_shared.m_name));
				return;
			}
			orCreate.IsLoadingInventory = true;
			try
			{
				Inventory inventory2 = NewInventoryInstance(backpack.ItemName, currentBackpack.m_quality);
				if (inventory2 == null)
				{
					AdventureBackpacks.Log.Warning("[" + currentBackpack.m_shared.m_name + "] Could not create resized inventory instance; skipping MoveAll.");
				}
				else
				{
					try
					{
						// Populate the replacement without removing a single item from the live inventory.
						for (int i = 0; i < inventory.m_inventory.Count; ++i)
						{
							var item = inventory.m_inventory[i];
							item.m_gridPos = new Vector2i(i % x, i / x);
							inventory2.m_inventory.Add(item);
						}
						orCreate.SetInventory(inventory2);
					}
					catch (Exception ex)
					{
						AdventureBackpacks.Log.Warning("[" + currentBackpack.m_shared.m_name + "] Error moving inventory contents during resize: " + ex.Message);
					}
				}
			}
			finally
			{
				orCreate.IsLoadingInventory = false;
				orCreate.Save();
			}
		}
		if (player.IsThisBackpackEquipped(currentBackpack) && InventoryGuiPatches.BackpackIsOpen)
		{
			Container backpackContainer = player.GetBackpackContainerProxy(createIfMissing: false);
			if (backpackContainer != null)
			{
				orCreate.UpdateContainerSizing(ref backpackContainer);
			}
		}
		AdventureBackpacks.Log.Debug("############################################");
		AdventureBackpacks.Log.Debug("DONE  ValidateBackpackInventorySizing  DONE");
		AdventureBackpacks.Log.Debug(currentBackpack.m_shared.m_name ?? "");
		AdventureBackpacks.Log.Debug("############################################");
	}

	public static bool CheckForInception(Inventory instance, ItemDrop.ItemData item)
	{
		if (!instance.IsBackPackInventory() || !item.IsBackpack()) return true;
		if (Player.m_localPlayer)
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$vapok_mod_no_inception1");
		return false;
	}

	// An explicit removal must never silently consume a full backpack. Move each
	// stack once, stop if another plugin vetoes the drop and persist the remainder.
	public static bool UnloadBeforeRemoval(Player player, ItemDrop.ItemData item, bool alreadyRemoved = false)
	{
		if (!player || !item.IsBackpack() || AdventureBackpacks.BypassMoveProtection || player.IsDead()) return true;
		if (!alreadyRemoved && !player.GetInventory().ContainsItem(item)) return true;
		if (InventoryGui.instance && InventoryGui.instance.m_currentContainer &&
			InventoryGui.instance.m_currentContainer.GetComponent<TombStone>()) return true;
		var bag = item.Data().GetOrCreate<BackpackComponent>();
		var contents = bag?.GetInventory();
		if (contents == null || bag.IsEmptyingBackpack) return false;
		bag.IsEmptyingBackpack = true;
		try
		{
			while (contents.m_inventory.Count > 0)
			{
				int count = contents.m_inventory.Count;
				var stack = contents.m_inventory[count - 1];
				if (stack?.m_shared == null || stack.m_stack < 1) return false;
				player.DropItem(contents, stack, stack.m_stack);
				if (contents.m_inventory.Count >= count) return false;
			}
		}
		finally
		{
			bag.IsEmptyingBackpack = false;
			bag.Save();
		}
		player.Message(MessageHud.MessageType.Center, "$vapok_mod_thor_saves_contents");
		return true;
	}

	public static CustomSE UpdateStatusEffects(ItemDrop.ItemData itemData)
	{
		if (itemData == null)
		{
			return null;
		}
		if (!itemData.TryGetBackpackItem(out var backpack))
		{
			return null;
		}
		string name = itemData.m_shared.m_name;
		int quality = itemData.m_quality;
		CustomSE customSE = new CustomSE(Enums.StatusEffects.Stats, $"SE_{name}_{quality}");
		string text = $"{name} $vapok_mod_level {quality} $vapok_mod_effect";
		if (backpack.ShowBackpackStatusEffect.Value)
		{
			customSE.Effect.m_name = (string.IsNullOrEmpty(backpack.CustomStatusEffectName.Value) ? text : backpack.CustomStatusEffectName.Value);
			customSE.Effect.m_startMessageType = MessageHud.MessageType.TopLeft;
			customSE.Effect.m_startMessage = "$vapok_mod_useful_backpack";
		}
		List<HitData.DamageModPair> list = new List<HitData.DamageModPair>();
		float num = ((backpack.ArmorPerLevel != null) ? ((float)backpack.ArmorPerLevel.Value) : itemData.m_shared.m_armorPerLevel);
		itemData.m_shared.m_armorPerLevel = num;
		itemData.m_shared.m_armor = num;
		if (EffectsFactory.EffectList[BackpackEffect.FrostResistance].IsEffectActive(itemData))
		{
			list.Add(FrostResistance.EffectMod);
		}
		if (EffectsFactory.EffectList[BackpackEffect.TrollArmor].HasActiveStatusEffect(itemData, out var statusEffect))
		{
			itemData.m_shared.m_setName = "troll";
			itemData.m_shared.m_setSize = 4;
			itemData.m_shared.m_setStatusEffect = statusEffect;
		}
		else
		{
			itemData.m_shared.m_setName = string.Empty;
			itemData.m_shared.m_setSize = 0;
			itemData.m_shared.m_setStatusEffect = null;
		}
		backpack.UpdateStatusEffects(quality, customSE, list, itemData);
		itemData.m_shared.m_maxDurability = 1000f;
		((SE_Stats)customSE.Effect).m_mods = list;
		if (backpack.ShowBackpackStatusEffect.Value)
		{
			((SE_Stats)customSE.Effect).m_icon = itemData.GetIcon();
		}
		itemData.AddSEToItem(customSE);
		return customSE;
	}
}
