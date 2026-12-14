using HarmonyLib;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class RaiseHeightMessage
{
	[HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
	private static class Player_UpdatePlacementGhost_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static void Postfix(Player __instance, GameObject ___m_placementGhost, PieceTable ___m_buildPieces)
		{
			if (!(__instance != Player.m_localPlayer))
			{
				if (___m_placementGhost == null || !___m_placementGhost.activeInHierarchy || !IsRaiseTool(___m_buildPieces))
				{
					_shownRaised = int.MinValue;
					return;
				}
				float num = RaisedAt(___m_placementGhost.transform.position);
				Show(num, (num < 0f) ? LandscapeTools.Min() : LandscapeTools.Max());
			}
		}
	}

	private const float RefreshInterval = 3f;

	private static int _shownRaised = int.MinValue;

	private static float _shownLimit = float.NaN;

	private static float _shownAt = -9999f;

	private static bool IsRaiseTool(PieceTable buildPieces)
	{
		if (!LandscapeTools.Enabled || buildPieces == null)
		{
			return false;
		}
		Piece selectedPiece = buildPieces.GetSelectedPiece();
		TerrainOp terrainOp = ((selectedPiece != null) ? selectedPiece.GetComponent<TerrainOp>() : null);
		if (TerrainOP_Registry_Patches.IsOurs(terrainOp) && terrainOp.m_settings != null)
		{
			return terrainOp.m_settings.m_raise;
		}
		return false;
	}

	private static float RaisedAt(Vector3 position)
	{
		Heightmap heightmap = Heightmap.FindHeightmap(position);
		TerrainComp terrainComp = ((heightmap != null) ? TerrainComp.FindTerrainCompiler(heightmap.transform.position) : null);
		if (terrainComp == null || !Terrain_Comp.Initialized(terrainComp))
		{
			return 0f;
		}
		heightmap.WorldToVertex(position, out var x, out var y);
		int num = heightmap.m_width + 1;
		if (x < 0 || y < 0 || x >= num || y >= num)
		{
			return 0f;
		}
		int num2 = y * num + x;
		return Mathf.Clamp(Terrain_Comp.LevelDelta(terrainComp)[num2] + Terrain_Comp.SmoothDelta(terrainComp)[num2], LandscapeTools.Min(), LandscapeTools.Max());
	}

	private static void Show(float raised, float limit)
	{
		int num = Mathf.RoundToInt(raised * 10f);
		if ((num != _shownRaised || limit != _shownLimit || !(Time.time - _shownAt < 3f)) && !(MessageHud.instance == null))
		{
			_shownRaised = num;
			_shownLimit = limit;
			_shownAt = Time.time;
			string text = ((num < 0) ? RampText.Get("hoe_height_lowered", ((float)(-num) / 10f).ToString("F1"), Mathf.Abs(limit).ToString("0.#")) : RampText.Get("hoe_height_raised", Signed((float)num / 10f, "F1"), Signed(limit, "0.#")));
			MessageHud.instance.ShowMessage(MessageHud.MessageType.Center, text, 0, null, showDespiteHiddenHUD: false, log: false);
		}
	}

	private static string Signed(float value, string format)
	{
		return ((value >= 0f) ? "+" : "") + value.ToString(format);
	}
}
