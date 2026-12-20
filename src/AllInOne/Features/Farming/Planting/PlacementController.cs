// Adapted from PlantEasily 2.3.1, Copyright © Advize 2022. See Modules.md.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.Planting;

internal static class PlacementController
{
	private static int world;
	internal static bool IsPlanting { get; private set; }

	internal static void Reset()
	{
		++world;
		IsPlanting = false;
	}

	internal static bool Allowed(Vector3 position) =>
		!Location.IsInsideNoBuildLocation(position) && PrivateArea.CheckAccess(position, 0f, flash: false);

	internal static void Start(Player player, Piece piece)
	{
		if (IsPlanting || !player.IsOwner() || !PlacementState.PlacementGhost) return;
		player.StartCoroutine(Plant(player, piece, world));
	}

	private static IEnumerator Plant(Player player, Piece piece, int session)
	{
		IsPlanting = true;
		var config = ModContext.config;
		var tool = player.GetRightItem();
		// Paying for each seed can rebuild the player's placement ghost through
		// OnInventoryChanged. Keep the accepted origin and the selected prefab.
		var origin = PlacementState.PlacementGhost.transform.position;
		bool Current() => session == world && player && player == Player.m_localPlayer && !player.IsDead() && !player.IsTeleporting() &&
			player.IsOwner() && piece && ModUtils.HoldingCultivator && player.GetRightItem() == tool &&
			player.GetSelectedPiece() == piece && config.ModActive && !GhostGrid.Rebuilding &&
			Vector3.Distance(origin, player.m_eye.position) <= player.m_maxPlaceDistance + piece.m_extraPlacementDistance;
		var cells = new List<(GameObject Ghost, Vector3 Point, Quaternion Rotation)>(GhostGrid.ValidExtraGhosts.Count);
		foreach (var ghost in GhostGrid.ValidExtraGhosts)
			if (ghost && ghost.activeSelf) cells.Add((ghost, ghost.transform.position, ghost.transform.rotation));
		var disabled = new List<Renderer>();
		try
		{
			var targets = new HashSet<GameObject>(GhostGrid.ValidExtraGhosts);
			foreach (GameObject ghost in GhostGrid.ExtraGhosts)
			{
				if (!ghost || !ghost.activeSelf) continue;
				if (config.ShowGhostsDuringPlacement && targets.Contains(ghost))
				{
					MaterialMan.instance.ResetValue(ghost, ShaderProps._EmissionColor);
					MaterialMan.instance.SetValue(ghost, ShaderProps._Color, Color.gray);
				}
				else
					foreach (Renderer renderer in ghost.GetComponentsInChildren<Renderer>())
					{
						if (!renderer.enabled) continue;
						renderer.enabled = false;
						disabled.Add(renderer);
					}
			}

			// Vanilla pays for the root after TryPlacePiece returns. Do not borrow that last seed.
			yield return null;
			int count = 0;
			while (count < cells.Count && Current())
			{
				while (CraftFromContainers.PlantingBusy && Current()) yield return null;
				if (!Current()) yield break;
				int batch = System.Math.Min(32, System.Math.Min(config.BulkPlantingBatchSize, cells.Count - count));
				int end = count + batch;
				try
				{
					if (!Free(player, piece)) yield return CraftFromContainers.AuthorizePlanting(player, piece, batch);
					CraftFromContainers.BeginPlantBatch(player);
					while (count < end)
					{
						if (!Current() || count >= GhostGrid.MaxActiveGhosts) yield break;
						var (ghost, point, rotation) = cells[count++];
						if (!ghost || !ghost.activeSelf || ghost.transform.position != point || ghost.transform.rotation != rotation) continue;
						// Recheck the actual cell after waiting for shared stock, including scatter.
						if (config.TryGetScatterRadius(out float radius))
						{
							point.x += Random.Range(-radius, radius);
							point.z += Random.Range(-radius, radius);
						}
						bool supported = PlantSurface.Project(piece, ref point);
						ghost.transform.position = point;
						if (!supported || !CanPlant(GhostStatus.EvaluateStatus(ghost)))
						{
							if (config.PreventPartialPlanting) yield break;
							continue;
						}
						if (!Place(player, piece, point, rotation, tool, scatter: false)) yield break;
						ghost.SetActive(false);
					}
				}
				finally
				{
					CraftFromContainers.EndPlantBatch();
					if (session == world) CraftFromContainers.CancelPlanting(player, piece);
				}
				if (count < cells.Count) yield return null;
			}
		}
		finally
		{
			foreach (var renderer in disabled)
				if (renderer) renderer.enabled = true;
			if (session == world)
			{
				IsPlanting = false;
				GhostGrid.ValidExtraGhosts.Clear();
				if (player && player == Player.m_localPlayer && !player.IsDead()) player.SetupPlacementGhost();
			}
		}
	}

