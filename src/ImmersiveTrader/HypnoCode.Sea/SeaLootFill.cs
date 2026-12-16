using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Sea;

public sealed class SeaLootFill : MonoBehaviour
{
	internal int Tier = 1;

	internal string[] Maybe;

	private float at;

	private ZNetView view;

	private Container container;

	private void Awake()
	{
		view = GetComponent<ZNetView>();
		container = GetComponent<Container>() ?? GetComponentInChildren<Container>();
		at = Time.time + 0.7f;
	}

	private void Update()
	{
		if (Time.time < at)
		{
			return;
		}
		if (view == null || !view.IsValid() || container == null || !view.IsOwner())
		{
			Object.Destroy(this);
			return;
		}
		ZDO zDO = view.GetZDO();
		if (zDO.GetInt(SeaNames.Key("filled")) == 1)
		{
			Object.Destroy(this);
			return;
		}
		zDO.Set(SeaNames.Key("filled"), 1);
		Inventory inventory = container.GetInventory();
		foreach (ItemDrop.ItemData item in new List<ItemDrop.ItemData>(inventory.GetAllItems()))
		{
			inventory.RemoveItem(item);
		}
		ZNetScene instance = ZNetScene.instance;
		TierDef tierDef = SeaTiers.Of(Tier);
		Put(inventory, instance, "Coins", Random.Range(tierDef.CoinMin, tierDef.CoinMax + 1));
		Put(inventory, instance, "Amber", Random.Range(2, 6));
		if (Tier >= 2)
		{
			Put(inventory, instance, "AmberPearl", Random.Range(1, 5));
		}
		if (Tier >= 2)
		{
			Put(inventory, instance, "Ruby", Random.Range(1, 4));
		}
		string[] spoils = tierDef.Spoils;
		for (int i = 0; i < spoils.Length; i++)
		{
			string[] array = spoils[i].Split(':');
			if (array.Length == 3 && int.TryParse(array[1], out var result) && int.TryParse(array[2], out var result2))
			{
				Put(inventory, instance, array[0], Random.Range(result, result2 + 1));
			}
		}
		if (Maybe != null)
		{
			spoils = Maybe;
			for (int i = 0; i < spoils.Length; i++)
			{
				string[] array2 = spoils[i].Split(':');
				if (array2.Length == 4 && int.TryParse(array2[1], out var result3) && int.TryParse(array2[2], out var result4) && int.TryParse(array2[3], out var result5) && Random.value * 100f < (float)result5)
				{
					Put(inventory, instance, array2[0], Random.Range(result3, result4 + 1));
				}
			}
		}
		if (Tier >= 2)
		{
			string text = SeaScrolls.Draw();
			if (text != null)
			{
				Put(inventory, instance, text, 1);
			}
		}
		Object.Destroy(this);
	}

	private static void Put(Inventory inventory, ZNetScene scene, string prefab, int amount)
	{
		GameObject prefab2 = scene.GetPrefab(prefab);
		if (!(prefab2 == null) && !(prefab2.GetComponent<ItemDrop>() == null))
		{
			ItemDrop.ItemData itemData = prefab2.GetComponent<ItemDrop>().m_itemData.Clone();
			itemData.m_dropPrefab = prefab2;
			itemData.m_stack = Mathf.Min(amount, itemData.m_shared.m_maxStackSize);
			inventory.AddItem(itemData);
		}
	}
}
