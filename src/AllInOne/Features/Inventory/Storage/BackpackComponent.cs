using AllInOne.InventoryFeatures.Interface;
using System;
using System.Collections.Generic;
using System.Reflection;
using AdventureBackpacks.Assets;
using AdventureBackpacks.Extensions;
using HarmonyLib;
using Vapok.Common.Abstractions;
using Vapok.Common.Managers;
using Vapok.Common.Managers.StatusEffects;

namespace AdventureBackpacks.Components;

public class BackpackComponent : CustomItemData
{
	internal bool ReadFailed { get; private set; }

	private Inventory _backpackInventory;

	private CustomSE _statusEffects;

	public bool IsLoadingInventory;

	public bool IsEmptyingBackpack;

	private ILogIt _log = AdventureBackpacks.Log;

	private static readonly MethodInfo _memberwiseCloner = AccessTools.DeclaredMethod(typeof(object), "MemberwiseClone");

	private bool _hasClonedSharedData;

	private void EnsureClonedSharedData()
	{
		if (_hasClonedSharedData || base.Item == null || base.Item.m_shared == null)
		{
			return;
		}
		ItemDrop.ItemData.SharedData sharedData = null;
		if (base.Item.m_dropPrefab != null)
		{
			ItemDrop component = base.Item.m_dropPrefab.GetComponent<ItemDrop>();
			if (component != null)
			{
				sharedData = component.m_itemData.m_shared;
			}
		}
		if (sharedData == null && base.Item.TryGetBackpackItem(out var backpack) && backpack.Item != null && backpack.Item.Prefab != null)
		{
			ItemDrop component2 = backpack.Item.Prefab.GetComponent<ItemDrop>();
			if (component2 != null)
			{
				sharedData = component2.m_itemData.m_shared;
			}
		}
		if (sharedData != null && base.Item.m_shared != sharedData)
		{
			_hasClonedSharedData = true;
		}
		else if (_memberwiseCloner != null)
		{
			base.Item.m_shared = (ItemDrop.ItemData.SharedData)_memberwiseCloner.Invoke(base.Item.m_shared, null);
			_hasClonedSharedData = true;
		}
	}

	private bool IsInventoryTeleportable(Inventory inventory)
	{
		if (inventory == null || inventory.m_inventory == null)
		{
			return true;
		}
		if (ZoneSystem.instance != null)
		{
			return inventory.IsTeleportable(allowAllItems: false);
		}
		for (int i = 0; i < inventory.m_inventory.Count; i++)
		{
			ItemDrop.ItemData itemData = inventory.m_inventory[i];
			if (itemData != null && itemData.m_shared != null && (itemData.m_shared.m_toolTier >= 1000 || !itemData.m_shared.m_teleportable))
			{
				return false;
			}
		}
		return true;
	}

	public void UpdateTeleportableStatus()
	{
		try
		{
			if (base.Item == null || base.Item.m_shared == null)
			{
				return;
			}
			Inventory inventory = GetInventory();
			if (inventory != null)
			{
				bool flag = IsInventoryTeleportable(inventory);
				if (base.Item.m_shared.m_teleportable != flag)
				{
					EnsureClonedSharedData();
					base.Item.m_shared.m_teleportable = flag;
				}
			}
		}
		catch (Exception ex)
		{
			_log.Warning("[UpdateTeleportableStatus] Error updating teleportable status: " + ex.Message);
		}
	}

	public void SetInventory(Inventory inventoryInstance)
	{
		if (ReadFailed) return;
		_backpackInventory = inventoryInstance;
		SyncContainerInventory();
		Save(_backpackInventory);
	}

	public void SyncContainerInventory()
	{
		if (!(Player.m_localPlayer != null) || !Player.m_localPlayer.IsThisBackpackEquipped(base.Item) || !InventoryGuiPatches.BackpackIsOpen)
		{
			return;
		}
		Container backpackContainerProxy = Player.m_localPlayer.GetBackpackContainerProxy(createIfMissing: false);
		if (backpackContainerProxy != null && _backpackInventory != null)
		{
			backpackContainerProxy.m_inventory = _backpackInventory;
			backpackContainerProxy.m_width = _backpackInventory.m_width;
			backpackContainerProxy.m_height = _backpackInventory.m_height;
			if (base.Item?.m_shared?.m_icons != null && base.Item.m_shared.m_icons.Length != 0)
			{
				backpackContainerProxy.m_bkg = base.Item.m_shared.m_icons[0];
			}
		}
	}

