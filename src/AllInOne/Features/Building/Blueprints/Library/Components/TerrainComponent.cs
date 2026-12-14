using System;
using System.Collections.Generic;
using Jotunn.Managers;
using PlanBuild.Utils;
using UnityEngine;

namespace PlanBuild.Blueprints.Components;

internal class TerrainComponent : ToolComponentBase
{
	public override void OnStart()
	{
		ResetMarkerOffset = false;
	}

	public override void OnUpdatePlacement(Player self)
	{
		if (!self.m_placementMarkerInstance || !self.m_placementMarkerInstance.activeSelf)
		{
			return;
		}
		EnableSelectionProjector(self);
		ToolComponentBase.SelectionProjector.SetSlope(ToolComponentBase.SelectionSlope);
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
			else if (button && button2)
			{
				UpdateSelectionSlope(axis);
				UndoRotation(self, axis);
			}
			else if (button2)
			{
				ToolComponentBase.MarkerOffset.y += GetPlacementOffset(axis);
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
		if (!self.m_placementMarkerInstance || !self.m_placementMarkerInstance.activeSelf)
		{
			return;
		}
		if (!Config.AllowTerrainmodConfig.Value && !PlanAuthority.Admin)
		{
			MessageHud.instance.ShowMessage(MessageHud.MessageType.Center, "$msg_terrain_disabled");
			return;
		}
		Dictionary<TerrainComp, Indices> selectionIndices = GetSelectionIndices();
		Vector3 position = ToolComponentBase.SelectionProjector.GetPosition();
		float outerRadius = ToolComponentBase.SelectionProjector.GetOuterRadius();
		float smooth = (ZInput.GetButton(Config.CtrlModifierButton.Name) ? Mathf.Clamp01(Config.TerrainSmoothConfig.Value) : 0f);
		if (ZInput.GetButton(Config.AltModifierButton.Name))
		{
			TerrainTools.ResetTerrain(selectionIndices, position, outerRadius);
		}
		else if (ToolComponentBase.SelectionSlope != 0)
		{
			bool flag = ToolComponentBase.SelectionProjector.GetShape() == ShapedProjector.ProjectorShape.Square;
			float angle = (flag ? 0f : ((float)ToolComponentBase.SelectionProjector.GetRotation() * ((float)Math.PI / 180f)));
			float num = 2f * (flag ? ToolComponentBase.SelectionProjector.GetDepthRadius() : ToolComponentBase.SelectionProjector.GetRadius());
			float amount = num * Mathf.Tan((float)ToolComponentBase.SelectionSlope * ((float)Math.PI / 180f));
			TerrainTools.SlopeTerrain(selectionIndices, position, outerRadius, angle, smooth, position.y, amount);
		}
		else
		{
			TerrainTools.LevelTerrain(selectionIndices, position, outerRadius, smooth, position.y);
		}
		ToolComponentBase.MarkerOffset = Vector3.zero;
	}

	public override void UpdateDescription()
	{
		Hud.instance.m_pieceDescription.text += string.Format("\n{0}: {1}°", Localization.instance.Localize("$hud_bpterrain_slope"), ToolComponentBase.SelectionSlope);
	}
}
