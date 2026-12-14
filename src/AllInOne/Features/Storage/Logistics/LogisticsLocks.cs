using HarmonyLib;

namespace AllInOne.Logistics;

[HarmonyPatch]
internal static class LogisticsLocks
{
	[HarmonyPostfix, HarmonyPatch(typeof(Container), nameof(Container.IsInUse))]
	private static void InUse(Container __instance, ref bool __result)
	{
		if (!__result && __instance.m_nview && LogisticsModule.Reserved(__instance.m_nview.GetZDO())) __result = true;
	}

	[HarmonyPrefix, HarmonyPatch(typeof(ItemDrop), nameof(ItemDrop.Pickup))]
	private static bool Pickup(ItemDrop __instance) => !__instance.m_nview ||
		!LogisticsModule.Reserved(__instance.m_nview.GetZDO());

	[HarmonyPrefix, HarmonyPatch(typeof(ItemDrop), nameof(ItemDrop.RPC_RequestOwn))]
	private static bool OwnershipRequest(ItemDrop __instance) => Pickup(__instance);

	[HarmonyPrefix, HarmonyPatch(typeof(ItemDrop), nameof(ItemDrop.TimedDestruction))]
	private static bool Expiry(ItemDrop __instance) => Pickup(__instance);

	[HarmonyPrefix, HarmonyPatch(typeof(ItemDrop), nameof(ItemDrop.AutoStackItems))]
	private static bool AutoStack(ItemDrop __instance) => !LogisticsAuthority.ReservedDropNear(__instance.transform.position);

	[HarmonyPostfix, HarmonyPatch(typeof(ItemDrop), nameof(ItemDrop.CanPickup))]
	private static void CanPickup(ItemDrop __instance, ref bool __result)
	{
		if (__result && __instance.m_nview && LogisticsModule.Reserved(__instance.m_nview.GetZDO())) __result = false;
	}

	[HarmonyPrefix, HarmonyPatch(typeof(ZNetView), nameof(ZNetView.ClaimOwnership))]
	private static bool CanClaim(ZNetView __instance) => !LogisticsModule.Reserved(__instance.GetZDO());

	[HarmonyPrefix, HarmonyPatch(typeof(WearNTear), nameof(WearNTear.RPC_Remove))]
	private static bool Remove(WearNTear __instance) => !__instance.m_nview ||
		!LogisticsModule.Reserved(__instance.m_nview.GetZDO());
}
