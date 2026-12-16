using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ImmersiveTrader;

internal static class ValuableReward
{
	private static readonly (string Prefab, float Share)[] Mix = new (string, float)[3]
	{
		("SilverNecklace", 0.5f),
		("Ruby", 0.3f),
		("AmberPearl", 1f)
	};

	internal static List<(GameObject Prefab, int Amount)> Plan(int value)
	{
		List<(GameObject, int)> list = new List<(GameObject, int)>();
		int num = value;
		(string, float)[] mix = Mix;
		for (int i = 0; i < mix.Length; i++)
		{
			(string, float) tuple = mix[i];
			string item = tuple.Item1;
			float item2 = tuple.Item2;
			GameObject gameObject = ObjectDB.instance?.GetItemPrefab(item);
			int valueOrDefault = (gameObject?.GetComponent<ItemDrop>()?.m_itemData?.m_shared?.m_value).GetValueOrDefault();
			if (!(gameObject == null) && valueOrDefault > 0)
			{
				int num2 = Mathf.FloorToInt(Mathf.Min(num, (float)value * item2) / (float)valueOrDefault);
				if (num2 > 0)
				{
					list.Add((gameObject, num2));
					num -= num2 * valueOrDefault;
				}
			}
		}
		GameObject gameObject2 = ObjectDB.instance?.GetItemPrefab("Coins");
		if (num > 0 && gameObject2 != null)
		{
			list.Add((gameObject2, num));
		}
		return list;
	}

	internal static bool Fits(Player player, int value)
	{
		int num = Plan(value).Sum(((GameObject Prefab, int Amount) p) =>
		{
			int num2 = Mathf.Max(1, p.Prefab.GetComponent<ItemDrop>()?.m_itemData?.m_shared?.m_maxStackSize ?? 1);
			return Mathf.CeilToInt((float)p.Amount / (float)num2);
		});
		return player.GetInventory().GetEmptySlots() >= num;
	}

	internal static string Grant(Player player, int value)
	{
		List<string> list = new List<string>();
		foreach (var (gameObject, num) in Plan(value))
		{
			player.GetInventory().AddItem(gameObject, num);
			list.Add($"{num} {gameObject.GetComponent<ItemDrop>()?.m_itemData?.m_shared?.m_name ?? gameObject.name}");
		}
		return string.Join(", ", list);
	}
}
