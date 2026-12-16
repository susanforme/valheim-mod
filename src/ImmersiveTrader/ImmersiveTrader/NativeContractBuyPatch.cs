using HarmonyLib;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(StoreGui), "BuySelectedItem")]
internal static class NativeContractBuyPatch
{
	private static bool Prefix(StoreGui __instance)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return true;
		}
		if (!(AccessTools.Field(typeof(StoreGui), "m_selectedItem")?.GetValue(__instance) is Trader.TradeItem item))
		{
			return true;
		}
		return !NativeContractBridge.TryHandle(localPlayer, item);
	}
}
