using System;
using System.Collections.Generic;
using System.Linq;
using AdventureBackpacks.API;
using AdventureBackpacks.Assets.Items;
using AdventureBackpacks.Assets.Items.BackpackItems;
using BepInEx.Configuration;
using UnityEngine;
using Vapok.Common.Abstractions;
using Vapok.Common.Managers.Configuration;

namespace AdventureBackpacks.Assets.Factories;

internal class BackpackFactory : AssetFactory
{
	private static HashSet<BackpackItem> _backpackItems = new HashSet<BackpackItem>();

	private static readonly HashSet<string> _backpackPrefabNames = new HashSet<string>();

	private static readonly HashSet<GameObject> _backpackPrefabObjects = new HashSet<GameObject>();

	private static bool _initialized;

	private static List<ABAPI.BackpackDefinition> _externalBackpacks = new List<ABAPI.BackpackDefinition>();

	internal static IEnumerable<BackpackItem> BackpackItems => _backpackItems;

	public static bool IsBackpackPrefab(GameObject prefab)
	{
		if (prefab == null)
		{
			return false;
		}
		if (_backpackPrefabObjects.Contains(prefab))
		{
			return true;
		}
		EnsurePrefabNamesLoaded();
		string name = prefab.name;
		if (_backpackPrefabNames.Contains(name))
		{
			_backpackPrefabObjects.Add(prefab);
			return true;
		}
		return false;
	}

	private static void EnsurePrefabNamesLoaded()
	{
		if (_backpackPrefabNames.Count != 0 || _backpackItems.Count <= 0)
		{
			return;
		}
		foreach (BackpackItem backpackItem in _backpackItems)
		{
			if (!string.IsNullOrEmpty(backpackItem.PrefabName))
			{
				_backpackPrefabNames.Add(backpackItem.PrefabName);
			}
			if (backpackItem.Item != null && backpackItem.Item.Prefab != null)
			{
				_backpackPrefabObjects.Add(backpackItem.Item.Prefab);
			}
		}
	}

	internal BackpackFactory(ILogIt logger, ConfigSyncBase configSync)
		: base(logger, configSync)
	{
		if (!_initialized)
		{
			BackpackItem.SetConfig(configSync);
			BackpackItem.SetLogger(logger);
			_initialized = true;
		}
	}

	public static void RegisterExternalBackpack(ABAPI.BackpackDefinition backpackDefinition)
	{
		_externalBackpacks.Add(backpackDefinition);
	}

