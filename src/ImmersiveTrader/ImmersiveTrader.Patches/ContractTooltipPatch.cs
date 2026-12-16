using System;
using HarmonyLib;

namespace ImmersiveTrader.Patches;

[HarmonyPatch(typeof(ItemDrop.ItemData), "GetTooltip", new Type[]
{
	typeof(ItemDrop.ItemData),
	typeof(int),
	typeof(bool),
	typeof(float),
	typeof(int),
	typeof(bool)
})]
internal static class ContractTooltipPatch
{
	private static void Postfix(ItemDrop.ItemData item, bool crafting, bool appending, ref string __result)
	{
		if ((item == null) | crafting | appending)
		{
			return;
		}
		try
		{
			string progressText = ContractMetadata.GetProgressText(item);
			if (!string.IsNullOrEmpty(progressText))
			{
				__result = __result + "\n\n" + progressText;
				__result += ((ItemOwnership.Owner(item) != 0L) ? Tr.F("\nOwner: <color=yellow>{0}</color>\nOnly the buyer can pick up, progress or redeem this contract. A cancelled order cannot be redeemed.", ItemOwnership.OwnerName(item)) : Tr.T("\nOwner unknown: this old/unstamped contract cannot be picked up, progressed or redeemed."));
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Contract tooltip failed: " + ex.Message);
		}
	}
}
