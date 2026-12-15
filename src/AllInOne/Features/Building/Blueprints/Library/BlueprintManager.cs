using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Jotunn;
using Jotunn.Managers;
using PlanBuild.Blueprints.Components;
using PlanBuild.Plans;
using UnityEngine;

namespace PlanBuild.Blueprints;

internal static class BlueprintManager
{
	public static BlueprintDictionary LocalBlueprints;

	public static BlueprintDictionary TemporaryBlueprints;

	public static BlueprintDictionary ServerBlueprints;

	public const float HighlightTimeout = 0.5f;

	public const float GhostTimeout = 10f;

	public static Piece LastHoveredPiece;

	private static float LastHighlightTime;

	private static float? OriginalPlaceDistance;

	private static readonly string[] FixedCategoryOrder = new string[3] { "Tools", "Clipboard", "Blueprints" };

	public static void Init()
	{
		AllInOne.AllInOnePlugin.Log.LogInfo("Initializing BlueprintManager");
		try
		{
			LocalBlueprints = new BlueprintDictionary();
			TemporaryBlueprints = new BlueprintDictionary();
			ServerBlueprints = new BlueprintDictionary();
			BlueprintSync.Init();
			if (AllInOne.Settings.Dedicated) return;
			Selection.Init();
			SelectionCommands.Init();
			BlueprintCommands.Init();
			UndoManager.Instance.CreateQueue(Config.BlueprintUndoQueueNameConfig.Value);
			Patches.Harmony.PatchAll(typeof(BlueprintManager));
			Patches.Harmony.PatchAll(typeof(ToolComponentBase));
			Patches.Harmony.PatchAll(typeof(BlueprintUndo));
			PlanningModule.Instance.StartCoroutine(watchdog());
		}
		catch (Exception arg)
		{
			AllInOne.AllInOnePlugin.Log.LogWarning($"Error caught while initializing: {arg}");
		}
		static IEnumerator watchdog()
		{
			while (true)
			{
				foreach (Blueprint item in from x in LocalBlueprints.Values.Concat(TemporaryBlueprints.Values)
					where x.GhostActiveTime > 0f
					select x)
				{
					if (Time.time - item.GhostActiveTime > 10f)
					{
						item.DestroyGhost();
					}
				}
				yield return new WaitForSeconds(10f);
			}
		}
	}

	public static bool CanCapture(Piece piece, bool onlyPlanned = false)
	{
		if (piece.name.StartsWith("piece_bpsnappoint") || piece.name.StartsWith("piece_bpcenterpoint"))
		{
			return true;
		}
		if (piece.name.StartsWith("piece_blueprint"))
		{
			return false;
		}
		if (!PlanAuthority.Admin && PlanBlacklist.Contains(piece))
		{
			return false;
		}
		if (!(piece.GetComponent<PlanPiece>() != null))
		{
			if (!onlyPlanned)
			{
				return PlanDB.Instance.CanCreatePlan(piece);
			}
			return false;
		}
		return true;
	}

	public static List<Piece> GetPiecesInRadius(Vector3 position, float radius, bool onlyPlanned = false)
	{
		List<Piece> list = new List<Piece>();
		foreach (Piece s_allPiece in Piece.s_allPieces)
		{
			Vector3 position2 = s_allPiece.transform.position;
			if (Vector2.Distance(new Vector2(position.x, position.z), new Vector2(position2.x, position2.z)) <= radius && CanCapture(s_allPiece, onlyPlanned))
			{
				list.Add(s_allPiece);
			}
		}
		return list;
	}

	public static void HighlightPiecesInRadius(Vector3 startPosition, float radius, Color color, bool onlyPlanned = false)
	{
		if (Time.time < LastHighlightTime + 0.5f)
		{
			return;
		}
		foreach (Piece item in GetPiecesInRadius(startPosition, radius, onlyPlanned))
		{
			if (item.TryGetComponent<WearNTear>(out var component))
			{
				component.Highlight(color, 0.6f);
			}
		}
		LastHighlightTime = Time.time;
	}

