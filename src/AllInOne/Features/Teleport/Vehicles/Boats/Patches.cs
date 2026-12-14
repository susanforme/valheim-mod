// Adapted from OdinPlus TeleportBoats 0.1.8. See Modules.md.
using System;
using HarmonyLib;
using UnityEngine;
using AllInOne.Vehicles.Controls;

namespace AllInOne.Vehicles.Boats;

[HarmonyPatch(typeof(Player), "UpdateTeleport")]
internal static class PlayerBoatArrivalPatch
{
	[HarmonyPriority(0)]
	private static void Postfix(Player __instance)
	{
		if (!(__instance != Player.m_localPlayer))
		{
			BoatTransport.UpdateAfterNativeArrival(__instance);
		}
	}
}

[HarmonyPatch(typeof(Player), "Update")]
internal static class PlayerBoatHotkeyPatch
{
	private static void Prefix(Player __instance)
	{
		if (__instance == Player.m_localPlayer)
		{
			BoatShortcutInput.ProcessPlayerUpdate(__instance);
		}
	}
}

[HarmonyPatch(typeof(Player), "OnDeath")]
internal static class PlayerBoatDeathPatch
{
	private static void Postfix(Player __instance)
	{
		if (__instance == Player.m_localPlayer)
		{
			BoatTransport.CancelPending();
		}
	}
}

[HarmonyPatch(typeof(Teleport), "Interact")]
internal static class TeleportBoatTransitionPatch
{
	private static void Prefix(Teleport __instance, Humanoid character, bool hold, bool __runOriginal, out bool __state)
	{
		__state = __runOriginal && !hold && character == Player.m_localPlayer && BoatsModule.IsEnabled && __instance.m_targetPoint != null;
		if (__state)
		{
			BoatTransport.EnterDungeonTransition();
		}
	}

	private static void Finalizer(bool __state)
	{
		if (__state) BoatTransport.ExitDungeonTransition();
	}
}

[HarmonyPatch(typeof(Teleport), "GetHoverText")]
internal static class TeleportBoatHoverPatch
{
	private static void Postfix(Teleport __instance, ref string __result)
	{
		__result = BoatTransport.AppendHoverHint(__result, BoatTransitionKind.Dungeon, __instance);
	}
}

[HarmonyPatch(typeof(TeleportWorld), "Teleport")]
internal static class TeleportWorldBoatTransitionPatch
{
	private static void Prefix(Player player, bool __runOriginal, out bool __state)
	{
		__state = __runOriginal && player == Player.m_localPlayer && BoatsModule.IsEnabled;
		if (__state)
		{
			BoatTransport.EnterPortalTransition();
		}
	}

	private static void Finalizer(bool __state)
	{
		if (__state) BoatTransport.ExitPortalTransition();
	}
}

[HarmonyPatch(typeof(TeleportWorld), "GetHoverText")]
internal static class TeleportWorldBoatHoverPatch
{
	private static void Postfix(TeleportWorld __instance, ref string __result)
	{
		__result = BoatTransport.AppendHoverHint(__result, BoatTransitionKind.Portal, __instance);
	}
}

[HarmonyPatch(typeof(ZInput), "GetButtonDown")]
internal static class ZInputBoatGetButtonDownPatch
{
	private static bool Prefix(string name, ref bool __result)
	{
		if (!BoatShortcutInput.TrySuppress(name, ButtonQueryKind.Down))
		{
			return true;
		}
		__result = false;
		return false;
	}
}

[HarmonyPatch(typeof(ZInput), "GetButton")]
internal static class ZInputBoatGetButtonPatch
{
	private static bool Prefix(string name, ref bool __result)
	{
		if (!BoatShortcutInput.TrySuppress(name, ButtonQueryKind.Held))
		{
			return true;
		}
		__result = false;
		return false;
	}
}

[HarmonyPatch(typeof(ZInput), "GetButtonUp")]
internal static class ZInputBoatGetButtonUpPatch
{
	private static bool Prefix(string name, ref bool __result)
	{
		if (!BoatShortcutInput.TrySuppress(name, ButtonQueryKind.Up))
		{
			return true;
		}
		__result = false;
		return false;
	}
}

[HarmonyPatch(typeof(ZNetScene), "OnDestroy")]
internal static class BoatSceneDestroyPatch
{
	private static void Prefix()
	{
		BoatTransport.CancelPending();
	}
}
