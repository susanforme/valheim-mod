using System;
using System.Collections.Generic;
using EpicLoot.GatedItemType;
using EpicLoot.General;
using EpicLoot.Magic.MagicItemEffects.Helpers;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace EpicLoot.ShardStones;

public static class Shards
{
	public static class ShardDefinitions
	{
		public static Dictionary<ShardType, ShardDefinition> ShardEffects => _definitions;

		public static ShardDefinition Get(ShardType color)
		{
			if (!ShardEffects.TryGetValue(color, out var value))
			{
				return null;
			}
			return value;
		}
	}

	public static readonly string ShardIndicator = "ShardStone";

	private const int ShardStackSize = 100;

	private static Dictionary<ShardType, ShardDefinition> _definitions = new Dictionary<ShardType, ShardDefinition>();

	private static ShardGlobalConfig _globalConfig = new ShardGlobalConfig();

	private const int ShardAmmoTypeParts = 3;

	private static readonly Dictionary<string, ShardSlotCategory> ItemInfoTypeToSlot = new Dictionary<string, ShardSlotCategory>(StringComparer.OrdinalIgnoreCase)
	{
		{
			"Swords",
			ShardSlotCategory.Swords
		},
		{
			"Axes",
			ShardSlotCategory.Axes
		},
		{
			"TwoHandAxes",
			ShardSlotCategory.TwoHandAxes
		},
		{
			"Knives",
			ShardSlotCategory.Knives
		},
		{
			"Fists",
			ShardSlotCategory.Fists
		},
		{
			"Clubs",
			ShardSlotCategory.Clubs
		},
		{
			"Sledges",
			ShardSlotCategory.Sledges
		},
		{
			"Polearms",
			ShardSlotCategory.Polearms
		},
		{
			"Spears",
			ShardSlotCategory.Spears
		},
		{
			"Pickaxes",
			ShardSlotCategory.Pickaxes
		},
		{
			"Tools",
			ShardSlotCategory.Tools
		},
		{
			"Torches",
			ShardSlotCategory.Torches
		},
		{
			"Bows",
			ShardSlotCategory.Bows
		},
		{
			"Staffs",
			ShardSlotCategory.Staffs
		},
		{
			"Bucklers",
			ShardSlotCategory.Bucklers
		},
		{
			"RoundShields",
			ShardSlotCategory.RoundShields
		},
		{
			"TowerShields",
			ShardSlotCategory.TowerShields
		},
		{
			"HeadArmor",
			ShardSlotCategory.Head
		},
		{
			"ChestArmor",
			ShardSlotCategory.Chest
		},
		{
			"LegsArmor",
			ShardSlotCategory.Legs
		},
		{
			"ShouldersArmor",
			ShardSlotCategory.Shoulders
		},
		{
			"Trinket",
			ShardSlotCategory.Trinket
		},
		{
			"Utility",
			ShardSlotCategory.Utility
		}
	};

	private static readonly Dictionary<ShardType, string> ShardNameColors = new Dictionary<ShardType, string>
	{
		{
			ShardType.Red,
			"#e6484c"
		},
		{
			ShardType.Yellow,
			"#e8d24a"
		},
		{
			ShardType.Cyan,
			"#4ad9e0"
		},
		{
			ShardType.Black,
			"#9a8fa8"
		},
		{
			ShardType.Green,
			"#5fc65f"
		},
		{
			ShardType.Orange,
			"#f08a35"
		},
		{
			ShardType.Pink,
			"#f08ac0"
		},
		{
			ShardType.Purple,
			"#b070e0"
		},
		{
			ShardType.White,
			"#f2f0e6"
		},
		{
			ShardType.Grey,
			"#b0b0b0"
		},
		{
			ShardType.DarkGreen,
			"#3f9a5c"
		},
		{
			ShardType.DarkPurple,
			"#8a52c0"
		},
		{
			ShardType.DarkRed,
			"#c0392b"
		},
		{
			ShardType.DarkBlue,
			"#4a72d0"
		},
		{
			ShardType.Golden,
			"#d4af37"
		},
		{
			ShardType.LightBlue,
			"#8fd0f0"
		},
		{
			ShardType.LightGreen,
			"#a8e08a"
		},
		{
			ShardType.Peach,
			"#f5b98a"
		},
		{
			ShardType.Firewalker,
			"#ff7a3c"
		},
		{
			ShardType.Stormcaller,
			"#7ec8ff"
		},
		{
			ShardType.Eikthyr,
			"#c9e86a"
		},
		{
			ShardType.Elder,
			"#7fbf6a"
		},
		{
			ShardType.Bonemass,
			"#8fa85c"
		},
		{
			ShardType.Moder,
			"#9fd8f0"
		},
		{
			ShardType.Yagluth,
			"#e07a3c"
		},
		{
			ShardType.Queen,
			"#e0b84a"
		},
		{
			ShardType.Fader,
			"#d06ad0"
		}
	};