	internal static bool Free(Player player, Piece piece) =>
		player.m_noPlacementCost || ZoneSystem.instance && ZoneSystem.instance.GetGlobalKey(piece.FreeBuildKey());

	internal static bool CanPlant(Status status) => status == Status.Healthy ||
		(status != Status.Invalid && status != Status.LackResources && !ModContext.config.PreventInvalidPlanting);

	// Extra ghosts and replanting call PlacePiece directly, bypassing TryPlacePiece.
	// A positive preview count is not a reservation of the seed in a shared chest.
	internal static bool Place(Player player, Piece piece, Vector3 position, Quaternion rotation, ItemDrop.ItemData tool = null, bool scatter = true)
	{
		var config = ModContext.config;
		if (!config.ModActive || !player || !piece || player != Player.m_localPlayer || player.IsDead() ||
			!player.IsOwner() || !ZoneSystem.instance || !Allowed(position)) return false;
		bool free = Free(player, piece);
		if (!free && !player.HaveRequirements(piece, Player.RequirementMode.CanBuild)) return false;
		bool wear = tool != null && !player.m_noPlacementCost && config.UseDurability && tool.m_shared.m_useDurability;
		if (wear && tool.m_durability <= 0) return false;
		float cost = tool != null && !player.m_noPlacementCost && config.UseStamina ? player.GetBuildStamina() : 0f;
		if (cost > 0 && player.GetStamina() < cost * (Stamina.Infinite ? Stamina.CostRate : 1f) * Game.m_staminaRate)
			return false;

		if (scatter && config.TryGetScatterRadius(out float radius))
		{
			position.x += Random.Range(-radius, radius);
			position.z += Random.Range(-radius, radius);
		}
		// Grid cells were projected above. Replants use the harvested X/Z,
		// which may have moved relative to the surface while awaiting a grant.
		if (scatter && (!PlantSurface.Project(piece, ref position) || !Allowed(position))) return false;
		if (config.RandomizeRotation) rotation = Quaternion.Euler(0f, 22.5f * Random.Range(0, 16), 0f);
		if (config.TryGetScatterAngle(out float angle))
			rotation *= Quaternion.Euler(Random.Range(-angle, angle), 0f, Random.Range(-angle, angle));
		bool cheated = (player.NoCostCheat() || player.GetInventory().ItemCheated(piece.m_resources)) &&
			!PlayerProfile.s_bypassCheatChecks;
		int oldRotation = player.m_placeRotation;
		if (!free && !CraftFromContainers.TryPayPlacement(player, piece)) return false;
		try { player.PlacePiece(piece, position, rotation, doAttack: false, cheated); }
		finally { player.m_placeRotation = oldRotation; }
		if (cost > 0f) player.UseStamina(cost);
		if (wear) tool.m_durability -= player.GetPlaceDurability(tool) * Game.m_durabilityRate;
		Game.instance.IncrementPlayerStat(PlayerStatType.Builds, 1f, cheated);
		player.RaiseSkill(Skills.SkillType.Farming);
		return true;
	}
}