	public static void HighlightHoveredPiece(Color color, bool onlyPlanned = false)
	{
		if (Time.time < LastHighlightTime + 0.5f)
		{
			return;
		}
		if ((bool)LastHoveredPiece)
		{
			if (onlyPlanned && !LastHoveredPiece.GetComponent<PlanPiece>())
			{
				return;
			}
			if (LastHoveredPiece.TryGetComponent<WearNTear>(out var component))
			{
				component.Highlight(color, 0.6f);
			}
		}
		LastHighlightTime = Time.time;
	}

	public static GameObject GetGameObject(ZDOID zdoid, bool required = false)
	{
		GameObject gameObject = ZNetScene.instance.FindInstance(zdoid);
		if ((bool)gameObject)
		{
			return gameObject;
		}
		if (!required)
		{
			return null;
		}
		return ZNetScene.instance.CreateObject(ZDOMan.instance.GetZDO(zdoid));
	}

	internal static void RefreshDistance()
	{
		var player = Player.m_localPlayer;
		if (player && OriginalPlaceDistance.HasValue && player.m_rightItem?.m_shared.m_name == BlueprintAssets.BlueprintRuneItemName)
			player.m_maxPlaceDistance = Config.RayDistanceConfig.Value;
	}

	public static bool ClearClipboard()
	{
		if (TemporaryBlueprints.Count == 0)
		{
			return false;
		}
		foreach (KeyValuePair<string, Blueprint> temporaryBlueprint in TemporaryBlueprints)
		{
			temporaryBlueprint.Value.DestroyBlueprint(deleteFile: false);
		}
		TemporaryBlueprints.Clear();
		Player.m_localPlayer.UpdateKnownRecipesList();
		Player.m_localPlayer.UpdateAvailablePiecesList();
		BlueprintGUI.RefreshBlueprints(BlueprintLocation.Temporary);
		return true;
	}

	public static void RegisterKnownBlueprints()
	{
		if (!Player.m_localPlayer)
		{
			return;
		}
		AllInOne.AllInOnePlugin.Log.LogInfo("Registering known blueprints");
		foreach (Blueprint value in LocalBlueprints.Values)
		{
			value.CreatePiece();
		}
		Player.m_localPlayer.UpdateKnownRecipesList();
		Player.m_localPlayer.UpdateAvailablePiecesList();
	}

	[HarmonyPatch(typeof(Player), "OnSpawned")]
	[HarmonyPostfix]
	private static void Player_OnSpawned_Postfix(Player __instance)
	{
		if (__instance == Player.m_localPlayer)
		{
			RegisterKnownBlueprints();
			if (!Config.AllowBlueprintRune.Value && !PlanAuthority.Admin)
			{
				Player.m_localPlayer.SetBuildCategory(0);
				Player.m_localPlayer.SetSelectedPiece(new Vector2Int(9, 9));
			}
		}
	}

	[HarmonyPatch(typeof(PieceTable), "UpdateAvailable")]
	[HarmonyPrefix]
	private static void PieceTable_UpdateAvailable_Prefix(PieceTable __instance)
	{
		if (__instance.name.Equals("_BlueprintPieceTable"))
		{
			Dictionary<Piece.PieceCategory, string> categoryNames = PieceManager.Instance.GetPieceCategoriesMap();
			List<GameObject> collection = (from prefab in __instance.m_pieces
				orderby CategorySortKey(prefab, categoryNames), (!IsBlueprintPiece(prefab) || !prefab.TryGetComponent<Piece>(out var component)) ? string.Empty : component.m_name
				select prefab).ToList();
			__instance.m_pieces.Clear();
			__instance.m_pieces.AddRange(collection);
		}
	}

	private static (int, string) CategorySortKey(GameObject prefab, Dictionary<Piece.PieceCategory, string> categoryNames)
	{
		if (!prefab || !prefab.TryGetComponent<Piece>(out var component) || !categoryNames.TryGetValue(component.m_category, out var value))
		{
			return (FixedCategoryOrder.Length + 1, string.Empty);
		}
		int num = Array.IndexOf(FixedCategoryOrder, value);
		if (num < 0)
		{
			return (FixedCategoryOrder.Length, value);
		}
		return (num, string.Empty);
	}

