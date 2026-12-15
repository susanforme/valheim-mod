using System;
using System.Collections.Generic;
using HarmonyLib;
using Jotunn;
using Jotunn.Managers;
using PlanBuild.Utils;
using UnityEngine;

namespace PlanBuild.Plans;

internal static class PlanManager
{
	private static readonly int PlanHammerNameHash = "PlanHammer".GetStableHashCode();

	internal static void Init()
	{
		AllInOne.AllInOnePlugin.Log.LogInfo("Initializing PlanManager");
		PlanBlacklist.Init();
		if (!AllInOne.Settings.Dedicated) PlanCommands.Init();
		Patches.Harmony.PatchAll(typeof(PlanManager));
	}

	public static void UpdateKnownRecipes()
	{
		if (AllInOne.Settings.Dedicated || !PlanAuthority.Ready) return;
		var localPlayer = Player.m_localPlayer;
		if (!localPlayer) return;
		var table = PieceManager.Instance.GetPieceTable("_PlanHammerPieceTable");
		if (!table) return;

		// Valheim stores one known-recipe key for variants such as the three gifts.
		// Test each prefab independently, then update the shared key once.
		var known = new Dictionary<string, bool>(StringComparer.Ordinal);
		foreach (var plan in PlanDB.Instance.GetPlanPiecePrefabs())
		{
			if (!plan.Piece) continue;
			var name = plan.Piece.m_name;
			if (known.TryGetValue(name, out bool unlocked) && unlocked) continue;
			known[name] = plan.Piece.m_enabled && plan.OriginalPiece &&
				PlanAuthority.Allows(plan.OriginalPiece.gameObject, PlanAuthority.Admin) &&
				(Config.ShowAllPieces.Value || localPlayer.HaveRequirements(plan.OriginalPiece, Player.RequirementMode.IsKnown));
		}
		foreach (var entry in known)
		{
			if (entry.Value) localPlayer.m_knownRecipes.Add(entry.Key);
			else localPlayer.m_knownRecipes.Remove(entry.Key);
		}
		table.UpdateAvailable(localPlayer.m_knownRecipes, localPlayer, hideUnavailable: true, noPlacementCost: false);
	}

	public static void UpdateAllPlanPieceTextures()
	{
		Player localPlayer = Player.m_localPlayer;
		if ((bool)localPlayer && (bool)localPlayer.m_placementGhost && (localPlayer.m_placementGhost.name.StartsWith("piece_blueprint") || localPlayer.m_placementGhost.name.Split(new char[1] { '(' })[0].EndsWith("_planned")))
		{
			if (PlanCrystalPrefab.ShowRealTextures || !Config.ConfigTransparentGhostPlacement.Value)
			{
				ShaderHelper.UpdateTextures(localPlayer.m_placementGhost, ShaderHelper.ShaderState.Skuld);
			}
			else
			{
				ShaderHelper.UpdateTextures(localPlayer.m_placementGhost, ShaderHelper.ShaderState.Supported);
			}
		}
		PlanPiece[] array = UnityEngine.Object.FindObjectsByType<PlanPiece>(FindObjectsSortMode.None);
		foreach (PlanPiece planPiece in array)
		{
			planPiece.UpdateTextures();
		}
	}

	public static void UpdateAllPlanTotems()
	{
		PlanTotemPrefab.UpdateGlowColor(PlanTotemPrefab.PlanTotemKitbash?.Prefab);
		foreach (PlanTotem allPlanTotem in PlanTotem.m_allPlanTotems)
		{
			PlanTotemPrefab.UpdateGlowColor(allPlanTotem.gameObject);
		}
	}

	[HarmonyPatch(typeof(Player), "AddKnownPiece")]
	[HarmonyPrefix]
	private static bool Player_AddKnownPiece_Prefix(Piece piece)
	{
		if (Player.m_localPlayer && piece.name.EndsWith("_planned"))
		{
			Player.m_localPlayer.m_knownRecipes.Add(piece.m_name);
			return false;
		}
		return true;
	}

	[HarmonyPatch(typeof(Player), "HaveRequirements", new Type[]
	{
		typeof(Piece),
		typeof(Player.RequirementMode)
	})]
	[HarmonyPrefix]
	private static bool Player_HaveRequirements_Prefix(Player __instance, Piece piece, Player.RequirementMode mode, ref bool __result)
	{
		try
		{
			if ((bool)piece && PlanDB.Instance.FindOriginalByPrefabName(piece.gameObject.name, out var originalPiece))
			{
				if (!PlanAuthority.Ready || !PlanAuthority.Allows(originalPiece.gameObject, PlanAuthority.Admin))
				{
					__result = false;
					return false;
				}
				if (Config.ShowAllPieces.Value)
				{
					__result = true;
					return false;
				}
				__result = __instance.HaveRequirements(originalPiece, Player.RequirementMode.IsKnown);
				return false;
			}
		}
		catch (Exception arg)
		{
			AllInOne.AllInOnePlugin.Log.LogWarning($"Error while executing Player.HaveRequirements({piece},{mode}): {arg}");
		}
		return true;
	}

	[HarmonyPatch(typeof(Player), "SetupPlacementGhost")]
	[HarmonyPostfix]
	private static void Player_SetupPlacementGhost_Postfix(Player __instance)
	{
		if ((bool)__instance.m_placementGhost)
		{
			if (PlanCrystalPrefab.ShowRealTextures)
			{
				ShaderHelper.UpdateTextures(__instance.m_placementGhost, ShaderHelper.ShaderState.Skuld);
			}
			else if (Config.ConfigTransparentGhostPlacement.Value && (__instance.m_placementGhost.name.StartsWith("piece_blueprint") || __instance.m_placementGhost.name.Split(new char[1] { '(' })[0].EndsWith("_planned")))
			{
				ShaderHelper.UpdateTextures(__instance.m_placementGhost, ShaderHelper.ShaderState.Supported);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "SetupPlacementGhost")]
	[HarmonyFinalizer]
	private static Exception Player_SetupPlacementGhost_Finalizer(Exception __exception)
	{
		if (__exception != null)
		{
			AllInOne.AllInOnePlugin.Log.LogWarning($"Exception caught while executing Player.SetupPlacementGhost(): {__exception}");
		}
		return null;
	}

	[HarmonyPatch(typeof(Player), "CheckCanRemovePiece")]
	[HarmonyPrefix]
	private static bool Player_CheckCanRemovePiece_Prefix(Player __instance, Piece piece, ref bool __result)
	{
		bool flag = __instance.m_visEquipment.m_rightItem == PlanHammerNameHash;
		PlanPiece component;
		bool flag2 = piece.TryGetComponent<PlanPiece>(out component);
		if (flag)
		{
			__result = flag2;
			return false;
		}
		if (flag2)
		{
			__result = false;
			return false;
		}
		return true;
	}

	[HarmonyPatch(typeof(PieceTable), "GetPieceIndex")]
	[HarmonyPrefix]
	private static void PieceTable_GetPieceIndex_Prefix(PieceTable __instance, ref Piece p)
	{
		if ((bool)p && __instance.name == "_PlanHammerPieceTable" && PlanDB.Instance.FindPlanByPrefabName(p.gameObject.name, out var planPiecePrefab))
		{
			p = planPiecePrefab.Piece;
		}
	}

	[HarmonyPatch(typeof(DungeonDB), "Start")]
	[HarmonyPostfix]
	private static void DungeonDB_Start_Postfix()
	{
		PlanDB.Instance.ScanPieceTables();
	}
}
