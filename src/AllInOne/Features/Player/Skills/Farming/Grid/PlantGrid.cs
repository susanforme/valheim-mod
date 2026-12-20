using System.Collections.Generic;
using HarmonyLib;
using Splatform;
using UnityEngine;

namespace AllInOne.SkillFeatures.Grid;

internal static partial class PlantGrid
{
	[HarmonyPatch(typeof(Player), "SetupPlacementGhost")]
	private static class PlayerSetupPlacementGhost
	{
		private static void Prefix(Player __instance, out int __state)
		{
			__state = __instance.m_placeRotation;
		}

		private static void Postfix(Player __instance, int __state)
		{
			if (__instance != Player.m_localPlayer) return;
			if (!Eligible(__instance) || !PerkConfig.EnableFarmingMultiPlant.Value || UseOtherPlantGridSystem || __instance.m_placementGhost == null || !HoldingCultivator())
			{
				PlantGhostController.DestroyPool();
				PlantGridState.Clear();
				return;
			}
			if (__instance.GetSkillLevel(Skills.SkillType.Farming) < (float)PerkConfig.FarmingMultiplantRequiredLevel.Value)
			{
				PlantGhostController.DestroyPool();
				PlantGridState.Clear();
				return;
			}
			if (!IsPlantable(__instance.m_placementGhost))
			{
				PlantGhostController.DestroyPool();
				PlantGridState.Clear();
				return;
			}
			Plant component = __instance.m_placementGhost.GetComponent<Plant>();
			if (component != null)
			{
				string prefabName = Utils.GetPrefabName(__instance.m_placementGhost);
				HeldExtent = PlantDefinitions.ExtentOf(prefabName);
				HeldRequiredDistance = PlantDefinitions.RequiredDistance(component.m_growRadius, HeldExtent);
				Spacing = PlantDefinitions.SpacingFor(component.m_growRadius, HeldExtent);
				if (HeldExtent <= 0f)
				{
					Logger.LogWarning("No grow-space collider measured for '" + prefabName + "' - falling back to grow radius alone for spacing.");
				}
			}
			PlantGridState.SetReferences(__instance.m_placementGhost);
			PlantGhostController.Prepare(__instance.m_placementGhost);
			PlantGhostController.BuildGrid(__instance.m_placementGhost);
			if (PerkConfig.FarmingMultiPlantPersistOrientation.Value && __instance.m_placeRotation != __state)
			{
				if (Logger.DebugEnabled)
				{
					Logger.LogDebug($"[Multiplant/setup] restoring placeRot {__instance.m_placeRotation} -> {__state}");
				}
				__instance.m_placeRotation = __state;
			}
		}
	}

