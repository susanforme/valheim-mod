using System;
using System.Linq;
using HarmonyLib;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader.Patches;

[HarmonyPatch(typeof(Humanoid), "Pickup", new Type[]
{
	typeof(GameObject),
	typeof(bool),
	typeof(bool)
})]
internal static class ContractPickupLimitPatch
{
	private static float _nextMessage;

	private static bool Prefix(Humanoid __instance, GameObject go, ref bool __result)
	{
		if (!(__instance is Player player) || go == null)
		{
			return true;
		}
		ItemDrop component = go.GetComponent<ItemDrop>();
		if (component == null)
		{
			return true;
		}
		string prefab = Utils.GetPrefabName(go);
		bool flag = prefab.StartsWith("ImmersiveTrader_ContractScroll", StringComparison.Ordinal);
		bool flag2 = !flag && TreasureRegistry.Treasures.Any((TreasureDefinition x) => prefab == "ImmersiveTrader_" + x.Id);
		if (!flag && !flag2)
		{
			return true;
		}
		try
		{
			AccessTools.Method(typeof(ItemDrop), "Load")?.Invoke(component, null);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Could not load dropped trade item metadata: " + ex.Message);
			__result = false;
			return false;
		}
		if (component.m_itemData == null)
		{
			__result = false;
			return false;
		}
		if (!ItemOwnership.IsContractOwner(component.m_itemData, player))
		{
			Block(player, Tr.F("This {0} belongs to {1}.", flag ? "contract" : "shipment", ItemOwnership.OwnerName(component.m_itemData)));
			__result = false;
			return false;
		}
		return true;
	}

	private static void Block(Player player, string message)
	{
		if (!(Time.time < _nextMessage))
		{
			_nextMessage = Time.time + 3f;
			player.Message(MessageHud.MessageType.Center, message);
		}
	}
}
