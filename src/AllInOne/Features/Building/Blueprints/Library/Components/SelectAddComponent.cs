using UnityEngine;

namespace PlanBuild.Blueprints.Components;

internal class SelectAddComponent : SelectionToolComponentBase
{
	private Piece StartPiece;

	public override void OnUpdatePlacement(Player self)
	{
		if (!self.m_placementMarkerInstance || !self.m_placementMarkerInstance.activeSelf)
		{
			return;
		}
		bool button = ZInput.GetButton(Config.ShiftModifierButton.Name);
		bool button2 = ZInput.GetButton(Config.CtrlModifierButton.Name);
		bool button3 = ZInput.GetButton(Config.AltModifierButton.Name);
		if (button2 && !button3)
		{
			EnableSelectionProjector(self);
		}
		else
		{
			DisableSelectionProjector();
		}
		float axis = Input.GetAxis("Mouse ScrollWheel");
		if (axis != 0f)
		{
			if (button)
			{
				UpdateCameraOffset(axis);
			}
			else if (button2 && !button3)
			{
				UpdateSelectionRadius(axis);
			}
			UndoRotation(self, axis);
		}
		if (ZInput.GetButtonDown(Config.ToggleButton.Name))
		{
			Player.m_localPlayer.m_buildPieces.RightPiece();
			Player.m_localPlayer.SetupPlacementGhost();
		}
	}

	public override void OnPlacePiece(Player self, Piece piece)
	{
		if (!self.m_placementMarkerInstance || !self.m_placementMarkerInstance.activeSelf)
		{
			return;
		}
		bool button = ZInput.GetButton(Config.ShiftModifierButton.Name);
		bool button2 = ZInput.GetButton(Config.CtrlModifierButton.Name);
		bool button3 = ZInput.GetButton(Config.AltModifierButton.Name);
		if (button2)
		{
			Selection.Instance.AddPiecesInRadius(base.transform.position, ToolComponentBase.SelectionRadius);
		}
		else if ((bool)BlueprintManager.LastHoveredPiece && BlueprintManager.CanCapture(BlueprintManager.LastHoveredPiece))
		{
			if (button)
			{
				if (StartPiece == null)
				{
					Selection.Instance.AddPiece(BlueprintManager.LastHoveredPiece);
					StartPiece = BlueprintManager.LastHoveredPiece;
				}
				else
				{
					Selection.Instance.AddPiecesBetween(StartPiece, BlueprintManager.LastHoveredPiece);
					StartPiece = null;
				}
			}
			else if (button3)
			{
				Selection.Instance.AddGrowFromPiece(BlueprintManager.LastHoveredPiece);
			}
			else
			{
				Selection.Instance.AddPiece(BlueprintManager.LastHoveredPiece);
			}
		}
		UpdateDescription();
	}
}
