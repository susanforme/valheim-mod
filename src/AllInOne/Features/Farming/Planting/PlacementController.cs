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
		if (IsPlanting || !player.IsOwner()) return;
		player.StartCoroutine(Plant(player, piece, world));
	}

	private static IEnumerator Plant(Player player, Piece piece, int session)
	{
		IsPlanting = true;
		var config = ModContext.config;
		var tool = player.GetRightItem();
		var disabled = new List<Renderer>();
		try
		{
			var targets = new HashSet<GameObject>(GhostGrid.ValidExtraGhosts);
			foreach (GameObject ghost in GhostGrid.ExtraGhosts)
			{
				if (!ghost || !ghost.activeSelf) continue;
				if (config.ShowGhostsDuringPlacement && targets.Contains(ghost))
					MaterialMan.instance.SetValue(ghost, ShaderProps._Color, Color.gray);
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
			foreach (GameObject ghost in GhostGrid.ValidExtraGhosts)
			{
				if (session != world || !player || player != Player.m_localPlayer || player.IsDead() ||
					!player.IsOwner() || !ModUtils.HoldingCultivator || player.GetRightItem() != tool ||
					!piece || !config.ModActive || GhostGrid.Rebuilding || count >= GhostGrid.MaxActiveGhosts) break;
				if (!ghost || !ghost.activeSelf) continue;
				if (config.PreventInvalidPlanting && GhostStatus.EvaluateStatus(ghost) != Status.Healthy) continue;
				if (!Place(player, piece, ghost.transform.position, ghost.transform.rotation, tool)) break;
				ghost.SetActive(false);
				if (++count % config.BulkPlantingBatchSize == 0) yield return null;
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

	// The local character owner pays once per successful extra placement. Calls into vanilla
	// also honor FreeBuild and the pack's shared CraftFromContainers implementation.
	internal static bool Place(Player player, Piece piece, Vector3 position, Quaternion rotation, ItemDrop.ItemData tool = null)
	{
		var config = ModContext.config;
		if (!config.ModActive || !player.IsOwner() || !ZoneSystem.instance || !Allowed(position)) return false;
		bool free = player.m_noPlacementCost || ZoneSystem.instance.GetGlobalKey(piece.FreeBuildKey());
		if (!free && !player.HaveRequirements(piece, Player.RequirementMode.CanBuild)) return false;
		bool wear = tool != null && !player.m_noPlacementCost && config.UseDurability && tool.m_shared.m_useDurability;
		if (wear && tool.m_durability <= 0) return false;
		float cost = tool != null && !player.m_noPlacementCost && config.UseStamina ? player.GetBuildStamina() : 0f;

		if (config.TryGetScatterRadius(out float radius))
		{
			position.x += Random.Range(-radius, radius);
			position.z += Random.Range(-radius, radius);
			if (!Allowed(position)) return false;
		}
		if (config.RandomizeRotation) rotation = Quaternion.Euler(0f, 22.5f * Random.Range(0, 16), 0f);
		if (config.TryGetScatterAngle(out float angle))
			rotation *= Quaternion.Euler(Random.Range(-angle, angle), 0f, Random.Range(-angle, angle));
		bool cheated = (player.NoCostCheat() || player.GetInventory().ItemCheated(piece.m_resources)) &&
			!PlayerProfile.s_bypassCheatChecks;
		int oldRotation = player.m_placeRotation;
		try { player.PlacePiece(piece, position, rotation, doAttack: false, cheated); }
		finally { player.m_placeRotation = oldRotation; }
		if (!free) player.ConsumeResources(piece.m_resources, 0);
		if (cost > 0f) player.UseStamina(cost);
		if (wear) tool.m_durability -= player.GetPlaceDurability(tool) * Game.m_durabilityRate;
		Game.instance.IncrementPlayerStat(PlayerStatType.Builds, 1f, cheated);
		player.RaiseSkill(Skills.SkillType.Farming);
		return true;
	}
}