	internal static readonly HashSet<ShardCategory> ExclusiveCategories = new HashSet<ShardCategory>
	{
		ShardCategory.Boss,
		ShardCategory.Unique
	};

	public static int GridVersion { get; private set; }

	public static void InitializeShardDefinitions(ShardStonesConfig config)
	{
		_definitions = config?.Shards ?? new Dictionary<ShardType, ShardDefinition>();
		foreach (ShardDefinition value in _definitions.Values)
		{
			if (value == null)
			{
				continue;
			}
			if (value.Rarities == null || value.Rarities.Count == 0)
			{
				value.Rarities = new List<ItemRarity>(Rarities.All);
			}
			if (value.TypeEffects == null)
			{
				value.TypeEffects = new Dictionary<ShardSlotCategory, ShardEffectDefinition>();
			}
			if (value.UniformEffect != null && value.UniformEffect.Config == null)
			{
				value.UniformEffect.Config = new Dictionary<string, float>();
			}
			foreach (ShardEffectDefinition value2 in value.TypeEffects.Values)
			{
				if (value2 != null && value2.Config == null)
				{
					value2.Config = new Dictionary<string, float>();
				}
			}
		}
		_globalConfig = config?.Global ?? new ShardGlobalConfig();
		EffectConfig.ApplyGlobalConfig(_globalConfig);
		ShardEffectDefinitions.RegisterShardEffectDefinitions();
		GridVersion++;
		ShardSocketManager.OnRuneSocketRulesChanged();
	}

	public static void ReapplySocketStacking()
	{
		GridVersion++;
		Inventory inventory = ((Player.m_localPlayer != null) ? Player.m_localPlayer.GetInventory() : null);
		if (inventory != null)
		{
			RefreshSocketValues(inventory);
		}
		foreach (ItemDrop s_instance in ItemDrop.s_instances)
		{
			if (s_instance != null)
			{
				MagicItemData.RefreshSocketValues(s_instance.m_itemData);
			}
		}
		Container[] array = UnityEngine.Object.FindObjectsByType<Container>(FindObjectsSortMode.None);
		for (int i = 0; i < array.Length; i++)
		{
			Inventory inventory2 = array[i].GetInventory();
			if (inventory2 != null)
			{
				RefreshSocketValues(inventory2);
			}
		}
		ShardSocketManager.OnRuneSocketRulesChanged();
		ItemTooltip.InvalidateCache();
	}

	private static void RefreshSocketValues(Inventory inventory)
	{
		foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
		{
			MagicItemData.RefreshSocketValues(allItem);
		}
	}

	public static ShardStonesConfig GetCFG()
	{
		return new ShardStonesConfig
		{
			Shards = _definitions,
			Global = _globalConfig
		};
	}

	public static bool EnsureShardMetadata(ItemDrop.ItemData item)
	{
		if (!IsShard(item))
		{
			return false;
		}
		ItemRarity shardRarity = GetShardRarity(item);
		MagicItem magicItem = item.GetMagicItem();
		if (magicItem != null && magicItem.Rarity == shardRarity)
		{
			return false;
		}
		MagicItem magicItem2 = magicItem ?? new MagicItem();
		magicItem2.Rarity = shardRarity;
		item.SaveMagicItem(magicItem2);
		return true;
	}

	public static ItemRarity ClampToRaritySet(ShardType color, ItemRarity rarity)
	{
		List<ItemRarity> list = ShardDefinitions.Get(color)?.Rarities;
		if (list == null || list.Count == 0 || list.Contains(rarity))
		{
			return rarity;
		}
		ItemRarity result = list[0];
		int num = int.MaxValue;
		foreach (ItemRarity item in list)
		{
			int num2 = Math.Abs(item - rarity);
			if (num2 < num)
			{
				num = num2;
				result = item;
			}
		}
		return result;
	}

	public static ItemRarity RandomRarityFromSet(ShardType color)
	{
		List<ItemRarity> list = ShardDefinitions.Get(color)?.Rarities;
		if (list == null || list.Count == 0)
		{
			return ItemRarity.Magic;
		}
		return list[UnityEngine.Random.Range(0, list.Count)];
	}

