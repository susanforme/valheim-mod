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
		private static void Prefix(Player __instance, out (Plant Plant, Heightmap.Biome Original) __state)
		{
			__state = default;
			if (__instance != Player.m_localPlayer) return;
			PrepareGrid(__instance);
			if (!CropRules.AnyBiome || !__instance.m_placementGhost ||
				!__instance.m_placementGhost.TryGetComponent<Plant>(out var plant)) return;
			__state = (plant, plant.m_biome);
			plant.m_biome = Heightmap.Biome.All;
		}

		private static void Finalizer((Plant Plant, Heightmap.Biome Original) __state)
		{
			if (__state.Plant) __state.Plant.m_biome = __state.Original;
		}

		private static void PrepareGrid(Player __instance)
		{
			if (__instance != Player.m_localPlayer || PlacementController.IsPlanting || !ModContext.config.ModActive ||
				!__instance.m_placementGhost || !ModUtils.HoldingCultivator) return;
			// The character may already hold a cultivator when the initial server snapshot arrives.
			if ((!PlacementState.PlacementGhost || GhostGrid.GhostPlacementStatus.Count != GhostGrid.MaxActiveGhosts + 1)
				&& ModUtils.IsPlantOrPickable(__instance.m_placementGhost))
				__instance.SetupPlacementGhost();
		}

		private static void Postfix(Player __instance)
		{
			if (__instance == Player.m_localPlayer && ModContext.config.ModActive && PlacementState.PlacementGhost &&
				!PlacementController.IsPlanting && !GhostGrid.Rebuilding)
			{
				PlacementState.Update(__instance.transform.position);
				GhostGrid.Update(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "TryPlacePiece")]
	private static class PlayerTryPlacePiece
	{
		private static readonly Dictionary<Status, string> StatusMessages = new Dictionary<Status, string>
		{
			{
				Status.LackResources,
				"$msg_missingrequirement"
			},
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

		private static bool Prefix(Player __instance, Piece piece, ref bool __result, out int __state)
		{
			__state = __instance.m_placeRotation;
			if (__instance != Player.m_localPlayer || !ModContext.config.ModActive || !piece ||
				!ModUtils.HoldingCultivator || !ModUtils.IsPlantOrPickable(piece.gameObject))
			{
				return true;
			}
			if (PlacementController.IsPlanting)
			{
				__result = false;
				return false;
			}
			if (!PlacementState.PlacementGhost || !PlacementState.PlacementGhost.activeSelf || GhostGrid.Rebuilding)
				return PreventPlacement(__instance, Status.Invalid, ref __result);
			GhostGrid.RefreshAll(__instance);
			if (GhostGrid.GhostPlacementStatus[0] == Status.Invalid)
				return PreventPlacement(__instance, Status.Invalid, ref __result);
			if (ModContext.config.PreventInvalidPlanting && GhostGrid.GhostPlacementStatus[0] != Status.Healthy)
				return PreventPlacement(__instance, GhostGrid.GhostPlacementStatus[0], ref __result);
			if (ModContext.config.PreventPartialPlanting)
			{
				foreach (Status item in GhostGrid.GhostPlacementStatus)
				{
					if (item != Status.Healthy && (item != Status.LackResources || !__instance.m_noPlacementCost))
					{
						return PreventPlacement(__instance, item, ref __result);
					}
				}
			}
			return true;
		}

		private static bool PreventPlacement(Player player, Status status, ref bool result)
		{
			if (StatusMessages.TryGetValue(status, out var value))
			{
				player.Message(MessageHud.MessageType.Center, value);
			}
			result = false;
			return false;
		}

		// Only start after the root succeeded. Direct PlacePiece calls (including replanting)
		// must never start a second grid.
		private static void Postfix(Player __instance, Piece piece, bool __result, int __state)
		{
			if (!__result || __instance != Player.m_localPlayer || !ModContext.config.ModActive ||
				!piece || !ModUtils.HoldingCultivator || !ModUtils.IsPlantOrPickable(piece.gameObject) ||
				!PlacementState.PlacementGhost || PlacementController.IsPlanting) return;
			__instance.m_placeRotation = __state;
			if (GhostGrid.MaxActiveGhosts < 1 || GhostGrid.Rebuilding) return;
			GhostGrid.RefreshAll(__instance);
			GhostGrid.ValidExtraGhosts.Clear();
			for (int i = 0; i < GhostGrid.MaxActiveGhosts; ++i)
			{
				var state = GhostGrid.GhostPlacementStatus[i + 1];
				if (state == Status.Healthy || (state != Status.Invalid && state != Status.LackResources && !ModContext.config.PreventInvalidPlanting))
					GhostGrid.ValidExtraGhosts.Add(GhostGrid.ExtraGhosts[i]);
			}
			if (GhostGrid.ValidExtraGhosts.Count > 0) PlacementController.Start(__instance, piece);
		}
	}
}
