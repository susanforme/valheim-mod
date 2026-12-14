using PlanBuild.Plans;
using UnityEngine;

namespace PlanBuild.Blueprints.Components;

internal class DeletePlansComponent : ToolComponentBase
{
	public override void OnUpdatePlacement(Player self)
	{
		if (!self.m_placementMarkerInstance || !self.m_placementMarkerInstance.activeSelf)
		{
			return;
		}
		if (ZInput.GetButton(Config.CtrlModifierButton.Name))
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
			if (ZInput.GetButton(Config.ShiftModifierButton.Name))
			{
				UpdateCameraOffset(axis);
			}
			else if (ZInput.GetButton(Config.CtrlModifierButton.Name))
			{
				UpdateSelectionRadius(axis);
			}
			UndoRotation(self, axis);
		}
		if (ZInput.GetButton(Config.CtrlModifierButton.Name))
		{
			BlueprintManager.HighlightPiecesInRadius(self.m_placementMarkerInstance.transform.position, ToolComponentBase.SelectionRadius, Color.red, onlyPlanned: true);
		}
		else
		{
			BlueprintManager.HighlightHoveredPiece(Color.red, onlyPlanned: true);
		}
	}

	public override void OnPlacePiece(Player self, Piece piece)
	{
		if ((bool)self.m_placementMarkerInstance && self.m_placementMarkerInstance.activeSelf)
		{
			if (ZInput.GetButton(Config.CtrlModifierButton.Name))
			{
				DeletePlans(self);
			}
			else
			{
				UndoPiece();
			}
		}
	}

	private void UndoPiece()
	{
		if ((bool)BlueprintManager.LastHoveredPiece && BlueprintManager.LastHoveredPiece.TryGetComponent<PlanPiece>(out var component))
		{
			component.m_wearNTear.Remove();
		}
	}

	private void DeletePlans(Player self)
	{
		Vector3 position = self.m_placementMarkerInstance.transform.position;
		int num = 0;
		foreach (Piece item in BlueprintManager.GetPiecesInRadius(position, ToolComponentBase.SelectionRadius, onlyPlanned: true))
		{
			item.GetComponent<PlanPiece>().m_wearNTear.Remove();
			num++;
		}
		self.Message(MessageHud.MessageType.Center, Localization.instance.Localize("$msg_removed_plans", num.ToString()));
	}
}