	public static bool IsShard(ItemDrop.ItemData item)
	{
		if (item?.m_shared != null && item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Material && !string.IsNullOrEmpty(item.m_shared.m_ammoType))
		{
			return item.m_shared.m_ammoType.EndsWith(ShardIndicator);
		}
		return false;
	}

	public static ShardType GetShardColor(ItemDrop.ItemData item)
	{
		if (!TryGetShardParts(item, out var parts))
		{
			return ShardType.None;
		}
		if (!Enum.TryParse<ShardType>(parts[0], ignoreCase: true, out var result))
		{
			return ShardType.None;
		}
		return result;
	}

	public static ItemRarity GetShardRarity(ItemDrop.ItemData item)
	{
		if (!TryGetShardParts(item, out var parts))
		{
			return ItemRarity.Magic;
		}
		if (!Enum.TryParse<ItemRarity>(parts[1], ignoreCase: true, out var result))
		{
			return ItemRarity.Magic;
		}
		return result;
	}

	private static bool TryGetShardParts(ItemDrop.ItemData item, out string[] parts)
	{
		parts = null;
		if (!IsShard(item))
		{
			return false;
		}
		string[] array = item.m_shared.m_ammoType.Split(new char[1] { '|' });
		if (array.Length != 3)
		{
			return false;
		}
		parts = array;
		return true;
	}

	public static ShardEffectDefinition GetShardEffect(ItemDrop.ItemData item, ShardType color)
	{
		if (!ShardDefinitions.ShardEffects.TryGetValue(color, out var value))
		{
			return null;
		}
		if (value.UniformEffect != null)
		{
			return value.UniformEffect;
		}
		if (value.TypeEffects == null)
		{
			return null;
		}
		ShardSlotCategory? shardSlotCategory = ResolveCategory(item);
		if (!shardSlotCategory.HasValue)
		{
			return null;
		}
		if (value.TypeEffects.TryGetValue(shardSlotCategory.Value, out var value2))
		{
			return value2;
		}
		ShardSlotCategory? shardSlotCategory2 = GroupOf(shardSlotCategory.Value);
		if (shardSlotCategory2.HasValue)
		{
			ShardSlotCategory valueOrDefault = shardSlotCategory2.GetValueOrDefault();
			if (value.TypeEffects.TryGetValue(valueOrDefault, out var value3))
			{
				return value3;
			}
		}
		return null;
	}

	public static ShardSlotCategory? GroupOf(ShardSlotCategory slot)
	{
		switch (slot)
		{
		case ShardSlotCategory.Swords:
		case ShardSlotCategory.Axes:
		case ShardSlotCategory.TwoHandAxes:
		case ShardSlotCategory.Knives:
		case ShardSlotCategory.Fists:
		case ShardSlotCategory.Clubs:
		case ShardSlotCategory.Sledges:
		case ShardSlotCategory.Polearms:
		case ShardSlotCategory.Spears:
		case ShardSlotCategory.Pickaxes:
		case ShardSlotCategory.Tools:
		case ShardSlotCategory.Torches:
			return ShardSlotCategory.MeleeWeapon;
		case ShardSlotCategory.Bows:
			return ShardSlotCategory.RangedWeapon;
		case ShardSlotCategory.Staffs:
			return ShardSlotCategory.MagicWeapon;
		case ShardSlotCategory.Bucklers:
		case ShardSlotCategory.RoundShields:
		case ShardSlotCategory.TowerShields:
			return ShardSlotCategory.Shield;
		case ShardSlotCategory.Head:
		case ShardSlotCategory.Chest:
		case ShardSlotCategory.Legs:
		case ShardSlotCategory.Shoulders:
			return ShardSlotCategory.Armor;
		default:
			return null;
		}
	}

	public static ShardSlotCategory? ResolveCategory(ItemDrop.ItemData item)
	{
		if (!ItemInfoTypeToSlot.TryGetValue(ItemTypeClassifier.GetItemInfoType(item), out var value))
		{
			return null;
		}
		return value;
	}

	public static string GetCategoryDisplayName(ShardSlotCategory category)
	{
		if (!Extensions.TryLocalize("mod_epicloot_shardslot_" + category.ToString().ToLowerInvariant(), out var localized))
		{
			return category.ToString();
		}
		return localized;
	}

	public static string GetCategoryDisplayName(ShardCategory category)
	{
		if (!Extensions.TryLocalize("mod_epicloot_shardcategory_" + category.ToString().ToLowerInvariant(), out var localized))
		{
			return category.ToString();
		}
		return localized;
	}