	private string ResolveModelBundle(string baseBundleName, string itemName, out ConfigEntry<ModelStyle> styleEntry, out ConfigEntry<string> texturePackEntry)
	{
		string text = "Backpack: " + itemName;
		string englishSection = BackpackItem.SafeGetTranslation("English", text) ?? text;
		string text2 = ((Localization.instance != null) ? Localization.instance.Localize(text) : text);
		if (string.IsNullOrEmpty(text2))
		{
			text2 = text;
		}
		ConfigEntry<ModelStyle> modelStyle = null;
		ConfigSyncBase.UnsyncedConfig(englishSection, "Model Style", ModelStyle.Modern, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Category = text2,
			Order = 20,
			DispName = "Model Style (Requires Game Restart)"
		}), ref modelStyle);
		if (modelStyle != null)
		{
			modelStyle.SettingChanged += delegate
			{
				AdventureBackpacks.Log?.Message($"Model Style changed for '{englishSection}' to {modelStyle.Value}. A game restart is required for changes to take effect.");
				if (Player.m_localPlayer != null)
				{
					Player.m_localPlayer.Message(MessageHud.MessageType.Center, Loc.T("AdventureBackpacks.restart"));
				}
			};
		}
		styleEntry = modelStyle;
		ModelStyle modelStyle2 = ((modelStyle != null) ? modelStyle.Value : ModelStyle.Modern);
		ModelStyle modelStyle3 = VisualPackRegistry.ResolveEffectiveStyle(baseBundleName, modelStyle2);
		if (modelStyle3 != modelStyle2)
		{
			AdventureBackpacks.Log?.Message($"[AdventureBackpacks] '{englishSection}' has no {modelStyle2} model; falling back to {modelStyle3}.");
		}
		string[] availablePacksFor = VisualPackRegistry.GetAvailablePacksFor(baseBundleName, modelStyle3);
		string defaultPackFor = VisualPackRegistry.GetDefaultPackFor(baseBundleName, modelStyle3);
		ConfigEntry<string> texturePack = null;
		ConfigSyncBase.UnsyncedConfig(englishSection, "Texture Pack", defaultPackFor, new ConfigDescription(string.Empty, new AcceptableValueList<string>(availablePacksFor), new ConfigurationManagerAttributes
		{
			Category = text2,
			Order = 19,
			DispName = "Texture Pack (Requires Game Restart)"
		}), ref texturePack);
		if (texturePack != null)
		{
			texturePack.SettingChanged += delegate
			{
				AdventureBackpacks.Log?.Message("Texture Pack changed for '" + englishSection + "' to '" + texturePack.Value + "'. A game restart is required for changes to take effect.");
				if (Player.m_localPlayer != null)
				{
					Player.m_localPlayer.Message(MessageHud.MessageType.Center, Loc.T("AdventureBackpacks.restart"));
				}
			};
		}
		texturePackEntry = texturePack;
		string text3 = texturePack?.Value ?? "Native";
		string text4 = VisualPackRegistry.ResolveBundle(text3, baseBundleName, modelStyle3);
		if (!string.Equals(text3, "Native", StringComparison.OrdinalIgnoreCase))
		{
			AdventureBackpacks.Log?.Message("[AdventureBackpacks] '" + itemName + "' using texture pack '" + text3 + "' (" + text4 + ")");
		}
		return text4;
	}

	private T CreateBackpack<T>(string baseBundleName, string prefabName, string itemName, Func<string, string, string, T> factory) where T : BackpackItem
	{
		ConfigEntry<ModelStyle> styleEntry;
		ConfigEntry<string> texturePackEntry;
		string arg = ResolveModelBundle(baseBundleName, itemName, out styleEntry, out texturePackEntry);
		T val = factory(arg, prefabName, itemName);
		val.ModelStyle = styleEntry;
		val.TexturePack = texturePackEntry;
		return val;
	}

	internal override void CreateAssets()
	{
		_backpackItems.Add(CreateBackpack("backpack_meadows", "BackpackMeadows", "$vapok_mod_item_backpack_meadows", (string bundle, string prefab, string itemName) => new BackpackMeadows(bundle, prefab, itemName)));
		_backpackItems.Add(CreateBackpack("backpack_black_forest", "BackpackBlackForest", "$vapok_mod_item_backpack_blackforest", (string bundle, string prefab, string itemName) => new BackpackBlackForest(bundle, prefab, itemName)));
		_backpackItems.Add(CreateBackpack("backpack_swamp", "BackpackSwamp", "$vapok_mod_item_backpack_swamp", (string bundle, string prefab, string itemName) => new BackpackSwamp(bundle, prefab, itemName)));
		_backpackItems.Add(CreateBackpack("backpack_mountains", "BackpackMountains", "$vapok_mod_item_backpack_mountains", (string bundle, string prefab, string itemName) => new BackpackMountains(bundle, prefab, itemName)));
		_backpackItems.Add(CreateBackpack("backpack_plains", "BackpackPlains", "$vapok_mod_item_backpack_plains", (string bundle, string prefab, string itemName) => new BackpackPlains(bundle, prefab, itemName)));
		_backpackItems.Add(CreateBackpack("backpack_mistlands", "BackpackMistlands", "$vapok_mod_item_backpack_mistlands", (string bundle, string prefab, string itemName) => new BackpackMistlands(bundle, prefab, itemName)));
		_backpackItems.Add(CreateBackpack("backpack_ashlands", "BackpackAshlands", "$vapok_mod_item_backpack_ashlands", (string bundle, string prefab, string itemName) => new BackpackAshlands(bundle, prefab, itemName)));
		_backpackItems.Add(CreateBackpack("backpack_deepnorth", "BackpackDeepNorth", "$vapok_mod_item_backpack_deepnorth", (string bundle, string prefab, string itemName) => new BackpackDeepNorth(bundle, prefab, itemName)));
		_backpackItems.Add(new LegacyIronBackpack("vapokbackpacks", "CapeIronBackpack", "$vapok_mod_item_rugged_backpack"));
		_backpackItems.Add(new LegacySilverBackpack("vapokbackpacks", "CapeSilverBackpack", "$vapok_mod_item_arctic_backpack"));
		foreach (ABAPI.BackpackDefinition backpackDefinition in _externalBackpacks)
		{
			if (_backpackItems.Any((BackpackItem x) => x.ItemName.Equals(backpackDefinition.ItemName)))
			{
				break;
			}
			ExternalBackpack item = ((backpackDefinition.BackPackGo != null) ? new ExternalBackpack(backpackDefinition, backpackDefinition.BackPackGo) : new ExternalBackpack(backpackDefinition));
			_backpackItems.Add(item);
		}
	}

	internal static List<string> BackpackTypes()
	{
		return BackpackItems.Select((BackpackItem x) => x.ItemName).ToList();
	}

	internal static void ApplyUpgraderResources(ObjectDB objectDB)
	{
		if (objectDB == null || objectDB.m_recipes == null)
		{
			return;
		}
		foreach (BackpackItem backpack in _backpackItems)
		{
			if (backpack.UpgraderIngredients.Count == 0)
			{
				continue;
			}
			foreach (Recipe item in AllInOne.CommunityPatch.RecipeIndex.Output(objectDB, backpack.ItemName))
			{
				if (!item || !item.m_item || item.m_item.gameObject.name != backpack.PrefabName) continue;
				List<Piece.Requirement> list = item.m_resources.ToList();
				bool flag = false;
				foreach (KeyValuePair<string, int> upgraderIng in backpack.UpgraderIngredients)
				{
					if (list.Any((Piece.Requirement x) => x.m_resItem != null && x.m_resItem.gameObject.name.Equals(upgraderIng.Key) && x.m_upgraderResource))
					{
						continue;
					}
					GameObject itemPrefab = objectDB.GetItemPrefab(upgraderIng.Key);
					if (!(itemPrefab == null))
					{
						ItemDrop component = itemPrefab.GetComponent<ItemDrop>();
						if (!(component == null))
						{
							list.Add(new Piece.Requirement
							{
								m_resItem = component,
								m_amount = upgraderIng.Value,
								m_upgraderResource = true,
								m_amountPerLevel = 0,
								m_recover = false
							});
							flag = true;
						}
					}
				}
				if (flag)
				{
					item.m_resources = list.ToArray();
					AllInOne.CommunityPatch.RecipeIndex.ResourcesChanged();
				}
			}
		}
	}
}
