using System;
using System.Collections.Generic;
using System.Linq;
using Common;
using EpicLoot.Crafting;

namespace EpicLoot.Adventure.Feature;

public class SecretStashAdventureFeature : AdventureFeature
{
	public override int RefreshInterval => AdventureDataManager.Config.SecretStash.RefreshInterval;

	public List<SecretStashItemInfo> GetSecretStashItems()
	{
		Player player = Player.m_localPlayer;
		if (player == null || AdventureDataManager.Config == null)
		{
			return new List<SecretStashItemInfo>();
		}
		Random random = GetRandom();
		List<SecretStashItemInfo> list = new List<SecretStashItemInfo>();
		List<SecretStashItemInfo> list2 = AdventureFeature.CollectItems(AdventureDataManager.Config.SecretStash.Materials, (SecretStashItemConfig x) => x.Item, (ItemDrop.ItemData x) => x.IsMagic() || x.IsMagicCraftingMaterial() || x.IsRunestone());
		MultiValueDictionary<ItemRarity, SecretStashItemInfo> availableMaterials = new MultiValueDictionary<ItemRarity, SecretStashItemInfo>();
		list2.ForEach((SecretStashItemInfo x) =>
		{
			availableMaterials.Add(x.Item.GetRarity(), x);
		});
		foreach (ItemRarity value in Enum.GetValues(typeof(ItemRarity)))
		{
			List<SecretStashItemInfo> list3 = availableMaterials.GetValues(value, returnEmptySet: true).ToList();
			List<int> rollsPerRarity = AdventureDataManager.Config.SecretStash.RollsPerRarity;
			if ((int)value < rollsPerRarity.Count)
			{
				int n = rollsPerRarity[(int)value];
				AdventureFeature.RollOnListNTimesUnique(random, list3, n, list);
			}
		}
		list.RemoveAll((SecretStashItemInfo result) => (result.Item.IsMagicCraftingMaterial() || result.Item.IsRunestone()) && !player.m_knownMaterial.Contains(result.Item.m_shared.m_name));
		List<SecretStashItemInfo> list4 = AdventureFeature.CollectItems(AdventureDataManager.Config.SecretStash.RandomItems, (SecretStashItemConfig x) => x.Item, (ItemDrop.ItemData x) => !LootDenyList.ManualOnly(x.m_dropPrefab?.name) && player.m_knownMaterial.Contains(x.m_shared.m_name));
		List<SecretStashItemInfo> results = new List<SecretStashItemInfo>();
		AdventureFeature.RollOnListNTimes(random, list4, AdventureDataManager.Config.SecretStash.RandomItemsCount, out results);
		list.AddRange(results);
		List<SecretStashItemInfo> collection = AdventureFeature.CollectItems(AdventureDataManager.Config.SecretStash.OtherItems);
		list.AddRange(collection);
		return AdventureFeature.SortListByRarity(list);
	}

	public List<SecretStashItemInfo> GetForestTokenItems()
	{
		Player player = Player.m_localPlayer;
		if (player == null || AdventureDataManager.Config == null)
		{
			return new List<SecretStashItemInfo>();
		}
		return AdventureFeature.CollectItems(AdventureDataManager.Config.TreasureMap.SaleItems, (SecretStashItemConfig x) => x.Item, (ItemDrop.ItemData x) => player.m_knownMaterial.Contains(x.m_shared.m_name));
	}
}
