using Bags = global::AdventureBackpacks.AdventureBackpacks;
using System;
using System.Collections.Generic;
using AdventureBackpacks.Configuration;
using Vapok.ItemManager;
using UnityEngine;
using Vapok.Common.Managers.PieceManager;

namespace AllInOne.InventoryFeatures.Items;

internal abstract class AssetItem : IAssetItem
{
	private readonly string _assetFolderName = "Assets.Bundles";

	private readonly Item _item;

	private readonly List<KeyValuePair<string, int>> _upgraderIngredients = new List<KeyValuePair<string, int>>();

	public string AssetName { get; }

	public string PrefabName { get; }

	public string ItemName { get; }

	public Item Item => _item;

	internal IReadOnlyList<KeyValuePair<string, int>> UpgraderIngredients => _upgraderIngredients;

	internal AssetItem(GameObject goItem, string itemName)
	{
		try
		{
			PrefabName = ((goItem != null) ? goItem.name : string.Empty);
			ItemName = itemName;
			_item = new Item(goItem)
			{
				Configurable = Configurability.Disabled
			};
			SetupItem();
		}
		catch (Exception ex)
		{
			Bags.Log?.Warning("Error initializing item '" + itemName + "': " + ex.Message);
		}
	}

	internal AssetItem(AssetBundle bundle, string prefabName, string itemName)
	{
		try
		{
			PrefabName = prefabName;
			ItemName = itemName;
			_item = new Item(bundle, prefabName)
			{
				Configurable = Configurability.Disabled
			};
			SetupItem();
		}
		catch (Exception ex)
		{
			Bags.Log?.Warning("Error initializing item '" + itemName + "' from bundle: " + ex.Message);
		}
	}

	internal AssetItem(string assetName, string prefabName, string itemName)
	{
		try
		{
			AssetName = assetName;
			PrefabName = prefabName;
			ItemName = itemName;
			_item = new Item(AssetName, PrefabName, _assetFolderName)
			{
				Configurable = Configurability.Disabled
			};
			SetupItem();
		}
		catch (Exception ex)
		{
			Bags.Log?.Warning("Error initializing item '" + itemName + "' (" + prefabName + " from " + assetName + "): " + ex.Message);
		}
	}

	private void SetupItem()
	{
		SetPersistence();
		ResetPrefabArmor();
		StripUnwantedParticles();
	}

	private void StripUnwantedParticles()
	{
		if (_item?.Prefab == null || !string.Equals(PrefabName, "BackpackBlackForest", StringComparison.OrdinalIgnoreCase))
		{
			return;
		}
		ParticleSystem[] componentsInChildren = _item.Prefab.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		for (int num = componentsInChildren.Length - 1; num >= 0; num--)
		{
			ParticleSystem particleSystem = componentsInChildren[num];
			if (particleSystem != null)
			{
				if (particleSystem.gameObject != _item.Prefab)
				{
					UnityEngine.Object.DestroyImmediate(particleSystem.gameObject);
				}
				else
				{
					ParticleSystemRenderer component = particleSystem.GetComponent<ParticleSystemRenderer>();
					if (component != null)
					{
						UnityEngine.Object.DestroyImmediate(component);
					}
					UnityEngine.Object.DestroyImmediate(particleSystem);
				}
			}
		}
	}

	internal void AssignCraftingTable(CraftingTable craftingTable, int stationLevel)
	{
		_item.Crafting.Add(craftingTable, stationLevel);
	}

	internal void AssignCraftingTable(string craftingTable, int stationLevel)
	{
		if (Enum.TryParse<CraftingTable>(craftingTable, ignoreCase: true, out var result))
		{
			_item.Crafting.Add(result, stationLevel);
		}
		else
		{
			_item.Crafting.Add(craftingTable, stationLevel);
		}
	}

	internal void AddRecipeIngredient(string prefabName, int quantity)
	{
		_item.RequiredItems.Add(prefabName, quantity);
	}

	internal void AddUpgradeIngredient(string prefabName, int quantity)
	{
		_item.RequiredUpgradeItems.Add(prefabName, quantity);
	}

	internal void AddUpgraderIngredient(string prefabName, int quantity = 1)
	{
		_upgraderIngredients.Add(new KeyValuePair<string, int>(prefabName, quantity));
	}

	internal ItemDrop GetItemDrop()
	{
		if (!(_item?.Prefab != null))
		{
			return null;
		}
		return _item.Prefab.GetComponent<ItemDrop>();
	}

	internal void RegisterShaderSwap(MaterialReplacer.ShaderType shaderType = MaterialReplacer.ShaderType.PieceShader)
	{
		if (ConfigRegistry.ReplaceShader.Value && _item?.Prefab != null)
		{
			MaterialReplacer.RegisterGameObjectForShaderSwap(_item.Prefab, shaderType);
		}
	}

	internal void SetPersistence()
	{
		if (_item?.Prefab != null)
		{
			ZNetView component = _item.Prefab.GetComponent<ZNetView>();
			if (component != null)
			{
				component.m_persistent = true;
			}
		}
	}

	internal void ResetPrefabArmor()
	{
		ItemDrop itemDrop = GetItemDrop();
		if (itemDrop == null)
		{
			return;
		}
		ItemDrop.ItemData itemData = itemDrop.m_itemData;
		if (itemData == null)
		{
			return;
		}
		itemDrop.m_autoPickup = true;
		if (itemData.m_shared != null)
		{
			float num = itemData.m_shared.m_armorPerLevel;
			if (this is BackpackItem { ArmorPerLevel: not null } backpackItem)
			{
				num = backpackItem.ArmorPerLevel.Value;
			}
			itemData.m_shared.m_armorPerLevel = num;
			itemData.m_shared.m_armor = num;
		}
	}
}
