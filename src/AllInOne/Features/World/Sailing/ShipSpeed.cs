// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[HarmonyPatch(typeof(Ship), "CustomFixedUpdate")]
internal static class Patch_Ship_CustomFixedUpdate_Speed
{
	private readonly record struct SpeedState(float Sail, float Paddle, float Drag);

	// Wrap the sailing skill's temporary modifiers and restore in reverse order.
	[HarmonyPriority(Priority.First)]
	private static void Prefix(Ship __instance, out SpeedState? __state)
	{
		__state = null;
		if (!Settings.Ready || AllInOnePlugin.BoatSpeed == null) return;
		float scale = Mathf.Clamp(AllInOnePlugin.BoatSpeed.Value, 100f, 300f) / 100f;
		if (!(scale > 1f)) return;
		__state = new SpeedState(__instance.m_sailForceFactor, __instance.m_backwardForce, __instance.m_dampingForward);
		__instance.m_sailForceFactor *= scale;
		__instance.m_backwardForce *= scale;
		__instance.m_dampingForward /= scale;
	}

	[HarmonyPriority(Priority.Last)]
	private static void Finalizer(Ship __instance, SpeedState? __state)
	{
		if (__state is not { } original || !__instance) return;
		__instance.m_sailForceFactor = original.Sail;
		__instance.m_backwardForce = original.Paddle;
		__instance.m_dampingForward = original.Drag;
	}
}
