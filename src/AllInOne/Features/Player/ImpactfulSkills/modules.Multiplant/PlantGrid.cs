using HarmonyLib;
using ImpactfulSkills.compatibility;
using ImpactfulSkills.patches;
using Splatform;
using UnityEngine;

namespace ImpactfulSkills.modules.Multiplant;

internal static class PlantGrid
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
			if (!ValConfig.EnableFarmingMultiPlant.Value || UseOtherPlantGridSystem || __instance.m_placementGhost == null || !HoldingCultivator())
			{
				PlantGhostController.DestroyPool();
				PlantGridState.Clear();
				return;
			}
			if (__instance.GetSkillLevel(Skills.SkillType.Farming) < (float)ValConfig.FarmingMultiplantRequiredLevel.Value)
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
			if (ValConfig.FarmingMultiPlantPersistOrientation.Value && __instance.m_placeRotation != __state)
			{
				if (ValConfig.EnableDebugMode.Value)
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
		private static void Postfix()
		{
			if (GridPlantingActive && !UseOtherPlantGridSystem && HoldingCultivator())
			{
				PlantGridState.Update();
				PlantGhostController.Update();
			}
		}
	}

	[HarmonyPatch(typeof(Player), "PlacePiece")]
	public static class PlaceMultiPlantPieces
	{
		private static void Prefix(Player __instance, out int __state)
		{
			__state = __instance.m_placeRotation;
		}

		private static void Postfix(Player __instance, Piece piece, int __state)
		{
			if (!GridPlantingActive || UseOtherPlantGridSystem || !IsPlantable(piece.gameObject))
			{
				return;
			}
			if (ValConfig.FarmingMultiPlantPersistOrientation.Value)
			{
				PlantGridState.SaveOrientation();
				__instance.m_placeRotation = __state;
				if (ValConfig.EnableDebugMode.Value)
				{
					Logger.LogDebug($"[Multiplant/place] persist=True randomInit={piece.m_randomInitBuildRotation} " + $"placeRot restored to {__state} baseYaw={PlantGridState.BaseRotation.eulerAngles.y:F0} " + $"savedRow={PlantGridState.HeadingOf(PlantGridState.SavedRowDirection):F0}");
				}
			}
			PlantGhostsWithCosts(__instance, piece.gameObject);
		}
	}

	internal static bool GridPlantingActive;

	internal static bool MultiplantDisabled;

	internal static float Spacing;

	internal static float HeldExtent;

	internal static float HeldRequiredDistance;

	internal static bool UseOtherPlantGridSystem => IsOtherPlantGridSystemAvailable();

	public static bool IsOtherPlantGridSystemAvailable()
	{
		if (ValConfig.PreferOtherPlantGrid.Value && Modcheck.OtherFarmingGridModPresent())
		{
			return true;
		}
		return false;
	}

	internal static int MaxToPlantAtOnce()
	{
		int num = Mathf.RoundToInt((float)ValConfig.FarmingMultiplantMaxPlantedAtOnce.Value * Player.m_localPlayer.GetBonusSkillFactor(Skills.SkillType.Farming, ValConfig.FarmingBonusesPastLevel100));
		int num2 = Mathf.Max(1, ValConfig.FarmingMultiplantCountIncrement.Value);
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

	internal static void PlantGhostsWithCosts(Player player, GameObject primaryPlantablePrefab)
	{
		if (!GridPlantingActive || PlantGhostController.ExtraGhosts.Count == 0)
		{
			return;
		}
		Logger.LogDebug("Placing plants in grid");
		int num = 0;
		Piece component = primaryPlantablePrefab.GetComponent<Piece>();
		bool cheated = (player.m_inventory.ItemCheated(component.m_resources) || player.NoCostCheat()) && !PlayerProfile.s_bypassCheatChecks;
		bool globalKey = ZoneSystem.instance.GetGlobalKey(component.FreeBuildKey());
		float num2 = PlantingStamina.PerPlantCost(player);
		float num3 = 0f;
		float num4 = num2;
		for (int i = 0; i < PlantGhostController.ExtraGhosts.Count; i++)
		{
			GameObject gameObject = PlantGhostController.ExtraGhosts[i];
			if (!gameObject.activeSelf)
			{
				continue;
			}
			int num5 = i + 1;
			if (num5 < PlantGhostController.GhostValid.Count && PlantGhostController.GhostValid[num5])
			{
				if (!player.HaveStamina(num4 + num3 + num2))
				{
					Logger.LogDebug($"Not enough stamina to plant more (cost so far: {num3})");
					break;
				}
				if (!player.NoCostCheat() && !CanAfford(player, component, num + 2))
				{
					Logger.LogDebug($"Not enough resources for extra plant {num + 1}");
					break;
				}
				num3 += num2;
				GameObject planted = Object.Instantiate(primaryPlantablePrefab, gameObject.transform.position, gameObject.transform.rotation);
				RecordPlacement(player, component, planted, cheated);
				num++;
			}
		}
		if (num > 0 && !globalKey)
		{
			Logger.LogDebug($"Consuming resources for {num} extra plants");
			player.ConsumeResources(component.m_resources, 0, -1, num);
		}
		Logger.LogDebug($"Applying stamina cost and XP. {num} extra plants at {num2:F2} each = {num3:F2}");
		player.UseStamina(num3);
		player.RaiseSkill(Skills.SkillType.Farming, num);
	}

	private static bool CanAfford(Player player, Piece plantPiece, int count)
	{
		Piece.Requirement[] resources = plantPiece.m_resources;
		Piece.Requirement[] array = new Piece.Requirement[resources.Length];
		for (int i = 0; i < resources.Length; i++)
		{
			Piece.Requirement requirement = resources[i];
			array[i] = new Piece.Requirement
			{
				m_resItem = requirement.m_resItem,
				m_amount = requirement.m_amount * count,
				m_extraAmountOnlyOneIngredient = requirement.m_extraAmountOnlyOneIngredient,
				m_amountPerLevel = requirement.m_amountPerLevel,
				m_upgraderResource = requirement.m_upgraderResource,
				m_recover = requirement.m_recover
			};
		}
		plantPiece.m_resources = array;
		try
		{
			return player.HaveRequirements(plantPiece, Player.RequirementMode.CanBuild);
		}
		finally
		{
			plantPiece.m_resources = resources;
		}
	}

	private static void RecordPlacement(Player player, Piece plantPiece, GameObject planted, bool cheated)
	{
		Game.instance.IncrementPlayerStat(PlayerStatType.Builds, 1f, cheated);
		Game.instance.GetPlayerProfile().IncrementStatBuildPiecePlaced(plantPiece.m_name, 1f, cheated);
		planted.GetComponent<Piece>().SetCreator(player.GetPlayerID(), PlatformManager.DistributionPlatform.LocalUser.PlatformUserID);
		if (cheated)
		{
			planted.GetComponent<ZNetView>().GetZDO().Set(ZDOVars.s_cheated, value: true);
		}
	}
}
