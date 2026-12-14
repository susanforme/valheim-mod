using UnityEngine;

namespace AllInOne.Angling;

public static class Loot
{
	public static Vector3 DropSpot(Player player)
	{
		return player.transform.position + player.transform.forward * 2f + Vector3.up;
	}

	public static void Give(Player player, GameObject prefab, int amount)
	{
		if (!(prefab == null) && amount > 0 && (!player.GetInventory().CanAddItem(prefab, amount) || !player.GetInventory().AddItem(prefab, amount)))
		{
			Object.Instantiate(prefab, DropSpot(player), Quaternion.Euler(0f, Random.Range(0, 360), 0f)).GetComponent<ItemDrop>()?.SetStack(amount);
			player.Message(MessageHud.MessageType.TopLeft, Localization.instance.Localize("$inventory_full"));
		}
	}
}
