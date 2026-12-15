using System;
using System.Collections.Generic;
using HarmonyLib;
using Jotunn;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace PlanBuild.Plans;

internal class PlanHammerPrefab
{
	public const string PlanHammerName = "PlanHammer";

	public const string PlanHammerItemName = "$item_plan_hammer";

	public const string PieceTableName = "_PlanHammerPieceTable";

	public const string PieceDeletePlansName = "piece_plan_delete";

	private static Sprite HammerIcon;

	private static GameObject PieceDeletePlansPrefab;

	private static CustomItem PlanHammerItem;

	private static Piece LastHoveredPiece;
	private static bool placing;
	private static readonly Func<Player, Piece, bool> Place = AccessTools.MethodDelegate<Func<Player, Piece, bool>>(
		AccessTools.Method(typeof(Player), "TryPlacePiece", new[] { typeof(Piece) }));

	public static void Create(AssetBundle planbuildBundle)
	{
		HammerIcon = planbuildBundle.LoadAsset<Sprite>("plan_hammer");
		PieceDeletePlansPrefab = planbuildBundle.LoadAsset<GameObject>("piece_plan_delete");
		PrefabManager.OnVanillaPrefabsAvailable += CreatePlanHammerItem;
		PieceManager.OnPiecesRegistered += CreatePlanTable;
		GUIManager.OnCustomGUIAvailable += CreateCustomKeyHints;
		Patches.Harmony.PatchAll(typeof(PlanHammerPrefab));
	}

	private static void CreatePlanHammerItem()
	{
		try
		{
			AllInOne.AllInOnePlugin.Log.LogDebug("Creating PlanHammer item");
			PlanHammerItem = new CustomItem("PlanHammer", "Hammer", new ItemConfig
			{
				Name = "$item_plan_hammer",
				Description = "$item_plan_hammer_description",
				Icons = new Sprite[1] { HammerIcon },
				Requirements = new RequirementConfig[1]
				{
					new RequirementConfig
					{
						Item = "Wood",
						Amount = 1
					}
				}
			});
			ItemManager.Instance.AddItem(PlanHammerItem);
			ItemDrop.ItemData.SharedData shared = PlanHammerItem.ItemDrop.m_itemData.m_shared;
			shared.m_useDurability = false;
			shared.m_maxQuality = 1;
			shared.m_weight = 0f;
			shared.m_buildPieces = null;
		}
		catch (Exception arg)
		{
			AllInOne.AllInOnePlugin.Log.LogWarning($"Error caught while creating the PlanHammer item: {arg}");
		}
		finally
		{
			PrefabManager.OnVanillaPrefabsAvailable -= CreatePlanHammerItem;
		}
	}

	private static void CreatePlanTable()
	{
		try
		{
			AllInOne.AllInOnePlugin.Log.LogDebug("Creating PlanHammer piece table");
			CustomPieceTable customPieceTable = new CustomPieceTable("_PlanHammerPieceTable", new PieceTableConfig
			{
				CanRemovePieces = true
			});
			PieceManager.Instance.AddPieceTable(customPieceTable);
			for (int i = customPieceTable.PieceTable.m_availablePiecesByCategory.Count; i < 100; i++)
			{
				customPieceTable.PieceTable.m_availablePiecesByCategory.Add(new List<Piece>());
			}
			Array.Resize(ref customPieceTable.PieceTable.m_selectedPiece, customPieceTable.PieceTable.m_availablePiecesByCategory.Count);
			PlanHammerItem.ItemDrop.m_itemData.m_shared.m_buildPieces = customPieceTable.PieceTable;
			CustomPiece customPiece = new CustomPiece(PieceDeletePlansPrefab, "_PlanHammerPieceTable", fixReference: false);
			PieceManager.Instance.AddPiece(customPiece);
			PieceManager.Instance.RegisterPieceInPieceTable(PieceDeletePlansPrefab, "_PlanHammerPieceTable", "All");
		}
		catch (Exception arg)
		{
			AllInOne.AllInOnePlugin.Log.LogWarning($"Error caught while creating the PlanHammer table: {arg}");
		}
		finally
		{
			PieceManager.OnPiecesRegistered -= CreatePlanTable;
		}
	}

	private static void CreateCustomKeyHints()
	{
		KeyHintManager.Instance.AddKeyHint(new KeyHintConfig
		{
			Item = "PlanHammer",
			Piece = "piece_plan_delete",
			ButtonConfigs = new ButtonConfig[1]
			{
				new ButtonConfig
				{
					Name = "Attack",
					HintToken = "$hud_plandelete"
				}
			}
		});
		GUIManager.OnCustomGUIAvailable -= CreateCustomKeyHints;
	}

	private static bool IsDeletePlansActive(Player player)
	{
		if ((bool)player.m_placementGhost)
		{
			return player.m_placementGhost.name.StartsWith("piece_plan_delete", StringComparison.Ordinal);
		}
		return false;
	}

	[HarmonyPatch(typeof(Player), "PieceRayTest")]
	[HarmonyPostfix]
	private static void Player_PieceRayTest_Postfix(Player __instance, Piece piece)
	{
		if (IsDeletePlansActive(__instance))
		{
			LastHoveredPiece = piece;
		}
	}

	[HarmonyPatch(typeof(Player), "TryPlacePiece")]
	[HarmonyPrefix]
	private static bool Player_TryPlacePiece_Prefix(Player __instance, Piece piece, ref bool __result)
	{
		if (piece && piece.TryGetComponent<PlanPiece>(out var plan))
		{
			if (!PlanAuthority.Ready || !PlanAuthority.Allows(plan.originalPiece.gameObject, PlanAuthority.Admin) || !__instance.m_placementGhost) return false;
			if (ZNet.instance.IsServer() || placing) return true;
			var point = __instance.m_placementGhost.transform.position;
			PlanAuthority.Run(PlanAction.Hammer, point, () =>
			{
				if (!__instance || __instance != Player.m_localPlayer || __instance.IsDead() || !__instance.m_placementGhost ||
					__instance.GetSelectedPiece() != piece || !__instance.HaveRequirements(piece, Player.RequirementMode.CanBuild) ||
					__instance.GetPlacementStatus() != Player.PlacementStatus.Valid ||
					Vector3.Distance(point, __instance.m_placementGhost.transform.position) > 1f) return;
				placing = true;
				try { Place(__instance, piece); }
				finally { placing = false; }
			}, prefab: piece.name);
			__result = false;
			return false;
		}
		if (!IsDeletePlansActive(__instance))
		{
			return true;
		}
		if ((bool)LastHoveredPiece && LastHoveredPiece.TryGetComponent<PlanPiece>(out var component))
		{
			PlanAuthority.Interact(PlanAction.Plan, component.View, () =>
			{
				if (component && component.Owned) component.m_wearNTear.Remove();
			});
		}
		__result = false;
		return false;
	}
}
