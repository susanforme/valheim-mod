using System.Linq;
using UnityEngine;

namespace PlanBuild.Blueprints.Components;

internal class CaptureComponent : ToolComponentBase
{
	public override void OnUpdatePlacement(Player self)
	{
		if (!self.m_placementMarkerInstance || !self.m_placementMarkerInstance.activeSelf)
		{
			return;
		}
		EnableSelectionProjector(self);
		float axis = Input.GetAxis("Mouse ScrollWheel");
		if (axis != 0f)
		{
			if (ZInput.GetButton(Config.ShiftModifierButton.Name))
			{
				UpdateCameraOffset(axis);
			}
			else
			{
				UpdateSelectionRadius(axis);
			}
			UndoRotation(self, axis);
		}
		if (ZInput.GetButton(Config.CtrlModifierButton.Name))
		{
			BlueprintManager.HighlightPiecesInRadius(self.m_placementMarkerInstance.transform.position, ToolComponentBase.SelectionRadius, Color.green);
		}
	}

	public override void OnPlacePiece(Player self, Piece piece)
	{
		if ((bool)self.m_placementMarkerInstance && self.m_placementMarkerInstance.activeSelf)
		{
			MakeBlueprint(self);
		}
	}

	private void MakeBlueprint(Player self)
	{
		Vector3 position = self.m_placementMarkerInstance.transform.position;
		Selection selection = new Selection();
		selection.AddPiecesInRadius(position, ToolComponentBase.SelectionRadius);
		if (selection.Any())
		{
			bool button = ZInput.GetButton(Config.AltModifierButton.Name);
			SelectionTools.SaveWithGUI(selection, button, keepMarkers: false);
		}
	}
}
