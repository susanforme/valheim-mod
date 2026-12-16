using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using ImmersiveTrader.Components;
using ImmersiveTrader.Quests;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader;

internal static class RelicItems
{
	private static ConfigEntry<int> _token = null;

	private static ConfigEntry<int> _core = null;

	private static ConfigEntry<int> _shard = null;

	private static readonly Dictionary<string, ItemDrop> Registered = new Dictionary<string, ItemDrop>(StringComparer.OrdinalIgnoreCase);

	internal static void Bind(ConfigFile config)
	{
		_token = FixedSettings.Of("RelicItems", "SilverTokenStackSize", 999);
		_core = FixedSettings.Of("RelicItems", "CoreStackSize", 20);
		_shard = FixedSettings.Of("RelicItems", "ShardStackSize", 50);
		_token.SettingChanged += UpdateStacks;
		_core.SettingChanged += UpdateStacks;
		_shard.SettingChanged += UpdateStacks;
	}

	internal static int MaxStack(RelicDefinition item)
	{
		return RelicCatalog.StackSize(item.Kind, _token.Value, _core.Value, _shard.Value);
	}

	internal static bool IsRegistered(RelicDefinition item)
	{
		return Registered.ContainsKey(item.Id);
	}

	private static void UpdateStacks(object? sender, EventArgs args)
	{
		foreach (RelicDefinition item in RelicCatalog.All)
		{
			if (Registered.TryGetValue(item.Id, out ItemDrop value) && (bool)value)
			{
				value.m_itemData.m_shared.m_maxStackSize = MaxStack(item);
			}
		}
	}

	internal static void Register()
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab("Coins");
		if (!prefab)
		{
			Plugin.Log.LogError("Relics: Coins base prefab missing.");
			return;
		}
		foreach (RelicDefinition item in RelicCatalog.All)
		{
			if (!IsRegistered(item))
			{
				try
				{
					RegisterOne(item, prefab);
				}
				catch (Exception arg)
				{
					Plugin.Log.LogError($"Relic {item.Prefab} failed: {arg}");
				}
			}
		}
		Plugin.Log.LogDebug($"Relic items registered: {Registered.Count}/{RelicCatalog.All.Count}.");
	}

	private static void RegisterOne(RelicDefinition item, GameObject source)
	{
		Sprite sprite = EmbeddedAssets.LoadSprite("IT.QuestIcons." + item.Asset + ".png", item.Prefab + "_icon", TextureWrapMode.Clamp, "Missing relic icon: " + item.Asset, missingIsError: true);
		if (!sprite)
		{
			Sprite[] icons = source.GetComponent<ItemDrop>().m_itemData.m_shared.m_icons;
			sprite = ((icons != null && icons.Length != 0) ? icons[0] : null);
		}
		if (!sprite)
		{
			throw new InvalidOperationException("No inventory icon available.");
		}
		CustomItem customItem = new CustomItem(item.Prefab, source);
		try
		{
			ItemDrop itemDrop = customItem.ItemDrop;
			if (!itemDrop)
			{
				throw new InvalidOperationException("Clone has no ItemDrop.");
			}
			ItemDrop.ItemData.SharedData shared = itemDrop.m_itemData.m_shared;
			shared.m_name = Tr.T(item.Name);
			ref string description = ref shared.m_description;
			string text;
			if (item.Kind != RelicKind.Token)
			{
				text = ((item.Kind == RelicKind.Core) ? Tr.T("An intact runic elemental core.") : Tr.T("Fragments of a runic elemental core."));
			}
			else
			{
				text = Tr.T("A silver token bearing the H emblem.");
			}
			description = text;
			shared.m_icons = new Sprite[1] { sprite };
			shared.m_itemType = ItemDrop.ItemData.ItemType.Material;
			shared.m_maxStackSize = MaxStack(item);
			ref float weight = ref shared.m_weight;
			float num;
			if (item.Kind != RelicKind.Token)
			{
				num = ((item.Kind == RelicKind.Core) ? 1f : 0.2f);
			}
			else
			{
				num = 0.1f;
			}
			weight = num;
			shared.m_value = 0;
			shared.m_maxQuality = 1;
			shared.m_teleportable = true;
			ItemKit.Apply(shared, item.Prefab, ItemRole.Loot);
			shared.m_consumeStatusEffect = null;
			shared.m_equipStatusEffect = null;
			shared.m_setStatusEffect = null;
			itemDrop.m_itemData.m_variant = 0;
			itemDrop.m_itemData.m_quality = 1;
			itemDrop.m_itemData.m_stack = 1;
			PlantModels.HideOriginal(customItem.ItemPrefab);
			GameObject gameObject = GardenVisual.PlaceModel(customItem.ItemPrefab, item.Asset, 1f, Vector3.zero, Vector3.zero);
			if (item.Kind == RelicKind.Core)
			{
				GameObject gameObject2 = new GameObject("attach")
				{
					layer = customItem.ItemPrefab.layer
				};
				gameObject2.transform.SetParent(customItem.ItemPrefab.transform, worldPositionStays: false);
				gameObject.transform.SetParent(gameObject2.transform, worldPositionStays: false);
			}
			Bounds bounds = gameObject.GetComponent<MeshFilter>().sharedMesh.bounds;
			RelicPhysics.Setup(customItem.ItemPrefab, bounds);
			customItem.ItemPrefab.AddComponent<RelicDropWake>();
			ZSyncTransform component = customItem.ItemPrefab.GetComponent<ZSyncTransform>();
			if ((bool)component)
			{
				component.enabled = true;
				component.m_syncPosition = true;
				component.m_syncRotation = true;
				component.m_syncBodyVelocity = true;
			}
			if (item.Kind != RelicKind.Token)
			{
				customItem.ItemPrefab.AddComponent<RelicVfx>().ItemId = item.Id;
			}
			if (!ItemManager.Instance.AddItem(customItem))
			{
				throw new InvalidOperationException("ItemManager rejected the prefab.");
			}
			Registered.Add(item.Id, itemDrop);
		}
		catch
		{
			UnityEngine.Object.DestroyImmediate(customItem.ItemPrefab);
			throw;
		}
	}
}