	public bool InventoryNeedsValidating(Vector2i backpackDimension)
	{
		if (_backpackInventory == null)
		{
			return false;
		}
		if (_backpackInventory.m_width == backpackDimension.x)
		{
			return _backpackInventory.m_height != backpackDimension.y;
		}
		return true;
	}

	public Inventory GetInventory()
	{
		if (!ReadFailed && !IsLoadingInventory && _backpackInventory == null) Load();
		return ReadFailed ? null : _backpackInventory;
	}

	public void UpdateContainerSizing(ref Container backpackContainer)
	{
		Inventory inventory = GetInventory();
		if (!(backpackContainer == null) && inventory != null)
		{
			backpackContainer.m_inventory = inventory;
			backpackContainer.m_name = base.Item?.m_shared?.m_name ?? inventory.GetName();
			backpackContainer.m_width = inventory.m_width;
			backpackContainer.m_height = inventory.m_height;
			if (base.Item?.m_shared?.m_icons != null && base.Item.m_shared.m_icons.Length != 0)
			{
				backpackContainer.m_bkg = base.Item.m_shared.m_icons[0];
			}
		}
	}

	public string Serialize()
	{
		if (ReadFailed || IsLoadingInventory || _backpackInventory == null) return Value;
		var buffer = new ZPackage();
		_backpackInventory.Save(buffer);
		return Value = buffer.GetBase64();
	}

	private Inventory Decode(string data)
	{
		// Inventory.Load can skip unknown prefabs without throwing. Never let
		// a partially decoded bag replace either the live bag or its saved bytes.
		var next = Backpacks.NewInventoryInstance(Item.m_shared.m_name, Item.m_quality);
		if (next == null) throw new InvalidOperationException(Item.m_shared.m_name);
		if (!string.IsNullOrEmpty(data))
		{
			var pkg = new ZPackage(data);
			int count = AllInOne.InventoryFeatures.InventorySerialization.ReadItemCount(pkg, out int version);
			if (!BackpackSave.Fits(version, AllInOne.InventoryFeatures.InventorySerialization.CurrentVersion,
				count, next.m_width, next.m_height)) throw new FormatException();
			pkg.SetPos(0);
			// A malformed item may interrupt the game's temporary prefab loading mode.
			bool forceDisableInit = ZNetView.m_forceDisableInit;
			try { next.Load(pkg); }
			finally { ZNetView.m_forceDisableInit = forceDisableInit; }
			if (next.m_inventory.Count != count || pkg.GetPos() != pkg.Size()) throw new FormatException();
			var positions = new HashSet<Vector2i>();
			foreach (var entry in next.m_inventory)
			{
				if (entry?.m_shared == null || !entry.m_dropPrefab) throw new FormatException();
				var pos = entry.m_gridPos;
				if (pos.x < 0 || pos.y < 0 || pos.x >= next.m_width || pos.y >= next.m_height ||
					!positions.Add(pos) || entry.m_stack < 1) throw new FormatException();
			}
		}
		return next;
	}

	public void Deserialize(string data)
	{
		if (IsLoadingInventory) return;
		IsLoadingInventory = true;
		try
		{
			_backpackInventory = BackpackSave.Read(Item.m_customData, CustomDataKey, Decode, data);
			ReadFailed = false;
		}
		catch (Exception error)
		{
			ReadFailed = true;
			_log.Warning(Loc.T("extensions.invalidBag", Item.m_shared.m_name) + " " + error.Message);
			return;
		}
		finally { IsLoadingInventory = false; }
		SyncContainerInventory();
		_statusEffects = Backpacks.UpdateStatusEffects(Item);
		UpdateTeleportableStatus();
	}

	public override void FirstLoad()
	{
		Load();
		// Only undo the placeholder created by ItemInfo.Add for this attempt.
		if (ReadFailed && Value == "") Item.m_customData.Remove(CustomDataKey);
	}

	public override void Load()
	{
		if (Item?.m_shared != null && !IsLoadingInventory) Deserialize(null);
	}

	public override void Save()
	{
		if (ReadFailed || IsLoadingInventory || _backpackInventory == null) return;
		Serialize();
		UpdateTeleportableStatus();
	}

	public void Save(Inventory backpack)
	{
		if (ReadFailed || backpack == null) return;
		_backpackInventory = backpack;
		Save();
	}

	public CustomItemData Clone()
	{
		return MemberwiseClone() as CustomItemData;
	}
}