	public static string GetShardNameColor(ShardType color)
	{
		if (!ShardNameColors.TryGetValue(color, out var value))
		{
			return "#ffffff";
		}
		return value;
	}

	public static string GetIconPrefabName(ShardType color)
	{
		ShardDefinition shardDefinition = ShardDefinitions.Get(color);
		if (shardDefinition?.Rarities == null || shardDefinition.Rarities.Count == 0)
		{
			return null;
		}
		ItemRarity itemRarity = shardDefinition.Rarities[0];
		foreach (ItemRarity rarity in shardDefinition.Rarities)
		{
			if (rarity < itemRarity)
			{
				itemRarity = rarity;
			}
		}
		return $"{color}_{itemRarity}_ShardStone";
	}

	public static bool IsExclusive(ShardCategory category)
	{
		return ExclusiveCategories.Contains(category);
	}

	public static string ExclusiveCategorySlug(ShardCategory category)
	{
		if (category != ShardCategory.Unique)
		{
			return "boss";
		}
		return "unique";
	}

	public static ShardCategory GetCategory(ShardType color)
	{
		return ShardDefinitions.Get(color)?.Category ?? ShardCategory.Core;
	}

	internal static void CreateAndLoadShardItems()
	{
		GameObject gameObject = EpicAssets.AssetBundle.LoadAsset<GameObject>("_ShardStone");
		CustomItem customItem = new CustomItem(gameObject, fixReference: false);
		ItemManager.Instance.AddItem(customItem);
		gameObject.SetActive(value: false);
		List<string> shardPrefabNames = new List<string>();
		string[] names = Enum.GetNames(typeof(ShardType));
		foreach (string text in names)
		{
			if (text == "None")
			{
				continue;
			}
			Enum.TryParse<ShardType>(text, ignoreCase: true, out var result);
			ShardDefinition shardDefinition = ShardDefinitions.Get(result);
			if (shardDefinition?.Rarities == null || shardDefinition.Rarities.Count == 0)
			{
				EpicLoot.LogErrorForce("shardstones.json has no usable definition for shard colour '" + text + "' (missing entry or empty Rarities); skipping its shard items. Delete the on-disk baseconfig/shardstones.json (or enable AlwaysRefreshCoreConfigs) to regenerate it.");
				continue;
			}
			foreach (ItemRarity rarity in shardDefinition.Rarities)
			{
				GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject);
				string item = (gameObject2.name = $"{text}_{rarity}_ShardStone");
				ItemDrop component = gameObject2.GetComponent<ItemDrop>();
				component.m_itemData.m_dropPrefab = gameObject2;
				Sprite sprite = EpicAssets.AssetBundle.LoadAsset<Sprite>("Assets/EpicLoot/Sprites/Shardstones/" + text + ".png");
				if (sprite == null)
				{
					EpicLoot.LogWarning("No shardstone sprite found for '" + text + "' (Assets/EpicLoot/Sprites/Shardstones/" + text + ".png); it will have no icon.");
				}
				component.m_itemData.m_shared.m_icons = new Sprite[1] { sprite };
				component.m_itemData.m_variant = 0;
				component.m_itemData.m_shared.m_ammoType = $"{text}|{rarity}|ShardStone";
				component.m_itemData.m_shared.m_maxStackSize = 100;
				EnsureShardMetadata(component.m_itemData);
				ItemConfig itemConfig = new ItemConfig
				{
					Name = EpicLoot.GetRarityDisplayName(rarity) + " $mod_epicloot_shard_" + text + " $mod_epicloot_assets_shardstone",
					Description = "$mod_epicloot_assets_shardstone_introduce"
				};
				CustomItem customItem2 = new CustomItem(gameObject2, fixReference: false, itemConfig);
				ItemManager.Instance.AddItem(customItem2);
				shardPrefabNames.Add(item);
			}
		}
		ItemManager.OnItemsRegistered += EnableShardItems;
		void EnableShardItems()
		{
			foreach (string item2 in shardPrefabNames)
			{
				GameObject prefab = PrefabManager.Instance.GetPrefab(item2);
				if (prefab == null)
				{
					EpicLoot.LogError("Could not find shardstone prefab '" + item2 + "' to activate.");
				}
				else
				{
					prefab.SetActive(value: true);
					prefab.GetComponent<ItemDrop>().m_itemData.m_dropPrefab = prefab;
				}
			}
		}
	}
}
