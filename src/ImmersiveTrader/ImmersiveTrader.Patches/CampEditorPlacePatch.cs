using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Patches;

[HarmonyPatch(typeof(Player), "TryPlacePiece")]
internal static class CampEditorPlacePatch
{
	private static readonly MethodInfo UpdateGhost = AccessTools.Method(typeof(Player), "UpdatePlacementGhost");

	private static bool Prefix(Player __instance, Piece piece, GameObject ___m_placementGhost, ref bool __result)
	{
		if (__instance != Player.m_localPlayer || !CampEditor.Active || ___m_placementGhost == null || !CampEditor.CanEditAt(___m_placementGhost.transform.position))
		{
			return true;
		}
		UpdateGhost.Invoke(__instance, new object[1] { true });
		if (__instance.GetPlacementStatus() == Player.PlacementStatus.Valid)
		{
			Transform transform = ___m_placementGhost.transform;
			if (!CampEditor.Add(piece.gameObject.name, transform.position, transform.rotation))
			{
				__instance.Message(MessageHud.MessageType.Center, Tr.T("This prefab cannot be added to a camp layout."));
			}
		}
		__result = false;
		return false;
	}
}
