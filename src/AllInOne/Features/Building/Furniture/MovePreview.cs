using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Furniture;

// Keep the source fully simulated while carrying. Only the local hammer's
// synchronous ray, snap and clipping queries should see through its old pose.
[HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
internal static class MovePreview
{
	private static readonly List<Collider> colliders = new();
	private static readonly List<(GameObject Part, int Layer)> changed = new();

	[HarmonyPrefix, HarmonyPriority(Priority.First)]
	private static void AllInOne_ExcludeSource(Player __instance, out bool __state)
	{
		__state = false;
		if (__instance != Player.m_localPlayer || changed.Count != 0) return;
		var source = MoveModule.MovingInstance;
		if (!source || !StationGround.Enabled) return;
		int ghost = LayerMask.NameToLayer("ghost");
		if (ghost < 0) return;
		__state = true;
		source.GetComponentsInChildren(false, colliders);
		foreach (var collider in colliders)
		{
			var part = collider.gameObject;
			if (part.layer == ghost) continue;
			changed.Add((part, part.layer));
			part.layer = ghost;
		}
	}

	[HarmonyFinalizer]
	private static void AllInOne_RestoreSource(bool __state)
	{
		if (!__state) return;
		foreach (var (part, layer) in changed)
			if (part) part.layer = layer;
		changed.Clear();
		colliders.Clear();
	}
}
