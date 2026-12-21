using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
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

	[HarmonyPostfix, HarmonyPatch(typeof(ItemDrop), nameof(ItemDrop.OnPlayerDrop))]
	private static void PlayerDrop(ItemDrop __instance) => GroundStorage.MarkPlayerDrop(__instance);

	[HarmonyPrefix, HarmonyPatch(typeof(ItemDrop), nameof(ItemDrop.AutoStackItems))]
	private static bool AutoStack(ItemDrop __instance) => !GroundStorage.WaitingForPlayerPickup(__instance) &&
		!LogisticsAuthority.ReservedDropNear(__instance.transform.position);

	// The receiving stack keeps its own spawn time and player-drop flag. Never
	// let natural loot inherit that flag or absorb food thrown for taming.
	[HarmonyTranspiler, HarmonyPatch(typeof(ItemDrop), nameof(ItemDrop.AutoStackItems))]
	private static IEnumerable<CodeInstruction> AllInOne_StackCandidates(IEnumerable<CodeInstruction> instructions)
	{
		foreach (var op in instructions)
		{
			yield return op;
			if (op.operand is MethodInfo { Name: "GetComponent" } method && method.ReturnType == typeof(ItemDrop))
			{
				yield return new CodeInstruction(OpCodes.Ldarg_0);
				yield return new CodeInstruction(OpCodes.Call, new System.Func<ItemDrop, ItemDrop, ItemDrop>(StackCandidate).Method);
			}
		}
	}

	private static ItemDrop StackCandidate(ItemDrop drop, ItemDrop receiver) =>
		!drop || GroundStorage.WaitingForPlayerPickup(drop) ||
		GroundStorage.IsPlayerDrop(drop) != GroundStorage.IsPlayerDrop(receiver) ? null : drop;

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
