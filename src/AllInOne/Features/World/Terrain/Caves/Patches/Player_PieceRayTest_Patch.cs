using HarmonyLib;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(Player), "PieceRayTest")]
internal static class Player_PieceRayTest_Patch
{
	private const float FallbackSphereRadius = 0.075f;

	private static readonly AccessTools.FieldRef<Player, int> PlaceRayMaskRef = AccessTools.FieldRefAccess<Player, int>("m_placeRayMask");

	private static readonly AccessTools.FieldRef<Player, int> PlaceWaterRayMaskRef = AccessTools.FieldRefAccess<Player, int>("m_placeWaterRayMask");

	private static readonly AccessTools.FieldRef<Player, GameObject> PlacementGhostRef = AccessTools.FieldRefAccess<Player, GameObject>("m_placementGhost");

	[HarmonyPostfix, HarmonyPriority(Priority.High), HarmonyBefore("Raelaziel.OdinArchitect")]
	private static void AllInOne_PieceRayTest(Player __instance, bool __runOriginal, bool water, ref bool __result, ref Vector3 point, ref Vector3 normal, ref Piece piece, ref Heightmap heightmap, ref Collider waterSurface)
	{
		if (!__runOriginal || __result || !PlacementRules.Enabled || VoxelWorld.Zones.Count == 0)
		{
			return;
		}
		int layerMask = (water ? PlaceWaterRayMaskRef(__instance) : PlaceRayMaskRef(__instance));
		Transform transform = GameCamera.instance.transform;
		if (!Physics.SphereCast(transform.position, 0.075f, transform.forward, out var hitInfo, 50f, layerMask) || !VoxelWorld.IsCarvedZoneAt(hitInfo.point))
		{
			return;
		}
		float num = __instance.m_maxPlaceDistance;
		GameObject gameObject = PlacementGhostRef(__instance);
		if (gameObject != null)
		{
			Piece component = gameObject.GetComponent<Piece>();
			if (component != null)
			{
				num += (float)component.m_extraPlacementDistance;
			}
		}
		if (!(hitInfo.collider == null) && !(hitInfo.collider.attachedRigidbody != null) && !(Vector3.Distance(__instance.m_eye.position, hitInfo.point) >= num))
		{
			point = hitInfo.point;
			normal = hitInfo.normal;
			piece = hitInfo.collider.GetComponentInParent<Piece>();
			heightmap = hitInfo.collider.GetComponent<Heightmap>();
			waterSurface = ((hitInfo.collider.gameObject.layer != LayerMask.NameToLayer("Water")) ? null : hitInfo.collider);
			__result = true;
		}
	}
}
