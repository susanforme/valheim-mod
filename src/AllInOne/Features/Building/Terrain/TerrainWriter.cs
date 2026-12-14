using System;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.TerrainTools;

// Keep the game's operation bookkeeping, serialization and terrain limits. Square
// tools restrict painting and smoothing to the grid points inside a 2x2 m square.
[HarmonyPatch]
internal static class TerrainWriter
{
	private static readonly Action<TerrainComp, Vector3, Vector3, TerrainOp.Settings> Operate =
		AccessTools.MethodDelegate<Action<TerrainComp, Vector3, Vector3, TerrainOp.Settings>>(
			AccessTools.Method(typeof(TerrainComp), "DoOperation"));
	private static readonly AccessTools.FieldRef<TerrainComp, bool[]> Modified = AccessTools.FieldRefAccess<TerrainComp, bool[]>("m_modifiedHeight");
	private static readonly AccessTools.FieldRef<TerrainComp, bool[]> Painted = AccessTools.FieldRefAccess<TerrainComp, bool[]>("m_modifiedPaint");
	private static readonly AccessTools.FieldRef<TerrainComp, float[]> Level = AccessTools.FieldRefAccess<TerrainComp, float[]>("m_levelDelta");
	private static readonly AccessTools.FieldRef<TerrainComp, float[]> Smooth = AccessTools.FieldRefAccess<TerrainComp, float[]>("m_smoothDelta");
	private static readonly AccessTools.FieldRef<TerrainComp, Color[]> Paint = AccessTools.FieldRefAccess<TerrainComp, Color[]>("m_paintMask");
	private static readonly AccessTools.FieldRef<TerrainComp, Heightmap> Map = AccessTools.FieldRefAccess<TerrainComp, Heightmap>("m_hmap");
	private static readonly AccessTools.FieldRef<TerrainComp, int> Width = AccessTools.FieldRefAccess<TerrainComp, int>("m_width");
	private static readonly AccessTools.FieldRef<TerrainComp, bool[]> Snow =
		AccessTools.Field(typeof(TerrainComp), "m_snowSettled")?.FieldType == typeof(bool[]) ?
			AccessTools.FieldRefAccess<TerrainComp, bool[]>("m_snowSettled") : null;
	private static TerrainOp.Settings square;
	private static TerrainComp active;
	private static bool reset;

	internal static bool Apply(ZDOID id, Brush brush)
	{
		var go = ZNetScene.instance ? ZNetScene.instance.FindInstance(id) : null;
		if (!go || !go.TryGetComponent(out TerrainComp comp) || !go.TryGetComponent(out ZNetView view) ||
			!view.IsValid() || !view.IsOwner() || !Map(comp) || !brush.Valid()) return false;
		var settings = brush.Make();
		if (brush.Tool.Square)
		{
			square = settings;
			active = comp;
			reset = brush.Tool.Id == "remove_terrain_mods";
		}
		try { Operate(comp, brush.Point, Vector3.zero, settings); }
		finally { square = null; active = null; reset = false; }
		return true;
	}

	[HarmonyPatch(typeof(TerrainComp), "InternalDoOperation"), HarmonyPrefix]
	private static void Clear(TerrainComp __instance, Vector3 pos, TerrainOp.Settings modifier)
	{
		if (reset && active == __instance && ReferenceEquals(square, modifier)) Grid(__instance, pos, true, true);
	}

	[HarmonyPatch(typeof(TerrainComp), "PaintCleared"), HarmonyPrefix]
	private static bool PaintSquare(TerrainComp __instance, Vector3 worldPos)
	{
		if (__instance != active || square == null) return true;
		Grid(__instance, worldPos, false, true);
		return false;
	}

	[HarmonyPatch(typeof(TerrainComp), "RaiseTerrain"), HarmonyPrefix]
	private static bool RaiseSquare(TerrainComp __instance, Vector3 worldPos)
	{
		if (__instance != active || square == null) return true;
		Grid(__instance, worldPos, true, false);
		return false;
	}

	[HarmonyPatch(typeof(TerrainComp), "SmoothTerrain"), HarmonyPrefix]
	private static bool SmoothSquare(TerrainComp __instance, Vector3 worldPos)
	{
		if (__instance != active || square == null) return true;
		Grid(__instance, worldPos, true, false);
		return false;
	}

	private static void Grid(TerrainComp comp, Vector3 p, bool changeHeight, bool paint)
	{
		var map = Map(comp);
		int width = Width(comp);
		Vector3 relative = (p - map.transform.position) / map.m_scale;
		int x = Mathf.RoundToInt(relative.x) + width / 2;
		int z = Mathf.RoundToInt(relative.z) + width / 2;
		for (int row = Mathf.Max(z - 1, 0); row <= Mathf.Min(z + 1, width); row++)
		for (int col = Mathf.Max(x - 1, 0); col <= Mathf.Min(x + 1, width); col++)
		{
			int i = row * (width + 1) + col;
			if (changeHeight && i < Modified(comp).Length)
			{
				float old = map.GetHeight(col, row) + map.transform.position.y;
				if (reset)
				{
					Level(comp)[i] = Smooth(comp)[i] = 0;
					Modified(comp)[i] = false;
				}
				else if (square.m_raise)
				{
					float raise = Mathf.Clamp(p.y + square.m_raiseDelta - old, 0, square.m_raiseDelta);
					if (raise > 0)
					{
						Level(comp)[i] = Mathf.Clamp(Level(comp)[i] + raise + Smooth(comp)[i], -8, 8);
						Smooth(comp)[i] = 0;
						Modified(comp)[i] = true;
					}
				}
				else
				{
					Smooth(comp)[i] = Mathf.Clamp(Smooth(comp)[i] + p.y - old, -1, 1);
					Modified(comp)[i] = true;
				}
			}
			if (!paint || i >= Painted(comp).Length || i >= Paint(comp).Length) continue;
			var color = reset ? Heightmap.m_paintMaskNothing : square.m_paintType switch
			{
				TerrainModifier.PaintType.Cultivate => Heightmap.m_paintMaskCultivated,
				TerrainModifier.PaintType.Paved => Heightmap.m_paintMaskPaved,
				TerrainModifier.PaintType.Dirt => Heightmap.m_paintMaskDirt,
				TerrainModifier.PaintType.ClearVegetation => Heightmap.m_paintMaskClearVegetation,
				_ => Heightmap.m_paintMaskNothing
			};
			color.a = Paint(comp)[i].a;
			Paint(comp)[i] = color;
			Painted(comp)[i] = !reset;
			if (Snow?.Invoke(comp) is bool[] snow && i < snow.Length) snow[i] = reset;
		}
	}
}
