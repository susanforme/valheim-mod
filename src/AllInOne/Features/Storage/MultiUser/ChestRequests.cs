using HarmonyLib;

namespace AllInOne.MultiUser;

// HarmonyX can still call later prefixes after one cancels an RPC. One entry
// per request decides whether vanilla, sharing or the exclusive lock responds.
[HarmonyPatch]
internal static class ChestRequests
{
	internal static bool CanClaim(ZDO record) => !Blocked(record) && !record.HasOwner();

	// Only check vehicle locks when initiating a chest action. Patching
	// Container.IsInUse with these would block the vehicle's own commit.
	internal static bool Blocked(ZDO record) => record == null || !record.IsValid() ||
		Logistics.LogisticsModule.Reserved(record) || VehicleAccess.Busy(record.m_uid);

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Container), nameof(Container.RPC_RequestOpen))]
	private static bool Open(Container __instance, long uid, long playerID, bool __runOriginal) =>
		__runOriginal && Available(__instance, uid, "RPC_OpenResponse") &&
		ChestModule.Grant(__instance, uid, playerID, "RPC_OpenResponse");

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Container), nameof(Container.RPC_RequestStack))]
	private static bool Stack(Container __instance, long uid, long playerID, bool __runOriginal) =>
		__runOriginal && Available(__instance, uid, "RPC_StackResponse") &&
		ChestModule.Grant(__instance, uid, playerID, "RPC_StackResponse");

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Container), nameof(Container.RPC_RequestTakeAll))]
	private static bool TakeAll(Container __instance, long uid, bool __runOriginal) =>
		__runOriginal && Available(__instance, uid, "RPC_TakeAllResponse");

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Container), nameof(Container.RPC_TakeAllResponse))]
	private static void TakeAllResponse(Container __instance, ref bool granted)
	{
		if (granted && __instance.m_nview && Blocked(__instance.m_nview.GetZDO())) granted = false;
	}

	private static bool Available(Container box, long sender, string response)
	{
		var view = box.m_nview;
		if (!view || !view.IsValid() || !Blocked(view.GetZDO())) return true;
		if (view.IsOwner()) view.InvokeRPC(sender, response, false);
		return false;
	}
}
