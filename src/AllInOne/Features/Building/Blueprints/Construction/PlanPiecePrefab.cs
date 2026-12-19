using System;
using System.Collections.Generic;
using System.Linq;
using Jotunn;
using Jotunn.Entities;
using Jotunn.Utils;
using TMPro;
using UnityEngine;

namespace PlanBuild.Plans;

internal class PlanPiecePrefab : CustomPiece
{
	public const string PlannedSuffix = "_planned";

	public Piece OriginalPiece;

	public int OriginalHash;

	private static readonly List<Type> TypesToKeepInChildren = new List<Type>
	{
		typeof(ZNetView),
		typeof(WearNTear),
		typeof(Piece),
		typeof(Interactable),
		typeof(Hoverable),
		typeof(PlanPiece),
		typeof(ItemDrop)
	};

	public static int PlanLayer = LayerMask.NameToLayer("piece_nonsolid");

	public static int PlaceRayMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid", "terrain", "vehicle");

	// Jötunn validates icons even on headless servers, where the client renderer never runs.
	internal static Sprite PlanIcon(Piece original)
	{
		if (original.m_icon) return original.m_icon;
		if (original.TryGetComponent<Pickable>(out var pickable) && pickable.m_itemPrefab &&
			pickable.m_itemPrefab.TryGetComponent<ItemDrop>(out var drop))
		{
			var icon = drop.m_itemData.GetIcon();
			if (icon) return icon;
		}
		return Blueprints.BlueprintAssets.BlueprintIcon;
	}

	public PlanPiecePrefab(Piece piece)
		: base(piece.gameObject.name + "_planned", piece.gameObject.name, "_PlanHammerPieceTable")
	{
		OriginalPiece = piece;
		OriginalHash = piece.name.GetStableHashCode();
		base.Piece.m_name = Localization.instance.Localize("$item_plan_piece_name", OriginalPiece.m_name);
		base.Piece.m_description = Localization.instance.Localize("$item_plan_piece_description", OriginalPiece.m_name);
		base.Piece.m_resources = Array.Empty<Piece.Requirement>();
		base.Piece.m_craftingStation = null;
		base.Piece.m_placeEffect.m_effectPrefabs = Array.Empty<EffectList.EffectData>();
		base.Piece.m_comfort = 0;
		base.Piece.m_canBeRemoved = true;
		base.Piece.m_randomTarget = false;
		base.Piece.m_primaryTarget = false;
		base.Piece.m_enabled = OriginalPiece.m_enabled;
		base.Piece.m_category = ((OriginalPiece.m_category != Piece.PieceCategory.Max) ? OriginalPiece.m_category : Piece.PieceCategory.Misc);
		base.Piece.m_groundOnly = OriginalPiece.m_groundOnly;
		base.Piece.m_groundPiece = OriginalPiece.m_groundPiece;
		base.Piece.m_icon = PlanIcon(OriginalPiece);
		base.Piece.m_inCeilingOnly = OriginalPiece.m_inCeilingOnly;
		base.Piece.m_isUpgrade = OriginalPiece.m_isUpgrade;
		base.Piece.m_haveCenter = OriginalPiece.m_haveCenter;
		base.Piece.m_dlc = OriginalPiece.m_dlc;
		base.Piece.m_allowAltGroundPlacement = OriginalPiece.m_allowAltGroundPlacement;
		base.Piece.m_allowedInDungeons = OriginalPiece.m_allowedInDungeons;
		base.PieceTable = "_PlanHammerPieceTable";
		WearNTear orAddComponent = base.PiecePrefab.GetOrAddComponent<WearNTear>();
		orAddComponent.m_noSupportWear = true;
		orAddComponent.m_noRoofWear = false;
		orAddComponent.m_autoCreateFragments = false;
		orAddComponent.m_supports = true;
		orAddComponent.m_hitEffect = new EffectList();
		orAddComponent.m_hitNoise = 0f;
		orAddComponent.m_destroyedEffect = new EffectList();
		orAddComponent.m_destroyNoise = 0f;
		PlanPiece planPiece = base.PiecePrefab.AddComponent<PlanPiece>();
		planPiece.originalPiece = OriginalPiece;
		DisablePiece(base.PiecePrefab);
	}

	public void DisablePiece(GameObject gameObject)
	{
		gameObject.layer = PlanLayer;
		EffectArea[] componentsInChildren = gameObject.GetComponentsInChildren<EffectArea>();
		foreach (EffectArea effectArea in componentsInChildren)
		{
			UnityEngine.Object.DestroyImmediate(effectArea.gameObject);
		}
		MonoBehaviour[] componentsInChildren2 = gameObject.GetComponentsInChildren<MonoBehaviour>();
		foreach (MonoBehaviour component in componentsInChildren2)
		{
			if (!(component == null) && !(component is TMP_Text) && !TypesToKeepInChildren.Any((Type x) => x.IsSameOrSubclass(component.GetType())))
			{
				UnityEngine.Object.DestroyImmediate(component);
			}
		}
	}
}