	private static bool IsBlueprintPiece(GameObject prefab)
	{
		if ((bool)prefab)
		{
			return prefab.name.StartsWith("piece_blueprint:", StringComparison.Ordinal);
		}
		return false;
	}

	[HarmonyPatch(typeof(Player), "SetupPlacementGhost")]
	[HarmonyPrefix]
	private static void Player_SetupPlacementGhost_Prefix(Player __instance)
	{
		if (!(__instance.m_buildPieces == null))
		{
			GameObject selectedPrefab = __instance.m_buildPieces.GetSelectedPrefab();
			if ((bool)selectedPrefab && TryGetBlueprint(selectedPrefab.name, out var blueprint))
			{
				blueprint.InstantiateGhost();
			}
		}
	}

	[HarmonyPatch(typeof(Player), "SetupPlacementGhost")]
	[HarmonyPostfix]
	private static void Player_SetupPlacementGhost_Postfix(Player __instance)
	{
		GameObject placementGhost = __instance.m_placementGhost;
		if ((bool)placementGhost && TryGetBlueprint(placementGhost.name, out var blueprint) && blueprint.IsMirrored)
		{
			BlueprintMirror.MirrorChildren(placementGhost.transform);
		}
	}

	[HarmonyPatch(typeof(Hud), "SetupPieceInfo")]
	[HarmonyPostfix]
	private static void Hud_SetupPieceInfo_Postfix(Hud __instance, Piece piece)
	{
		if ((bool)piece && TryGetBlueprint(piece.name, out var blueprint))
		{
			if (blueprint.IsMirrored)
			{
				__instance.m_buildSelection.text = Localization.instance.Localize("$bp_mirrored_view", __instance.m_buildSelection.text);
			}
			if (Config.ShowMaterialCostConfig.Value)
			{
				__instance.m_pieceDescription.text = Localization.instance.Localize(blueprint.GetDescriptionWithMaterialCost());
			}
		}
	}

	internal static void ToggleMirrorView(Player player, Blueprint bp)
	{
		BlueprintMirror.MirrorChildren(player.m_placementGhost.transform);
		bp.SetMirrorView(!bp.IsMirrored);
		MessageHud.instance.ShowMessage(MessageHud.MessageType.TopLeft, bp.IsMirrored ? "$msg_bpmirrored" : "$msg_bpunmirrored");
	}

	internal static void OnMirrorOverridesChanged()
	{
		BlueprintMirror.ClearCorrections();
		foreach (Blueprint item in from x in LocalBlueprints.Values.Concat(TemporaryBlueprints.Values)
			where x.IsMirrored
			select x)
		{
			item.SetMirrorView(mirrored: true);
		}
		Player localPlayer = Player.m_localPlayer;
		if ((bool)localPlayer && (bool)localPlayer.m_placementGhost && TryGetBlueprint(localPlayer.m_placementGhost.name, out var blueprint) && blueprint.IsMirrored)
		{
			localPlayer.SetupPlacementGhost();
		}
	}

