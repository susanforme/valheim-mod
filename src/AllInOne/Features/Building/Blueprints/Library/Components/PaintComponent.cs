using System.Collections;
using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;

namespace PlanBuild.Blueprints.Components;

internal class PaintComponent : ToolComponentBase
{
	public override void OnUpdatePlacement(Player self)
	{
		if (!self.m_placementMarkerInstance || !self.m_placementMarkerInstance.activeSelf)
		{
			return;
		}
		EnableSelectionProjector(self, enableMask: true);
		float axis = Input.GetAxis("Mouse ScrollWheel");
		if (axis != 0f)
		{
			bool button = ZInput.GetButton(Config.CtrlModifierButton.Name);
			bool button2 = ZInput.GetButton(Config.AltModifierButton.Name);
			bool button3 = ZInput.GetButton(Config.ShiftModifierButton.Name);
			if (button3 && button)
			{
				UpdateSelectionWidth(axis);
				UndoRotation(self, axis);
			}
			else if (button3 && button2)
			{
				UpdateSelectionDepth(axis);
				UndoRotation(self, axis);
			}
			else if (button3)
			{
				UpdateCameraOffset(axis);
				UndoRotation(self, axis);
			}
			else if (button)
			{
				UpdateSelectionRotation(axis);
				UndoRotation(self, axis);
			}
			else
			{
				UpdateSelectionRadius(axis);
				UndoRotation(self, axis);
			}
		}
		if (ZInput.GetButtonDown(Config.ToggleButton.Name))
		{
			ToolComponentBase.SelectionProjector.SwitchShape();
		}
	}

	public override void OnPlacePiece(Player self, Piece piece)
	{
		if ((bool)self.m_placementMarkerInstance && self.m_placementMarkerInstance.activeSelf)
		{
			if (!Config.AllowTerrainmodConfig.Value && !PlanAuthority.Admin)
			{
				MessageHud.instance.ShowMessage(MessageHud.MessageType.Center, "$msg_terrain_disabled");
				return;
			}
			StopAllCoroutines();
			StartCoroutine(ConstantDraw());
		}
	}

	private IEnumerator ConstantDraw()
	{
		Vector3 lastPos = Vector3.zero;
		Transform ghost = ToolComponentBase.SelectionProjector.transform;
		while (ghost != null && PlanAuthority.Terrain && ZInput.GetButton("Attack"))
		{
			TerrainModifier.PaintType type = TerrainModifier.PaintType.Reset;
			if (ZInput.GetButton(Config.CtrlModifierButton.Name))
			{
				type = TerrainModifier.PaintType.Dirt;
			}
			else if (ZInput.GetButton(Config.AltModifierButton.Name))
			{
				type = TerrainModifier.PaintType.Paved;
			}
			if (ghost.position != lastPos)
			{
				var point = SelectionProjector.GetPosition();
				float radius = SelectionProjector.GetOuterRadius();
				PlanAuthority.Run(PlanAction.Rune | PlanAction.Terrain, point, () =>
				{
					if (!this || !ghost || !PlanAuthority.Terrain || !SelectionProjector ||
						Vector3.Distance(SelectionProjector.GetPosition(), point) > 2 || SelectionProjector.GetOuterRadius() > radius) return;
					TerrainTools.PaintTerrain(GetSelectionIndices(), point, radius, type);
				}, radius);
				lastPos = ghost.position;
			}
			yield return new WaitForSeconds(0.1f);
		}
	}
}
