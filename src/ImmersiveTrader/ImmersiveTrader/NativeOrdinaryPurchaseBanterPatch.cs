using System.Linq;
using HarmonyLib;
using ImmersiveTrader.Components;
using ImmersiveTrader.Models;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(StoreGui), "BuySelectedItem")]
internal static class NativeOrdinaryPurchaseBanterPatch
{
	private static bool Prefix(StoreGui __instance, out int __state)
	{
		__state = -1;
		if (!(AccessTools.Field(typeof(StoreGui), "m_selectedItem")?.GetValue(__instance) is Trader.TradeItem tradeItem) || NativeCargoBridge.IsCargo(tradeItem) || NativeContractBridge.IsContract(tradeItem) || NativeTraderWindow.ActiveNpc == null)
		{
			return true;
		}
		if (!NativeTraderWindow.TryGetOrdinarySale(tradeItem, out TraderOfferDefinition offer))
		{
			return true;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return false;
		}
		string text = RefusalReason.Progress(localPlayer, offer);
		if (text.Length == 0)
		{
			text = RefusalReason.Reputation(TraderReputation.GetLevel(localPlayer, offer.TraderId), offer);
		}
		if (text.Length > 0)
		{
			string text2 = ((offer.TraderId == "legendary_mieteg") ? "???" : (TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == offer.TraderId)?.Name ?? offer.TraderId));
			localPlayer.Message(MessageHud.MessageType.Center, text2 + ": " + text);
			return false;
		}
		__state = CountCarried(tradeItem);
		return true;
	}

	private static void Postfix(StoreGui __instance, int __state)
	{
		if (__state >= 0 && AccessTools.Field(typeof(StoreGui), "m_selectedItem")?.GetValue(__instance) is Trader.TradeItem tradeItem && !NativeCargoBridge.IsCargo(tradeItem) && !NativeContractBridge.IsContract(tradeItem) && CountCarried(tradeItem) > __state)
		{
			TraderBanter.PurchaseAtShop();
		}
	}

	private static int CountCarried(Trader.TradeItem row)
	{
		Player localPlayer = Player.m_localPlayer;
		string prefabName = row.m_prefab?.gameObject.name;
		if (localPlayer == null || prefabName == null)
		{
			return 0;
		}
		return (from item in localPlayer.GetInventory().GetAllItems()
			where item.m_dropPrefab != null && item.m_dropPrefab.name.StartsWith(prefabName)
			select item).Sum((ItemDrop.ItemData item) => item.m_stack);
	}
}
