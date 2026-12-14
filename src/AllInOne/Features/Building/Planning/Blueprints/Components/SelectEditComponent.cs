using System.Linq;
using UnityEngine;

namespace PlanBuild.Blueprints.Components;

internal class SelectEditComponent : SelectionToolComponentBase
{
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
	}

	public override void OnPlacePiece(Player self, Piece piece)
	{
		if (!Selection.Instance.Any())
		{
			MessageHud.instance.ShowMessage(MessageHud.MessageType.Center, Localization.instance.Localize("$msg_blueprint_select_empty"));
		}
		else
		{
			SelectionGUI.Instance.Show();
		}
	}
}
