using EpicLoot;
using EpicLoot.ShardStones;
using UnityEngine;

namespace EpicLoot_UnityLib;

public class StashItemKind
{
	public string PrefabName;

	public string SharedName;

	public GameObject Prefab;

	public StashKind Kind;

	public string Family;

	public ItemRarity Rarity;

	public ShardType Color;

	public ItemDrop.ItemData CreateItem(int stack)
	{
		ItemDrop.ItemData itemData = LootRoller.CreateLootItemData(Prefab);
		itemData.m_stack = stack;
		return itemData;
	}
}
