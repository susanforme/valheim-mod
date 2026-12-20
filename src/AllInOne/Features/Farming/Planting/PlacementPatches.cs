// Adapted from PlantEasily 2.3.1, Copyright © Advize 2022. See Modules.md.
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Planting;

internal static class PlacementPatches
{
	[HarmonyPatch(typeof(Player), "SetupPlacementGhost")]
	private static class PlayerSetupPlacementGhost
	{
		private static int placementRotation;

		private static void Prefix(Player __instance)
		{
			if (__instance == Player.m_localPlayer && ModContext.config.ModActive && ModUtils.HoldingCultivator)
			{
				placementRotation = __instance.m_placeRotation;
			}
		}

		private static void Postfix(Player __instance)
		{
			if (PlacementController.IsPlanting || __instance != Player.m_localPlayer)
			{
				return;
			}
			GhostGrid.PrepareGhostPool(__instance.m_placementGhost);
			if (ModContext.config.ModActive && __instance.m_placementGhost && ModUtils.HoldingCultivator &&
				ModUtils.IsPlantOrPickable(__instance.m_placementGhost))
			{
				__instance.m_placeRotation = placementRotation;
				GhostGrid.BuildGrid(__instance.m_placementGhost);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
	private static class PlayerUpdatePlacementGhost
	{
		[HarmonyPrefix]
		private static void AllInOne_PrepareGrid(Player __instance, out (Plant Plant, Heightmap.Biome Original) __state)
		{
			__state = default;
			if (__instance != Player.m_localPlayer) return;
			PrepareGrid(__instance);
			if (!CropRules.AnyBiome || !__instance.m_placementGhost ||
				!__instance.m_placementGhost.TryGetComponent<Plant>(out var plant)) return;
			__state = (plant, plant.m_biome);
			plant.m_biome = Heightmap.Biome.All;
		}

		[HarmonyFinalizer]
		private static void AllInOne_RestoreBiome((Plant Plant, Heightmap.Biome Original) __state)
		{
			if (__state.Plant) __state.Plant.m_biome = __state.Original;
		}

		private static void PrepareGrid(Player __instance)
		{
			if (__instance != Player.m_localPlayer || PlacementController.IsPlanting || !ModContext.config.ModActive ||
				!__instance.m_placementGhost || !ModUtils.HoldingCultivator) return;
			// The character may already hold a cultivator when the initial server snapshot arrives.
			if ((PlacementState.PlacementGhost != __instance.m_placementGhost || GhostGrid.Rebuilding)
				&& ModUtils.IsPlantOrPickable(__instance.m_placementGhost))
				__instance.SetupPlacementGhost();
		}

		[HarmonyPostfix, HarmonyPriority(Priority.Last)]
		private static void AllInOne_UpdateGrid(Player __instance, bool flashGuardStone)
		{
			if (__instance != Player.m_localPlayer || PlacementController.IsPlanting ||
				!ModUtils.HoldingCultivator || !__instance.m_placementGhost) return;
			var root = __instance.m_placementGhost;
			if (!ModContext.config.ModActive)
			{
				// The vanilla path still places at the ghost's final transform.
				if (!Settings.Ready || !root.activeSelf || __instance.GetPlacementStatus() != Player.PlacementStatus.Valid ||
					!root.TryGetComponent<Piece>(out var piece) || !PlantSurface.GroundOnly(piece) ||
					!ModUtils.IsPlantOrPickable(root)) return;
				var point = root.transform.position;
				if (PlantSurface.Project(piece, ref point)) root.transform.position = point;
				else __instance.m_placementStatus = Player.PlacementStatus.Invalid;
				return;
			}
			if (root != PlacementState.PlacementGhost || GhostGrid.Rebuilding)
			{
				if (flashGuardStone && ModUtils.IsPlantOrPickable(root))
					__instance.m_placementStatus = Player.PlacementStatus.Invalid;
				return;
			}
			PlacementState.Update(__instance.transform.position);
			GhostGrid.Update(__instance, flashGuardStone);
			// TryPlacePiece refreshes the ray before reading m_placementStatus.
			// Only veto at that point, never turn a vanilla denial into a pass.
			if (!flashGuardStone || __instance.GetPlacementStatus() != Player.PlacementStatus.Valid) return;
			if (!root.activeSelf || PlayerTryPlacePiece.Rejection() != Status.Healthy)
				__instance.m_placementStatus = Player.PlacementStatus.Invalid;
		}
	}

	[HarmonyPatch(typeof(Player), "TryPlacePiece")]
	private static class PlayerTryPlacePiece
	{
		private static readonly Dictionary<Status, string> StatusMessages = new Dictionary<Status, string>
		{
			{
				Status.NotCultivated,
				"$piece_plant_notcultivated"
			},
			{
				Status.WrongBiome,
				"$piece_plant_wrongbiome"
			},
			{
				Status.NoSpace,
				"$piece_plant_nospace"
			},
			{
				Status.NoSun,
				"$piece_plant_nosun"
			},
			{
				Status.Invalid,
				"$msg_invalidplacement"
			},
			{
				Status.NoAttachPiece,
				"$piece_plant_nowall"
			},
			{
				Status.TooHot,
				"$piece_plant_toohot"
			},
			{
				Status.TooCold,
				"$piece_plant_toocold"
			}
		};

		[HarmonyPrefix]
		private static bool AllInOne_BeginPlant(Player __instance, Piece piece, out int __state)
		{
			__state = __instance.m_placeRotation;
			return !PlacementController.IsPlanting || __instance != Player.m_localPlayer ||
				!piece || !ModUtils.IsPlantOrPickable(piece.gameObject);
		}

		internal static Status Rejection()
		{
			var states = GhostGrid.GhostPlacementStatus;
			if (!PlacementController.CanPlant(states[0])) return states[0];
			if (ModContext.config.PreventPartialPlanting)
				foreach (var status in states)
					if (status != Status.Healthy) return status;
			return Status.Healthy;
		}

		// Only TryPlacePiece starts a grid. Reuse the checks made immediately
		// before the root spawned, then recheck each target after authorization.
		[HarmonyPostfix]
		private static void AllInOne_FinishPlant(Player __instance, Piece piece, bool __result, int __state, bool __runOriginal)
		{
			if (!__runOriginal || __instance != Player.m_localPlayer || !ModContext.config.ModActive ||
				!piece || !ModUtils.HoldingCultivator || !ModUtils.IsPlantOrPickable(piece.gameObject) ||
				!PlacementState.PlacementGhost || !PlacementState.PlacementGhost.activeSelf ||
				PlacementController.IsPlanting || GhostGrid.Rebuilding) return;
			if (!__result)
			{
				var reason = Rejection();
				if (reason == Status.LackResources) ShowShortage(__instance);
				else if (reason != Status.Invalid && StatusMessages.TryGetValue(reason, out var text))
					__instance.Message(MessageHud.MessageType.Center, text);
				return;
			}
			__instance.m_placeRotation = __state;
			if (GhostGrid.MaxActiveGhosts < 1) return;
			GhostGrid.ValidExtraGhosts.Clear();
			bool shortfall = false;
			for (int i = 0; i < GhostGrid.MaxActiveGhosts; ++i)
			{
				var state = GhostGrid.GhostPlacementStatus[i + 1];
				if (state == Status.LackResources) shortfall = true;
				else if (PlacementController.CanPlant(state)) GhostGrid.ValidExtraGhosts.Add(GhostGrid.ExtraGhosts[i]);
			}
			if (shortfall) ShowShortage(__instance);
			if (GhostGrid.ValidExtraGhosts.Count > 0) PlacementController.Start(__instance, piece);
		}

		private static void ShowShortage(Player player) => player.Message(MessageHud.MessageType.Center,
			Loc.T("Planting.gridShortage", GhostGrid.MaxActiveGhosts + 1, GhostGrid.Affordable));
	}
}