	[HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
	private static class AdjustPlacementGhosts
	{
		[HarmonyPostfix]
		private static void AllInOne_UpdatePlantGhosts(Player __instance, bool flashGuardStone)
		{
			if (GridPlantingActive && __instance == Player.m_localPlayer && Eligible(__instance) &&
				PerkConfig.EnableFarmingMultiPlant.Value && !UseOtherPlantGridSystem && HoldingCultivator())
			{
				PlantGridState.Update();
				PlantGhostController.Update(flashGuardStone);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "TryPlacePiece")]
	public static class PlaceMultiPlantPieces
	{
		private static void Prefix(Player __instance, out int __state)
		{
			__state = __instance.m_placeRotation;
		}

		private static void Postfix(Player __instance, Piece piece, int __state, bool __result, bool __runOriginal)
		{
			if (!__runOriginal || !__result || !GridPlantingActive || !Eligible(__instance) || !piece ||
				!PerkConfig.EnableFarmingMultiPlant.Value || UseOtherPlantGridSystem || !HoldingCultivator() || !IsPlantable(piece.gameObject))
			{
				return;
			}
			if (PerkConfig.FarmingMultiPlantPersistOrientation.Value)
			{
				PlantGridState.SaveOrientation();
				__instance.m_placeRotation = __state;
				if (Logger.DebugEnabled)
				{
					Logger.LogDebug($"[Multiplant/place] persist=True randomInit={piece.m_randomInitBuildRotation} " + $"placeRot restored to {__state} baseYaw={PlantGridState.BaseRotation.eulerAngles.y:F0} " + $"savedRow={PlantGridState.HeadingOf(PlantGridState.SavedRowDirection):F0}");
				}
			}
			AfterRoot(__instance, piece);
		}
	}

	[HarmonyPatch(typeof(Player), nameof(Player.ConsumeResources))]
	private static class RootPayment
	{
		private static void Postfix(Player __instance, Piece.Requirement[] requirements, bool __runOriginal) =>
			AfterDebit(__instance, requirements, __runOriginal);
	}

	[HarmonyPatch(typeof(Player), nameof(Player.UpdatePlacement))]
	private static class PlacementScope
	{
		private static void Finalizer() => EndPlacement();
	}

	internal static bool GridPlantingActive;

	internal static bool MultiplantDisabled;

	internal static float Spacing;

	internal static float HeldExtent;

	internal static float HeldRequiredDistance;

	internal static bool UseOtherPlantGridSystem => IsOtherPlantGridSystemAvailable();

	public static bool IsOtherPlantGridSystemAvailable()
	{
		if (AllInOne.Planting.ModContext.config?.ModActive == true ||
			PerkConfig.PreferOtherPlantGrid.Value && Modcheck.OtherFarmingGridModPresent())
		{
			return true;
		}
		return false;
	}

	internal static int MaxToPlantAtOnce()
	{
		int num = Mathf.RoundToInt((float)PerkConfig.FarmingMultiplantMaxPlantedAtOnce.Value * Player.m_localPlayer.GetBonusSkillFactor(Skills.SkillType.Farming, PerkConfig.FarmingBonusesPastLevel100));
		int num2 = Mathf.Max(1, PerkConfig.FarmingMultiplantCountIncrement.Value);
		num -= num % num2;
		if (num <= 1)
		{
			return 1;
		}
		return num;
	}

	internal static bool HoldingCultivator()
	{
		if (Player.m_localPlayer == null || Player.m_localPlayer.GetRightItem() == null)
		{
			return false;
		}
		return Player.m_localPlayer.GetRightItem().m_shared.m_name == "$item_cultivator";
	}

	internal static bool IsPlantable(GameObject go)
	{
		return go.GetComponent<Plant>() != null;
	}

	internal static void Reset()
	{
		ResetPayment();
		PlantGhostController.DestroyPool();
		PlantGridState.Clear();
		PerkConfig.AOEFeaturesEnabled = true;
		MultiplantDisabled = false;
	}

	internal static void PlantGhostsWithCosts(Player player, Piece piece, bool free)
	{
		if (planting || AllInOne.CraftFromContainers.PlantingBusy || !GridPlantingActive || MultiplantDisabled ||
			!PerkConfig.EnableFarmingMultiPlant.Value || UseOtherPlantGridSystem || !HoldingCultivator() ||
			PlantGhostController.ExtraGhosts.Count == 0 ||
			player.GetSkillLevel(Skills.SkillType.Farming) < PerkConfig.FarmingMultiplantRequiredLevel.Value) return;

		// The preview follows the cursor while the server considers the request.
		// Snapshot the selected cells so a later cursor movement cannot retarget them.
		int limit = MaxToPlantAtOnce() - 1;
		var targets = new List<(Vector3, Quaternion)>();
		for (int i = 0; i < PlantGhostController.ExtraGhosts.Count && targets.Count < limit; i++)
		{
			var ghost = PlantGhostController.ExtraGhosts[i];
			if (!ghost || !ghost.activeSelf || i + 1 >= PlantGhostController.GhostValid.Count ||
				!PlantGhostController.GhostValid[i + 1]) continue;
			var position = ghost.transform.position;
			if (AllInOne.Planting.PlacementController.Allowed(position))
				targets.Add((position, ghost.transform.rotation));
		}
		if (targets.Count > 0) player.StartCoroutine(PlantBatch(player, piece, targets, free, world));
	}

	private static bool TryPlant(Player player, Piece piece, Vector3 position, Quaternion rotation, int placed)
	{
		if (!GridPlantingActive || MultiplantDisabled || !PerkConfig.EnableFarmingMultiPlant.Value ||
			!HoldingCultivator() || player.GetSkillLevel(Skills.SkillType.Farming) < PerkConfig.FarmingMultiplantRequiredLevel.Value ||
			!PlantGridState.PlacementGhost || Utils.GetPrefabName(PlantGridState.PlacementGhost) != Utils.GetPrefabName(piece.gameObject) ||
			placed >= MaxToPlantAtOnce() - 1 || !AllInOne.Planting.PlantSurface.Project(piece, ref position) ||
			!AllInOne.Planting.PlacementController.Allowed(position) ||
			!PlantGhostController.IsValidPosition(position)) return false;
		bool free = player.m_noPlacementCost || ZoneSystem.instance.GetGlobalKey(piece.FreeBuildKey());
		float cost = player.m_noPlacementCost ? 0f : PlantingStamina.PerPlantCost(player);
		if (cost > 0 && player.GetStamina() < cost * AllInOne.Stamina.CostRate * Game.m_staminaRate) return false;
		bool cheated = (player.m_inventory.ItemCheated(piece.m_resources) || player.NoCostCheat()) &&
			!PlayerProfile.s_bypassCheatChecks;
		if (!free && !AllInOne.CraftFromContainers.TryPayPlacement(player, piece)) return false;
		var planted = Object.Instantiate(piece.gameObject, position, rotation);
		RecordPlacement(player, piece, planted, cheated);
		if (cost > 0f) player.UseStamina(cost);
		player.RaiseSkill(Skills.SkillType.Farming);
		return true;
	}

	private static void RecordPlacement(Player player, Piece plantPiece, GameObject planted, bool cheated)
	{
		Game.instance.IncrementPlayerStat(PlayerStatType.Builds, 1f, cheated);
		Game.instance.GetPlayerProfile().IncrementStatBuildPiecePlaced(plantPiece.m_name, 1f, cheated);
		planted.GetComponent<Piece>().SetCreator(player.GetPlayerID(), PlatformManager.DistributionPlatform.LocalUser.PlatformUserID);
		if (cheated)
		{
			CheatUtils.SetCheated(planted.GetComponent<ZNetView>().GetZDO(), true);
		}
	}
}
