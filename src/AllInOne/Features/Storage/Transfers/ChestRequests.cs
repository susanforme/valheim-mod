using HarmonyLib;

namespace AllInOne.MultiUser;

// HarmonyX can still call later prefixes after one cancels an RPC. One entry
// per request decides whether vanilla, sharing or the exclusive lock responds.
[HarmonyPatch]
internal static class ChestRequests
{
	internal static bool CanClaim(ZDO record) => !Blocked(record) && !record.HasOwner();

	// Persistent chests outside the active sectors can retain a departed
	// peer's UID. A slow connection or a missing mod channel is not a departure.
	internal static bool OwnerGone(ZDO record)
	{
		var net = ZNet.instance;
		return net != null && net.IsServer() && record.Persistent && record.HasOwner() &&
			!record.IsOwner() && net.GetPeer(record.GetOwner()) == null;
	}

	// Only check vehicle locks when initiating a chest action. Patching
	// Container.IsInUse with these would block the vehicle's own commit.
	internal static bool Blocked(ZDO record) => record == null || !record.IsValid() ||
		Logistics.LogisticsModule.Reserved(record) || VehicleAccess.Busy(record.m_uid);

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Container), nameof(Container.RPC_RequestOpen))]
	private static bool AllInOne_Open(Container __instance, long uid, long playerID, bool __runOriginal) =>
		__runOriginal && Dispatch(__instance, uid, playerID, "RPC_OpenResponse");

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Container), nameof(Container.RPC_RequestStack))]
	private static bool Stack(Container __instance, long uid, long playerID, bool __runOriginal) =>
		__runOriginal && Dispatch(__instance, uid, playerID, "RPC_StackResponse");

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Container), nameof(Container.RPC_RequestTakeAll))]
	private static bool TakeAll(Container __instance, long uid, long playerID, bool __runOriginal) =>
		__runOriginal && Dispatch(__instance, uid, playerID, "RPC_TakeAllResponse");

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Container), nameof(Container.RPC_TakeAllResponse))]
	private static void TakeAllResponse(Container __instance, ref bool granted)
	{
		if (granted && __instance.m_nview && Blocked(__instance.m_nview.GetZDO())) granted = false;
	}

	private static bool Dispatch(Container box, long sender, long id, string response)
	{
		var view = box.m_nview;
		if (!view || !view.IsValid()) return false;
		if (Blocked(view.GetZDO()))
		{
			if (view.IsOwner()) Deny(view, sender, response, "$aio_chest_busy");
			return false;
		}
		// Tombstones have their own access and escrow reconciliation hooks.
		if (!view.IsOwner() || box.GetComponentInParent<TombStone>() != null) return true;
		// Check the actual RPC sender even if sharing is off. Vanilla checks
		// the claimed player ID only. Automated handoffs have a separate RPC.
		var denial = ContainerInteraction.Denial(box, sender, id);
		if (denial == null && ContainerAccess.AllowsLive(box, id))
			return ChestModule.Grant(box, sender, id, response);
		Deny(view, sender, response, denial ?? "$msg_cantopen");
		return false;
	}

	// Vanilla RPC_OpenResponse(false) always reports another user. Send only
	// the targeted HUD token instead. Peer 0 would broadcast to everyone.
	internal static void Deny(ZNetView view, long sender, string response, string token)
	{
		if (sender == 0) return;
		if (response == nameof(Container.RPC_OpenResponse))
			ZRoutedRpc.instance.InvokeRoutedRPC(sender, "ShowMessage", (int)MessageHud.MessageType.Center, token);
		else
			view.InvokeRPC(sender, response, false);
	}
}
