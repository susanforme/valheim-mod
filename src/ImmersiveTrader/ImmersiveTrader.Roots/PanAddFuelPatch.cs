using HarmonyLib;

namespace ImmersiveTrader.Roots;

[HarmonyPatch(typeof(Smelter), "OnAddFuel")]
internal static class PanAddFuelPatch
{
	private static bool Prefix(Smelter __instance, Humanoid __1, ItemDrop.ItemData __2, ref bool __result)
	{
		if (!PanMachine.Is(__instance))
		{
			return true;
		}
		Inventory inventory = __1.GetInventory();
		ZNetView component = __instance.GetComponent<ZNetView>();
		if (component.GetZDO().GetFloat(ZDOVars.s_fuel) > (float)(__instance.m_maxFuel - 1))
		{
			__1.Message(MessageHud.MessageType.Center, "$msg_itsfull");
			__result = false;
			return false;
		}
		ItemDrop.ItemData itemData = __2;
		if (itemData != null && !PanMachine.IsFuel(Processing.PrefabName(itemData)))
		{
			__1.Message(MessageHud.MessageType.Center, "$msg_wrongitem");
			__result = false;
			return false;
		}
		if (itemData == null)
		{
			foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
			{
				if (PanMachine.IsFuel(Processing.PrefabName(allItem)))
				{
					itemData = allItem;
					break;
				}
			}
		}
		if (itemData == null)
		{
			__1.Message(MessageHud.MessageType.Center, "$msg_donthaveany Wood");
			__result = false;
			return false;
		}
		__1.Message(MessageHud.MessageType.Center, "$msg_added " + itemData.m_shared.m_name);
		inventory.RemoveItem(itemData, 1);
		component.InvokeRPC("RPC_AddFuel");
		__result = true;
		return false;
	}
}