	internal static Blueprint CreateMirroredCopy(Blueprint source)
	{
		bool flag = source.ID.StartsWith("__", StringComparison.Ordinal);
		string name = BlueprintMirror.MirroredName(source.Name);
		string text = BlueprintMirror.MirroredID(source.ID);
		TryGetBlueprintByID(text, out var blueprint);
		byte[] array = source.ToBlob();
		if (array == null)
		{
			return null;
		}
		Blueprint blueprint2 = Blueprint.FromBlob(text, array);
		blueprint2.Name = name;
		blueprint2.MirrorEntries();
		Piece piece = Player.m_localPlayer.m_buildPieces?.GetSelectedPiece();
		bool flag2 = false;
		if (blueprint != null)
		{
			flag2 = (bool)piece && piece == blueprint.PiecePrefab;
			blueprint.DestroyBlueprint();
			(flag ? TemporaryBlueprints : LocalBlueprints).Remove(text);
		}
		if (flag)
		{
			blueprint2.Category = "Clipboard";
			SelectionTools.AddToClipboard(blueprint2, select: false);
		}
		else
		{
			if (!blueprint2.ToFile())
			{
				return null;
			}
			blueprint2.CreatePiece();
			LocalBlueprints.Add(blueprint2.ID, blueprint2);
			blueprint2.CreateThumbnail();
			RegisterKnownBlueprints();
			BlueprintGUI.RefreshBlueprints(BlueprintLocation.Local);
		}
		if (flag2)
		{
			if (Player.m_localPlayer.SetSelectedPiece(blueprint2.PiecePrefab))
			{
				Player.m_localPlayer.SetupPlacementGhost();
			}
		}
		else if ((bool)piece)
		{
			Player.m_localPlayer.SetSelectedPiece(piece);
		}
		return blueprint2;
	}

