using AllInOne.InventoryFeatures.Equipment;
using AllInOne.InventoryFeatures.Interface;
using AllInOne.InventoryFeatures.Items;
using AllInOne.InventoryFeatures.Recipes;
using AllInOne.InventoryFeatures.Storage;
using System.Collections.Generic;
using System.Linq;
using AdventureBackpacks.Assets;
using AdventureBackpacks.Assets.Factories;
using AdventureBackpacks.Components;
using AdventureBackpacks.Configuration;
using AdventureBackpacks.Extensions;
using BepInEx.Configuration;
using UnityEngine;
using Vapok.Common.Managers;

namespace AdventureBackpacks.API;

public class ABAPI
{
	public struct Backpack
	{
		public string Name;

		public ItemDrop.ItemData ItemData;

		public Inventory Inventory;

		public BackpackDefinition Definition;
	}

	public class BackpackDefinition
	{
		public GameObject BackPackGo;

		public AssetBundle AssetBundle;

		public string PrefabName;

		public string ItemName;

		public string ConfigSection = "";

		public string CraftingTable;

		public int StationLevel;

		public int MaxRequiredStationLevel;

		public readonly List<RecipeIngredient> RecipeIngredients = new List<RecipeIngredient>();

		public readonly List<RecipeIngredient> UpgradeIngredients = new List<RecipeIngredient>();

		public readonly List<RecipeIngredient> UpgraderIngredients = new List<RecipeIngredient>();

		public readonly List<DropTarget> DropsFrom = new List<DropTarget>();

		public readonly Dictionary<BackpackBiomes, KeyValuePair<StatusEffect, int>> EffectsToApply = new Dictionary<BackpackBiomes, KeyValuePair<StatusEffect, int>>();

		public Dictionary<int, Vector2> BackpackSizeByQuality = new Dictionary<int, Vector2>();

		public StatusEffect ItemSetStatusEffect;

		public float WeightMultiplier;

		public int CarryBonus;

		public int ArmorPerLevel = 1;

		public float SpeedMod;

		public bool ScaleSpeedModByQuality = true;

		public bool EnableFreezing;

		public BackpackBiomes BackpackBiome;

		public BackpackDefinition()
		{
		}

		public BackpackDefinition(GameObject backPackGo)
		{
			BackPackGo = backPackGo;
		}

		public BackpackDefinition(AssetBundle assetBundle, string prefabName)
		{
			AssetBundle = assetBundle;
			PrefabName = prefabName;
		}
	}

	public struct DropTarget(string creature, float chance, int min = 1, int? max = null)
	{
		public string Creature = creature;

		public int Min = min;

		public int? Max = max;

		public float Chance = chance;
	}

	public struct EffectDefinition(string name, string localizedName, string effectName, string description, StatusEffect statusEffect)
	{
		public readonly string Name = name;

		public readonly string LocalizedName = localizedName;

		public readonly string EffectName = effectName;

		public readonly string Description = description;

		public readonly StatusEffect StatusEffect = statusEffect;
	}

	public struct RecipeIngredient(string itemPrefabName, int quantity)
	{
		public string ItemPrefabName = itemPrefabName;

		public int Quantity = quantity;
	}

	public static bool IsLoaded()
	{
		return true;
	}

	public static bool IsBackpack(ItemDrop.ItemData itemData)
	{
		return itemData?.IsBackpack() ?? false;
	}

	public static bool IsBackpackEquipped(Player player)
	{
		if (player != null)
		{
			return player.IsBackpackEquipped();
		}
		return false;
	}

	public static bool CanOpenBackpack(Player player)
	{
		if (player != null)
		{
			return player.CanOpenBackpack();
		}
		return false;
	}

	public static bool IsBackpackOpen()
	{
		return InventoryGuiPatches.BackpackIsOpen;
	}

	public static bool IsThisBackpackEquipped(Player player, ItemDrop.ItemData itemData)
	{
		if (player != null)
		{
			return player.IsThisBackpackEquipped(itemData);
		}
		return false;
	}

	public static Backpack? GetEquippedBackpack(Player player)
	{
		return ConvertBackpackItem(player.GetEquippedBackpack());
	}

	public static Backpack? GetBackpack(ItemDrop.ItemData itemData)
	{
		return ConvertBackpackItem(itemData);
	}

	public static Inventory GetEquippedBackpackInventory(Player player)
	{
		if (player == null)
		{
			return null;
		}
		return player.GetEquippedBackpack()?.GetInventory();
	}

	public static bool TryGetEquippedBackpackInventory(Player player, out Inventory inventory)
	{
		inventory = GetEquippedBackpackInventory(player);
		return inventory != null;
	}

