using System;
using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static partial class LandscapeTools
{
	private static readonly Dictionary<Piece, Piece.Requirement[]> costs = new();
	private static ZNetScene scene;
	private static bool active;
	internal static event Action SessionEnded;
	internal static void Invalidate()
	{
		pending = true;
		HoeAuthority.Invalidate();
	}

	internal static void RestoreCosts()
	{
		foreach (var pair in costs)
			if (pair.Key) pair.Key.m_resources = pair.Value;
		costs.Clear();
	}

	private static void Poll()
	{
		if (!ReferenceEquals(scene, ZNetScene.instance) || active != Enabled)
		{
			if (!ReferenceEquals(scene, ZNetScene.instance)) RestoreCosts();
			scene = ZNetScene.instance;
			active = Enabled;
			HoeAuthority.Invalidate();
			SessionEnded?.Invoke();
			ResetTools();
			pending = true;
		}
		HoeAuthority.Poll();
		if (!scene) return;
		// Register even while disabled to keep previous saves and existing network objects loadable.
		ClutterBootstrap.Tick();
		RockBootstrap.Tick();
		if (pending) Refresh();
	}

	internal static bool Allowed(string name) => Enabled && name switch
	{
		"mm_ramp" => LandscapeSettings.enableRamp.Value,
		"mm_terrace" => LandscapeSettings.enableTerrace.Value,
		"mm_road" => LandscapeSettings.enableRoad.Value,
		"mm_wall" => LandscapeSettings.enableWall.Value,
		"mm_moat" => LandscapeSettings.enableMoat.Value,
		"mm_river" => LandscapeSettings.enableRiver.Value,
		"mm_clear_forestry" => LandscapeSettings.enableClearForestry.Value,
		_ => name.StartsWith("mm_", StringComparison.Ordinal) || LandscapeSettings.enablePlanting.Value
	};

	private static void Refresh()
	{
		var table = PieceManager.Instance.GetPieceTable("_DirtyHoePieceTable");
		if (!table || !ObjectDB.instance) return;
		pending = false;
		LandscapeScale.Reset();
		if (LandscapeSettings.enablePlanting.Value) PlantingCategory.Sync(table);
		UpdateHoeSettings();
		if (!LandscapeSettings.enableRamp.Value || !LandscapeSettings.enableTerrace.Value) RampTool.Dispose();
		if (!LandscapeSettings.enableRoad.Value) RoadTool.Dispose();
		if (!LandscapeSettings.enableWall.Value) WallTool.Dispose();
		if (!LandscapeSettings.enableMoat.Value) MoatTool.Dispose();
		if (!LandscapeSettings.enableRiver.Value)
		{
			RiverTool.Dispose();
			RiverSound.Dispose();
		}
		foreach (var recipe in ObjectDB.instance.m_recipes)
			if (recipe && recipe.m_item && recipe.m_item.name == "DirtyHoe") recipe.m_enabled = Enabled;

		// Jötunn has resolved all requirement mocks at this point. Never touch cultivator prefabs.
		foreach (var prefab in table.m_pieces)
		{
			if (!prefab || !prefab.name.StartsWith("mm_", StringComparison.Ordinal) ||
				!prefab.TryGetComponent(out Piece piece) || PlantingCategory.IsPlantingPiece(piece)) continue;
			piece.m_enabled = Allowed(prefab.name);
			if (piece.m_resources is { Length: > 0 }) costs[piece] = piece.m_resources;
			if (costs.TryGetValue(piece, out var required))
				piece.m_resources = LandscapeSettings.resourceCosts.Value ? required : Array.Empty<Piece.Requirement>();
		}
		BuildingCatalog.TablesChanged();
	}
}