	[HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
	[HarmonyPrefix]
	private static void Player_UpdatePlacementGhost_Prefix(Player __instance)
	{
		if (!(__instance.m_buildPieces == null))
		{
			GameObject selectedPrefab = __instance.m_buildPieces.GetSelectedPrefab();
			if ((bool)selectedPrefab && TryGetBlueprint(selectedPrefab.name, out var blueprint))
			{
				blueprint.GhostActiveTime = Time.time;
			}
		}
	}

	[HarmonyPatch(typeof(Player), "PieceRayTest")]
	[HarmonyPostfix]
	private static void Player_PieceRayTest_Postfix(Piece piece)
	{
		LastHoveredPiece = piece;
	}

	[HarmonyPatch(typeof(Humanoid), "EquipItem")]
	[HarmonyPostfix]
	private static void Humanoid_EquipItem_Postfix(bool __result)
	{
		if (!__result || !(Player.m_localPlayer?.m_rightItem?.m_shared.m_name == "$item_blueprintrune"))
		{
			return;
		}
		if (!OriginalPlaceDistance.HasValue)
		{
			OriginalPlaceDistance = Math.Max(Player.m_localPlayer.m_maxPlaceDistance, 8f);
		}
		Player.m_localPlayer.m_maxPlaceDistance = Config.RayDistanceConfig.Value;
		Transform transform = Hud.instance.m_buildHud.transform.Find("SelectedInfo/selected_piece/piece_description");
		if (transform is RectTransform rectTransform)
		{
			rectTransform.pivot = new Vector2(0.5f, 1f);
			rectTransform.anchoredPosition = new Vector2(rectTransform.anchoredPosition.x, -30f);
			rectTransform.sizeDelta = new Vector2(rectTransform.sizeDelta.x, 110f);
		}
		if (!Config.AllowBlueprintRune.Value && !PlanAuthority.Admin)
		{
			if (Hud.IsPieceSelectionVisible())
			{
				Hud.HidePieceSelection();
			}
			Player.m_localPlayer.SetBuildCategory(0);
			Player.m_localPlayer.SetSelectedPiece(new Vector2Int(9, 9));
		}
	}

	[HarmonyPatch(typeof(Humanoid), "UnequipItem")]
	[HarmonyPostfix]
	private static void Humanoid_UnequipItem_Postfix(ItemDrop.ItemData item)
	{
		if ((bool)Player.m_localPlayer && item != null && item.m_shared.m_name == "$item_blueprintrune")
		{
			if (OriginalPlaceDistance.HasValue)
			{
				Player.m_localPlayer.m_maxPlaceDistance = OriginalPlaceDistance.Value;
				OriginalPlaceDistance = null;
			}
			Transform transform = Hud.instance.m_buildHud.transform.Find("SelectedInfo/selected_piece/piece_description");
			if (transform is RectTransform rectTransform)
			{
				rectTransform.sizeDelta = new Vector2(rectTransform.sizeDelta.x, 36.5f);
			}
		}
	}

	[HarmonyPatch(typeof(Hud), "TogglePieceSelection")]
	[HarmonyPrefix]
	private static bool Hud_TogglePieceSelection_Prefix()
	{
		if (Player.m_localPlayer.m_rightItem?.m_shared.m_name == "$item_blueprintrune" && !Hud.IsPieceSelectionVisible() && !Config.AllowBlueprintRune.Value && !PlanAuthority.Admin)
		{
			MessageHud.instance.ShowMessage(MessageHud.MessageType.Center, "$msg_blueprintrune_disabled");
			Player.m_localPlayer.SetBuildCategory(0);
			Player.m_localPlayer.SetSelectedPiece(new Vector2Int(9, 9));
			return false;
		}
		return true;
	}

	[HarmonyPatch(typeof(Piece), "Awake")]
	[HarmonyPostfix]
	private static void Piece_Awake_Postfix(Piece __instance)
	{
		Selection.Instance.OnPieceAwake(__instance);
	}

	[HarmonyPatch(typeof(Piece), "OnDestroy")]
	[HarmonyPostfix]
	private static void Piece_OnDestroy_Postfix(Piece __instance)
	{
		Selection.Instance.OnPieceUnload(__instance);
	}

	[HarmonyPatch(typeof(ZNetScene), "Shutdown")]
	[HarmonyPostfix]
	private static void ZNetScene_Shutdown_Postfix()
	{
		foreach (KeyValuePair<string, Blueprint> temporaryBlueprint in TemporaryBlueprints)
		{
			temporaryBlueprint.Value.DestroyBlueprint(deleteFile: false);
		}
		TemporaryBlueprints.Clear();
		if (Player.m_localPlayer && OriginalPlaceDistance.HasValue)
			Player.m_localPlayer.m_maxPlaceDistance = OriginalPlaceDistance.Value;
		OriginalPlaceDistance = null;
		LastHoveredPiece = null;
		ToolComponentBase.CameraOffset = 0;
		ToolComponentBase.PlacementOffset = ToolComponentBase.MarkerOffset = Vector3.zero;
		PlanCrystalPrefab.ShowRealTextures = false;
		BlueprintMirror.ClearCorrections();
		foreach (var bp in LocalBlueprints.Values)
		{
			if (bp.IsMirrored) bp.SetMirrorView(false);
			bp.DestroyGhost();
		}
		Selection.Instance.Clear();
	}

	public static bool TryGetBlueprint(string prefabName, out Blueprint blueprint)
	{
		blueprint = null;
		if (string.IsNullOrEmpty(prefabName) || !prefabName.StartsWith("piece_blueprint:", StringComparison.Ordinal))
		{
			return false;
		}
		return TryGetBlueprintByID(Blueprint.UnescapePrefabID(prefabName.Substring("piece_blueprint:".Length)), out blueprint);
	}

	public static bool TryGetBlueprintByID(string id, out Blueprint blueprint)
	{
		blueprint = null;
		if (string.IsNullOrEmpty(id))
		{
			return false;
		}
		BlueprintDictionary blueprintDictionary = (id.StartsWith("__", StringComparison.Ordinal) ? TemporaryBlueprints : LocalBlueprints);
		return blueprintDictionary.TryGetValue(id, out blueprint);
	}

	[HarmonyPatch(typeof(Hud), "UpdateBuild")]
	[HarmonyPostfix]
	private static void Hud_UpdateBuild_Postfix(Hud __instance)
	{
		Piece hoveredPiece = __instance.m_hoveredPiece;
		if (!Config.TooltipEnabledConfig.Value || !Hud.IsPieceSelectionVisible() || !hoveredPiece || !TryGetBlueprint(hoveredPiece.name, out var blueprint) || blueprint.Thumbnail == null)
		{
			BlueprintTooltipGUI.Hide();
		}
		else
		{
			BlueprintTooltipGUI.Show(blueprint, hoveredPiece.m_icon, __instance.m_buildUi.m_currentHoveredPieceButton);
		}
	}
}