	public static Inventory GetBackpackInventory(ItemDrop.ItemData itemData)
	{
		// Reading inventory alone does not require building a complete definition.
		return itemData.IsBackpack() ? itemData.Data()?.GetOrCreate<BackpackComponent>()?.GetInventory() : null;
	}

	public static bool TryGetBackpackInventory(ItemDrop.ItemData itemData, out Inventory inventory)
	{
		inventory = GetBackpackInventory(itemData);
		return inventory != null;
	}

	public static HashSet<StatusEffect> GetActiveBackpackStatusEffects()
	{
		return EquipmentEffectCache.ActiveEffects;
	}

	public static HashSet<StatusEffect> GetRegisterdStatusEffects()
	{
		return EffectsFactory.GetRegisteredEffects();
	}

	public static void OpenBackpack(Player player, InventoryGui gui)
	{
		if (player != null)
		{
			player.OpenBackpack(gui);
		}
	}

	public static void OpenBackpack(Player player, InventoryGui gui, int activeGroup)
	{
		if (player != null)
		{
			player.OpenBackpack(gui, activeGroup);
		}
	}

	public static void RegisterEffect(EffectDefinition effectDefinition)
	{
		EffectsFactory.RegisterExternalEffect(effectDefinition);
	}

	public static void RegisterBackpack(BackpackDefinition definition)
	{
		BackpackFactory.RegisterExternalBackpack(definition);
	}

	public static bool IsCraftFromBackpackEnabled()
	{
		return CraftFromBackpack.EnableCraftFromBackpack?.Value ?? false;
	}

	public static bool IsOpenWithCraftingStationEnabled()
	{
		return ConfigRegistry.OpenWithCraftingStation?.Value ?? false;
	}

	public static bool IsOpenWithInventoryEnabled()
	{
		return ConfigRegistry.OpenWithInventory?.Value ?? false;
	}

	public static bool IsEnableContainerTabsEnabled()
	{
		return ConfigRegistry.EnableContainerTabs?.Value ?? false;
	}

	public static bool HasActiveExternalContainer()
	{
		return ContainerTabs.HasActiveExternalContainer;
	}

	public static bool IsCraftingContextActive()
	{
		return CraftingContext.IsActive;
	}

	public static string GetConsumptionPriority()
	{
		return CraftFromBackpack.MaterialConsumptionPriority?.Value.ToString() ?? "PlayerInventoryFirst";
	}

	public static bool IsLeaveOneItemInBackpackEnabled()
	{
		return CraftFromBackpack.LeaveOneItemInBackpack?.Value ?? false;
	}

	public static bool IsDisplayTotalIngredientCountEnabled()
	{
		return CraftFromBackpack.DisplayTotalIngredientCount?.Value ?? false;
	}

	public static void SuppressNativeCrafting(string modIdentifier)
	{
		CraftingContext.Suppress(modIdentifier);
	}

	public static void UnsuppressNativeCrafting(string modIdentifier)
	{
		CraftingContext.Unsuppress(modIdentifier);
	}

	public static List<Inventory> GetAllBackpackInventories(Player player)
	{
		List<Inventory> list = new List<Inventory>();
		if (player == null)
		{
			return list;
		}
		HashSet<Inventory> hashSet = new HashSet<Inventory>();
		Inventory equippedBackpackInventory = GetEquippedBackpackInventory(player);
		if (equippedBackpackInventory != null && hashSet.Add(equippedBackpackInventory))
		{
			list.Add(equippedBackpackInventory);
		}
		Inventory inventory = player.GetInventory();
		if (inventory != null)
		{
			foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
			{
				if (TryGetBackpackInventory(allItem, out var inventory2) && inventory2 != null && hashSet.Add(inventory2))
				{
					list.Add(inventory2);
				}
			}
		}
		return list;
	}

	public static bool TryGetAllBackpackInventories(Player player, out List<Inventory> inventories)
	{
		inventories = GetAllBackpackInventories(player);
		if (inventories != null)
		{
			return inventories.Count > 0;
		}
		return false;
	}

	public static bool WouldStorePickup(Player player, ItemDrop.ItemData item)
	{
		Inventory backpackInventory;
		return StoreToBackpack.ShouldStoreToBackpack(player, item, out backpackInventory);
	}

	public static bool WouldStorePickup(Player player, ItemDrop.ItemData item, out Inventory backpackInventory)
	{
		return StoreToBackpack.ShouldStoreToBackpack(player, item, out backpackInventory);
	}

	public static void RegisterVisualBundle(string packName, string backpackId, ModelStyle modelStyle, AssetBundle overrideBundle, bool isDefault = false)
	{
		VisualPackRegistry.Register(packName, backpackId, modelStyle, overrideBundle, isDefault);
	}

