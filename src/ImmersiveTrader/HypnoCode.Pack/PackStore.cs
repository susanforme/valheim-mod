using System.Runtime.CompilerServices;
using UnityEngine;

namespace HypnoCode.Pack;

internal static class PackStore
{
	private sealed class Limit
	{
		internal float Weight;
	}

	private static readonly ConditionalWeakTable<Inventory, Limit> limits = new ConditionalWeakTable<Inventory, Limit>();

	internal static int Loading;

	internal static void Register(Inventory inventory, float weight)
	{
		if (inventory != null)
		{
			limits.Remove(inventory);
			limits.Add(inventory, new Limit
			{
				Weight = weight
			});
		}
	}

	internal static bool Limited(Inventory inventory, out float weight)
	{
		weight = 0f;
		if (inventory == null || !limits.TryGetValue(inventory, out var value))
		{
			return false;
		}
		weight = value.Weight;
		return true;
	}

	internal static float Carried(Inventory inventory)
	{
		float num = 0f;
		foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
		{
			num += allItem.GetWeight();
		}
		return num;
	}

	internal static bool Fits(Inventory inventory, ItemDrop.ItemData item, int amount)
	{
		if (Loading > 0 || item == null || !Limited(inventory, out var weight) || inventory.ContainsItem(item))
		{
			return true;
		}
		return Carried(inventory) + item.GetWeight(amount) <= weight + 0.001f;
	}

	internal static int Room(Inventory inventory, ItemDrop.ItemData item, int amount)
	{
		if (Fits(inventory, item, amount))
		{
			return amount;
		}
		Limited(inventory, out var weight);
		float weight2 = item.GetWeight(1);
		if (!(weight2 <= 0f))
		{
			return Mathf.Max(0, Mathf.Min(amount, Mathf.FloorToInt((weight + 0.001f - Carried(inventory)) / weight2)));
		}
		return amount;
	}

	internal static void Refuse()
	{
		if (Player.m_localPlayer != null)
		{
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$td_juki_tooheavy");
		}
	}
}
