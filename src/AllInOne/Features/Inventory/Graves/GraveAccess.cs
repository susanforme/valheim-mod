using HarmonyLib;

namespace AllInOne.InventoryFeatures;

internal static partial class DeferredTombstone
{
	[HarmonyPatch]
	internal static class GraveAccess
	{
		// The current owner reconciles the payload before vanilla transfers ownership or
		// MultiUserChest grants shared access. A response alone never grants write authority.
		[HarmonyPrefix, HarmonyPriority(Priority.First + 100), HarmonyPatch(typeof(Container), nameof(Container.RPC_RequestOpen))]
		private static bool Open(Container __instance, long uid, long playerID, bool __runOriginal) =>
			__runOriginal && PrepareGrave(__instance, uid, playerID, nameof(Container.RPC_OpenResponse));

		[HarmonyPrefix, HarmonyPriority(Priority.First + 100), HarmonyPatch(typeof(Container), nameof(Container.RPC_RequestTakeAll))]
		private static bool TakeAll(Container __instance, long uid, long playerID, bool __runOriginal) =>
			__runOriginal && PrepareGrave(__instance, uid, playerID, nameof(Container.RPC_TakeAllResponse));

		[HarmonyPrefix, HarmonyPriority(Priority.First + 100), HarmonyPatch(typeof(Container), nameof(Container.RPC_RequestStack))]
		private static bool Stack(Container __instance, long uid, long playerID, bool __runOriginal) =>
			__runOriginal && PrepareGrave(__instance, uid, playerID, nameof(Container.RPC_StackResponse), false);

		private static bool PrepareGrave(Container box, long sender, long playerId, string response, bool restore = true)
		{
			var view = box.m_nview;
			if (!view || !view.IsValid() || !view.IsOwner()) return true;
			var grave = box.GetComponentInParent<TombStone>();
			if (!grave) return true;
			if (!AllInOne.ContainerInteraction.InReach(box, sender, playerId) || !box.CheckAccess(playerId))
			{
				view.InvokeRPC(sender, response, false);
				return false;
			}
			if (restore && !box.IsInUse() && HasPayload(grave) && MaterializeAvailable(grave) > 0 && sender != ZNet.GetUID())
				ZDOMan.instance.ForceSendZDO(sender, view.GetZDO().m_uid);
			return true;
		}
	}
}