	public static void RegisterVisualBundle(string packName, BackpackName backpack, ModelStyle modelStyle, AssetBundle overrideBundle, bool isDefault = false)
	{
		RegisterVisualBundle(packName, backpack.ToBackpackId(), modelStyle, overrideBundle, isDefault);
	}

	public static void RegisterVisualBundle(string packName, string targetBundleName, AssetBundle overrideBundle)
	{
		RegisterVisualBundle(packName, targetBundleName, overrideBundle, isDefault: false);
	}

	public static void RegisterVisualBundle(string packName, string targetBundleName, AssetBundle overrideBundle, bool isDefault)
	{
		VisualPackRegistry.Register(packName, targetBundleName, overrideBundle, isDefault);
	}

	public static bool HasVisualBundle(string packName, string backpackId, ModelStyle modelStyle)
	{
		return VisualPackRegistry.HasOverride(packName, backpackId, modelStyle);
	}

	public static bool HasVisualBundle(string packName, BackpackName backpack, ModelStyle modelStyle)
	{
		return HasVisualBundle(packName, backpack.ToBackpackId(), modelStyle);
	}

	public static bool HasVisualBundle(string packName, string targetBundleName)
	{
		return VisualPackRegistry.HasOverride(packName, targetBundleName);
	}

	public static string[] GetAvailableVisualPacks(string backpackId, ModelStyle modelStyle)
	{
		return VisualPackRegistry.GetAvailablePacksFor(backpackId, modelStyle);
	}

	public static string[] GetAvailableVisualPacks(BackpackName backpack, ModelStyle modelStyle)
	{
		return GetAvailableVisualPacks(backpack.ToBackpackId(), modelStyle);
	}

	public static string[] GetAvailableVisualPacks(string targetBundleName)
	{
		return VisualPackRegistry.GetAvailablePacksFor(targetBundleName);
	}

	private static Backpack? ConvertBackpackItem(BackpackComponent component)
	{
		Inventory inventory = component?.GetInventory();
		if (inventory == null) return null;
		BackpackDefinition backPackDefinitionFromComponent = GetBackPackDefinitionFromComponent(component);
		if (backPackDefinitionFromComponent == null)
		{
			return null;
		}
		return new Backpack
		{
			Name = backPackDefinitionFromComponent.ItemName,
			ItemData = component.Item,
			Definition = backPackDefinitionFromComponent,
			Inventory = inventory
		};
	}

	private static Backpack? ConvertBackpackItem(ItemDrop.ItemData itemData)
	{
		if (!itemData.IsBackpack())
		{
			return null;
		}
		return ConvertBackpackItem(itemData.Data().GetOrCreate<BackpackComponent>());
	}

	private static Dictionary<int, Vector2> GetBackpackSizing(BackpackItem backpack)
	{
		return backpack.BackpackSize.ToDictionary((KeyValuePair<int, ConfigEntry<Vector2>> entry) => entry.Key, (KeyValuePair<int, ConfigEntry<Vector2>> entry) => entry.Value.Value);
	}

	private static BackpackDefinition GetBackPackDefinitionFromComponent(BackpackComponent component)
	{
		if (component == null || component.Item == null)
		{
			return null;
		}
		if (!component.Item.TryGetBackpackItem(out var backpack) || backpack == null)
		{
			return null;
		}
		return GetBackPackDefinition(backpack);
	}

	private static BackpackDefinition GetBackPackDefinition(BackpackItem backpack)
	{
		if (backpack == null)
		{
			return null;
		}
		return new BackpackDefinition
		{
			ItemName = backpack.ItemName,
			PrefabName = backpack.PrefabName,
			BackpackSizeByQuality = GetBackpackSizing(backpack),
			WeightMultiplier = ((backpack.WeightMultiplier != null) ? backpack.WeightMultiplier.Value : 0.5f),
			CarryBonus = ((backpack.CarryBonus != null) ? backpack.CarryBonus.Value : 0),
			ArmorPerLevel = ((backpack.ArmorPerLevel == null) ? 1 : backpack.ArmorPerLevel.Value),
			SpeedMod = ((backpack.SpeedMod != null) ? backpack.SpeedMod.Value : 0f),
			ScaleSpeedModByQuality = (backpack.ScaleSpeedModByQuality == null || backpack.ScaleSpeedModByQuality.Value),
			EnableFreezing = (backpack.EnableFreezing != null && backpack.EnableFreezing.Value),
			BackpackBiome = ((backpack.BackpackBiome != null) ? backpack.BackpackBiome.Value : BackpackBiomes.None)
		};
	}
}
