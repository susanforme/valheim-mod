using System;
using System.Collections.Generic;
using System.Linq;
using Jotunn;
using Jotunn.Managers;
using PlanBuild.Plans;
using UnityEngine;

namespace PlanBuild.Blueprints.Components;

internal class DeleteObjectsComponent : ToolComponentBase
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
		int num = (ZInput.GetButton(Config.CtrlModifierButton.Name) ? RemoveObjects(self.m_placementGhost.transform, ToolComponentBase.SelectionRadius, new Type[1] { typeof(Piece) }, new Type[1] { typeof(PlanPiece) }) : ((!ZInput.GetButton(Config.AltModifierButton.Name)) ? RemoveObjects(self.m_placementGhost.transform, ToolComponentBase.SelectionRadius, null, new Type[5]
		{
			typeof(Character),
			typeof(TerrainModifier),
			typeof(ZSFX),
			typeof(Piece),
			typeof(ItemDrop)
		}) : RemoveObjects(self.m_placementGhost.transform, ToolComponentBase.SelectionRadius, null, new Type[3]
		{
			typeof(Character),
			typeof(TerrainModifier),
			typeof(ZSFX)
		})));
		if (num > 0)
		{
			MessageHud.instance.ShowMessage(MessageHud.MessageType.Center, Localization.instance.Localize("$msg_removed_objects", num.ToString()));
		}
	}

	private int RemoveObjects(Transform transform, float radius, Type[] includeTypes, Type[] excludeTypes)
	{
		AllInOne.AllInOnePlugin.Log.LogDebug($"Entered RemoveVegetation {transform.position} / {radius}");
		int num = 0;
		ZNetScene instance = ZNetScene.instance;
		try
		{
			Vector3 startPosition = transform.position;
			if (Location.IsInsideNoBuildLocation(startPosition))
			{
				return num;
			}
			IEnumerable<GameObject> enumerable = from obj in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None)
				where Vector3.Distance(startPosition, obj.transform.position) <= radius && (bool)obj.GetComponent<ZNetView>() && !Player.IsPlacementGhost(obj) && (includeTypes == null || includeTypes.All((Type x) => obj.GetComponent(x) != null)) && (excludeTypes == null || excludeTypes.All((Type x) => obj.GetComponent(x) == null))
				select obj;
			List<ZDO> list = new List<ZDO>();
			foreach (GameObject item in enumerable)
			{
				if (item.TryGetComponent<ZNetView>(out var component) && component.IsValid() && PrivateArea.CheckAccess(item.transform.position, 0f, false))
				{
					Selection.Instance.Remove(component.m_zdo.m_uid);
					component.ClaimOwnership();
					if (!component.IsOwner()) continue;
					list.Add(component.m_zdo);
					instance.Destroy(item);
					num++;
				}
			}
			if (list.Any())
			{
				UndoRemove action = new UndoRemove(list);
				BlueprintUndo.Add(action, PlanAction.Terrain, startPosition, radius);
			}
			AllInOne.AllInOnePlugin.Log.LogDebug($"Removed {num} objects");
		}
		catch (Exception arg)
		{
			AllInOne.AllInOnePlugin.Log.LogWarning($"Error while removing objects: {arg}");
		}
		return num;
	}
}
