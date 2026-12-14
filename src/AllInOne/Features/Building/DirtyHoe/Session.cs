using System;
using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;

namespace AllInOne.DirtyHoe;

internal static partial class MyDirtyHoeMod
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

	private static void Poll()
	{
		if (!ReferenceEquals(scene, ZNetScene.instance) || active != Enabled)
		{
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
		"mm_ramp" => MainConfig.enableRamp.Value,
		"mm_terrace" => MainConfig.enableTerrace.Value,
		"mm_road" => MainConfig.enableRoad.Value,
		"mm_wall" => MainConfig.enableWall.Value,
		"mm_moat" => MainConfig.enableMoat.Value,
		"mm_river" => MainConfig.enableRiver.Value,
		"mm_clear_forestry" => MainConfig.enableClearForestry.Value,
		_ => name.StartsWith("mm_", StringComparison.Ordinal) || MainConfig.enablePlanting.Value
	};

	private static void Refresh()
	{
		var table = PieceManager.Instance.GetPieceTable("_DirtyHoePieceTable");
		if (!table || !ObjectDB.instance) return;
		pending = false;
		LandscapeScale.Reset();
		if (MainConfig.enablePlanting.Value) PlantingCategory.Sync(table);
		UpdateHoeSettings();
		if (!MainConfig.enableRamp.Value || !MainConfig.enableTerrace.Value) RampTool.Dispose();
		if (!MainConfig.enableRoad.Value) RoadTool.Dispose();
		if (!MainConfig.enableWall.Value) WallTool.Dispose();
		if (!MainConfig.enableMoat.Value) MoatTool.Dispose();
		if (!MainConfig.enableRiver.Value)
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
				piece.m_resources = MainConfig.resourceCosts.Value ? required : Array.Empty<Piece.Requirement>();
		}
		if (Settings.Dedicated || !Player.m_localPlayer) return;
		Player.m_localPlayer.UpdateKnownRecipesList();
		if (Selection_Patches.IsUsingHoe(Player.m_localPlayer)) Player.m_localPlayer.UpdateAvailablePiecesList();
	}
}
