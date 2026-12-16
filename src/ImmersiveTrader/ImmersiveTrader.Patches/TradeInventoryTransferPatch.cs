using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace ImmersiveTrader.Patches;

[HarmonyPatch]
internal static class TradeInventoryTransferPatch
{
	private static IEnumerable<MethodBase> TargetMethods()
	{
		return from m in AccessTools.GetDeclaredMethods(typeof(Inventory))
			where (m.Name == "AddItem" || m.Name == "CanAddItem") && m.ReturnType == typeof(bool) && m.GetParameters().Length != 0 && m.GetParameters()[0].ParameterType == typeof(ItemDrop.ItemData)
			select m;
	}

	private static bool Prefix(Inventory __instance, ItemDrop.ItemData __0, ref bool __result)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || __instance != localPlayer.GetInventory() || __0 == null)
		{
			return true;
		}
		if ((!((__0.m_dropPrefab != null) ? __0.m_dropPrefab.name.Replace("(Clone)", "") : string.Empty).StartsWith("ImmersiveTrader_ContractScroll", StringComparison.Ordinal) && !InventoryTreasureService.TryGetTreasureId(__0, out string _)) || ItemOwnership.Owner(__0) == localPlayer.GetPlayerID())
		{
			return true;
		}
		if (ItemOwnership.Owner(__0) == 0L && __0.m_customData.Count == 0)
		{
			return true;
		}
		__result = false;
		return false;
	}
}
