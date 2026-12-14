using AllInOne.Vehicles.Boats;
using AllInOne.Vehicles.Carts;
using HarmonyLib;
using QuickTeleport.Patches;
using TeleportCreatures;
using UnityEngine;

namespace AllInOne;

// HarmonyX still runs other prefixes and postfixes after a veto. Keep a single
// departure for the local player and reserve nothing until Valheim starts it.
[HarmonyPatch(typeof(Player), "TeleportTo")]
internal sealed class TransitDeparture
{
	private static TransitDeparture active;
	private PortalTransitionState.DirectTeleportCapture creatures;
	private CartDeparture.TeleportCartState cart;
	private bool prepared, accepted;

	internal static bool Prefix(Player __instance, Vector3 pos, Quaternion rot, bool __runOriginal,
		out TransitDeparture __state)
	{
		__state = null;
		if (__instance != Player.m_localPlayer) return true;
		// Recursion from another patch must not run an unchecked TeleportTo
		// while the outer call is evaluating the departure or cleaning it up.
		if (active != null) return false;
		if (__instance.IsTeleporting()) return true;
		__state = active = new TransitDeparture();
		if (!__runOriginal) return true;
		__state.prepared = CreatureDeparture.Prepare(__instance, out __state.creatures) &&
			CartDeparture.Prepare(__instance, pos, rot, out __state.cart);
		return __state.prepared;
	}

	internal static void Postfix(Player __instance, Vector3 pos, Quaternion rot, bool distantTeleport,
		bool __runOriginal, bool __result, TransitDeparture __state)
	{
		if (__state == null || __state != active || !__state.prepared || __state.accepted ||
			!__runOriginal || !__result || __instance != Player.m_localPlayer || !__instance.IsTeleporting()) return;
		__state.accepted = true;
		CartDeparture.Accept(__instance, pos, rot, __state.cart);
		CreatureDeparture.Accept(__instance, __state.creatures);
		BoatTransport.RecordNativeResult(__instance, pos, rot, true);
		TransitTiming.Start(__instance, distantTeleport);
	}

	internal static void Finalizer(Player __instance, Vector3 pos, Quaternion rot, TransitDeparture __state)
	{
		if (__state == null || __state != active) return;
		try
		{
			CartDeparture.Clear();
			PortalTransitionState.EndDirectTeleport();
			if (!__state.accepted) BoatTransport.RecordNativeResult(__instance, pos, rot, false);
		}
		finally { active = null; }
	}
}
