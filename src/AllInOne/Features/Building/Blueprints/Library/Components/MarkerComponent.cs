using System;
using System.Linq;
using Jotunn.Managers;
using UnityEngine;

namespace PlanBuild.Blueprints.Components;

internal class MarkerComponent : SelectionToolComponentBase
{
	public string PieceInstanceName;

	public override void OnStart()
	{
		base.OnStart();
		SuppressGizmo = false;
	}

	public override void OnUpdatePlacement(Player self)
	{
		if (!self.m_placementMarkerInstance || !self.m_placementMarkerInstance.activeSelf)
		{
			return;
		}
		DisableSelectionProjector();
		float axis = Input.GetAxis("Mouse ScrollWheel");
		if (axis != 0f)
		{
			if (ZInput.GetButton(Config.ShiftModifierButton.Name))
			{
				UpdateCameraOffset(axis);
			}
			UndoRotation(self, axis);
		}
		if (ZInput.GetButtonDown("Remove") || ZInput.GetButtonDown("JoyRemove"))
		{
			Piece lastHoveredPiece = BlueprintManager.LastHoveredPiece;
			if ((bool)lastHoveredPiece && (lastHoveredPiece.name.StartsWith("piece_bpsnappoint", StringComparison.Ordinal) || lastHoveredPiece.name.StartsWith("piece_bpcenterpoint", StringComparison.Ordinal) || lastHoveredPiece.name.StartsWith("piece_bpterrainmod", StringComparison.Ordinal)))
			{
				PlanAuthority.Run(PlanAction.Rune, lastHoveredPiece.transform.position, () =>
				{
					if (lastHoveredPiece && PlanAuthority.Rune) lastHoveredPiece.GetComponent<WearNTear>().Destroy();
				});
			}
		}
	}

	public override void OnPlacePiece(Player self, Piece piece)
	{
		if ((bool)self.m_placementMarkerInstance && self.m_placementMarkerInstance.activeSelf && self.m_placementStatus == Player.PlacementStatus.Valid)
		{
			GameObject prefab = PrefabManager.Instance.GetPrefab(PieceInstanceName);
			Transform transform = self.m_placementGhost.transform;
			Vector3 position = transform.position;
			Quaternion rotation = transform.rotation;
			GameObject gameObject = UnityEngine.Object.Instantiate(prefab, position, rotation);
			Piece component = gameObject.GetComponent<Piece>();
			if (Selection.Instance.Any())
			{
				Selection.Instance.AddPiece(component);
			}
			UndoCreate action = new UndoCreate(new ZDO[1] { component.m_nview.m_zdo });
			BlueprintUndo.Add(action, PieceInstanceName == BlueprintAssets.PieceTerrainModInstanceName ? PlanAction.Terrain : 0, position);
		}
	}

	public override void UpdateDescription()
	{
	}
}
