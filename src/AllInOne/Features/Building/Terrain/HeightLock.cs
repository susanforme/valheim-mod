using HarmonyLib;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class HeightLock
{
	[HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
	private static class Player_UpdatePlacementGhost_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		[HarmonyPriority(800)]
		private static void Postfix(Player __instance, GameObject ___m_placementGhost, PieceTable ___m_buildPieces)
		{
			if (locked && LandscapeTools.Enabled && !(__instance != Player.m_localPlayer) && !(___m_placementGhost == null) && ___m_placementGhost.activeSelf && !(___m_buildPieces == null) && IsLevelTool(___m_buildPieces.GetSelectedPiece()))
			{
				Vector3 position = ___m_placementGhost.transform.position;
				position.y = height;
				___m_placementGhost.transform.position = position;
			}
		}
	}

	internal static void Reset() => locked = false;

	private static bool locked;

	private static float height;

	private static readonly AccessTools.FieldRef<Player, GameObject> PlacementGhost = AccessTools.FieldRefAccess<Player, GameObject>("m_placementGhost");

	internal static bool IsLocked => locked;

	internal static void Update()
	{
		if (ZNetScene.instance == null)
		{
			locked = false;
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		KeyCode value = LandscapeSettings.heightLockKey.Value;
		if (value == KeyCode.None || localPlayer == null || TerrainReset_Patches.IgnoreKeyPresses() || !TerrainReset_Patches.CheckKeyDown(value) || !IsLevelTool(localPlayer.InPlaceMode() ? localPlayer.GetSelectedPiece() : null))
		{
			return;
		}
		if (locked)
		{
			locked = false;
			localPlayer.Message(MessageHud.MessageType.Center, RampText.Get("hoe_height_unlocked"));
			return;
		}
		GameObject gameObject = PlacementGhost(localPlayer);
		if (gameObject == null || !gameObject.activeSelf || ZoneSystem.instance == null || !ZoneSystem.instance.GetGroundHeight(gameObject.transform.position, out var num))
		{
			localPlayer.Message(MessageHud.MessageType.Center, RampText.Get("ramp_err_terrain"));
			return;
		}
		locked = true;
		height = num;
		float waterLevel = ZoneSystem.instance.m_waterLevel;
		localPlayer.Message(MessageHud.MessageType.Center, RampText.Get("hoe_height_locked", (height - waterLevel).ToString("0.0")));
	}

	internal static bool IsLevelTool(Piece piece)
	{
		TerrainOp terrainOp = ((piece != null) ? piece.GetComponent<TerrainOp>() : null);
		if (terrainOp != null && terrainOp.m_settings != null && terrainOp.m_settings.m_level && TerrainOP_Registry_Patches.IsOurs(terrainOp))
		{
			return !TerrainReset_Patches.IsResetPiece(piece);
		}
		return false;
	}
}
