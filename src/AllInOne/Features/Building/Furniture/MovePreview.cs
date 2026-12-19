using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Furniture;

[HarmonyPatch]
internal static class MovePreview
{
	private static GameObject hiddenSource;
	private static readonly List<Renderer> hidden = new();
	private static readonly List<Collider> colliders = new();
	private static readonly List<(GameObject Part, int Layer)> changed = new();

	internal static bool AppliesPenalty(GameObject prefab) =>
		!prefab.GetComponentInChildren<Container>(true) && StationGround.For(prefab.GetComponent<Piece>()) == null;

	// Hide only the local model. The live object must keep simulating at its
	// saved pose, including when the player carrying it is also the host.
	internal static void HideSource(GameObject source)
	{
		if (ReferenceEquals(source, hiddenSource)) return;
		RestoreSource();
		if (!source) return;
		hiddenSource = source;
		if (source.TryGetComponent(out WearNTear wear)) CommunityPatch.Client.BuildingBatch.Suspend(wear);
		foreach (var renderer in source.GetComponentsInChildren<Renderer>(true))
		{
			if (!renderer || renderer.forceRenderingOff) continue;
			hidden.Add(renderer);
			renderer.forceRenderingOff = true;
		}
	}

	internal static void RestoreSource()
	{
		foreach (var renderer in hidden)
			if (renderer) renderer.forceRenderingOff = false;
		hidden.Clear();
		hiddenSource = null;
	}

	[HarmonyPrefix, HarmonyPatch(typeof(Hud), "SetupPieceInfo")]
	private static bool AllInOne_MoveInfo(Hud __instance)
	{
		// Hud may still pass the hammer's previously selected build piece.
		var prefab = MoveModule.Preview;
		if (!prefab || !prefab.TryGetComponent(out Piece piece)) return true;
		__instance.m_buildSelection.text = PieceLabel.Format(Localization.instance.Localize(piece.m_name), MoveModule.PreviewName);
		__instance.m_buildIcon.sprite = piece.m_icon;
		__instance.m_buildIcon.enabled = true;
		__instance.m_pieceDescription.text = "";
		__instance.m_snappingIcon.enabled = false;
		foreach (var row in __instance.m_requirementItems) row.SetActive(false);
		return false;
	}

	// Only the hammer's synchronous queries should see through the old pose.
	[HarmonyPrefix, HarmonyPatch(typeof(Player), "UpdatePlacementGhost"), HarmonyPriority(Priority.First)]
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

	[HarmonyFinalizer, HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
	private static void AllInOne_RestoreSource(bool __state)
	{
		if (!__state) return;
		foreach (var (part, layer) in changed)
			if (part) part.layer = layer;
		changed.Clear();
		colliders.Clear();
	}
}
