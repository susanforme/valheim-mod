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

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Container), nameof(Container.RPC_RequestOpen))]
	private static bool Open(Container __instance, long uid) => ReleaseResponse(__instance, uid, "RPC_OpenResponse");

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Container), nameof(Container.RPC_RequestStack))]
	private static bool Stack(Container __instance, long uid) => ReleaseResponse(__instance, uid, "RPC_StackResponse");

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Container), nameof(Container.RPC_RequestTakeAll))]
	private static bool TakeAll(Container __instance, long uid) => ReleaseResponse(__instance, uid, "RPC_TakeAllResponse");

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Container), nameof(Container.RPC_TakeAllResponse))]
	private static void TakeAllResponse(Container __instance, ref bool granted)
	{
		if (granted && __instance.m_nview && LogisticsModule.Reserved(__instance.m_nview.GetZDO())) granted = false;
	}

	private static bool ReleaseResponse(Container box, long sender, string response)
	{
		if (!box.m_nview || !LogisticsModule.Reserved(box.m_nview.GetZDO())) return true;
		if (box.m_nview.IsOwner()) box.m_nview.InvokeRPC(sender, response, false);
		return false;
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
