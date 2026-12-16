using System;
using System.Collections.Generic;
using HarmonyLib;
using Jotunn;
using PlanBuild.Utils;
using UnityEngine;

namespace PlanBuild.Blueprints.Components;

internal class ToolComponentBase : MonoBehaviour
{
	public static ShapedProjector SelectionProjector;

	public static float SelectionRadius = 10f;

	public static float SelectionDepthRadius = 10f;

	public static int SelectionRotation;

	public static int SelectionSlope;

	public static float CameraOffset;

	public static Vector3 PlacementOffset = Vector3.zero;

	public static Vector3 MarkerOffset = Vector3.zero;

	internal bool SuppressGizmo = true;

	internal bool SuppressPieceHighlight = true;

	internal bool ResetPlacementOffset = true;

	internal bool ResetMarkerOffset = true;

	private void Start()
	{
		OnStart();
		if (ResetPlacementOffset)
		{
			PlacementOffset = Vector3.zero;
		}
		if (ResetMarkerOffset)
		{
			MarkerOffset = Vector3.zero;
		}
		AllInOne.AllInOnePlugin.Log.LogDebug(base.gameObject.name + " started");
	}

	public virtual void OnStart()
	{
	}

	private void OnDestroy()
	{
		if (!ZNetScene.instance)
		{
			AllInOne.AllInOnePlugin.Log.LogDebug("Skipping destroy because the game is exiting");
			return;
		}
		OnOnDestroy();
		DisableSelectionProjector();
		AllInOne.AllInOnePlugin.Log.LogDebug(base.gameObject.name + " destroyed");
	}

	public virtual void OnOnDestroy()
	{
	}

	internal static bool TryGetActive(out ToolComponentBase tool)
	{
		tool = null;
		if ((bool)Player.m_localPlayer && (bool)Player.m_localPlayer.m_placementGhost)
		{
			return Player.m_localPlayer.m_placementGhost.TryGetComponent<ToolComponentBase>(out tool);
		}
		return false;
	}

	[HarmonyPatch(typeof(Player), "UpdatePlacement")]
	[HarmonyPostfix]
	private static void Player_UpdatePlacement_Postfix(Player __instance, bool takeInput)
	{
		if (PlanAuthority.Rune && (bool)__instance.m_placementGhost && takeInput && !Hud.IsPieceSelectionVisible() && __instance.m_placementGhost.TryGetComponent<ToolComponentBase>(out var component))
		{
			component.OnUpdatePlacement(__instance);
		}
	}

	public virtual void OnUpdatePlacement(Player self)
	{
	}

	[HarmonyPatch(typeof(Player), "UpdateWearNTearHover")]
	[HarmonyPrefix]
	private static bool Player_UpdateWearNTearHover_Prefix(Player __instance)
	{
		if ((bool)__instance.m_placementGhost && __instance.m_placementGhost.TryGetComponent<ToolComponentBase>(out var component))
		{
			return !component.SuppressPieceHighlight;
		}
		return true;
	}

	public float GetPlacementOffset(float scrollWheel)
	{
		bool flag = scrollWheel < 0f;
		if (Config.InvertPlacementOffsetScrollConfig.Value)
		{
			flag = !flag;
		}
		if (flag)
		{
			return 0f - Config.PlacementOffsetIncrementConfig.Value;
		}
		return Config.PlacementOffsetIncrementConfig.Value;
	}

	public void UndoRotation(Player player, float scrollWheel)
	{
		if (scrollWheel < 0f)
		{
			player.m_placeRotation++;
		}
		else
		{
			player.m_placeRotation--;
		}
	}

	private float GetSelectionIncrement(float scrollWheel)
	{
		bool flag = scrollWheel < 0f;
		if (Config.InvertSelectionScrollConfig.Value)
		{
			flag = !flag;
		}
		if (flag)
		{
			return 0f - Config.SelectionIncrementConfig.Value;
		}
		return Config.SelectionIncrementConfig.Value;
	}

	public void UpdateSelectionRadius(float scrollWheel)
	{
		if (!(SelectionProjector == null))
		{
			float selectionIncrement = GetSelectionIncrement(scrollWheel);
			SelectionRadius = Mathf.Clamp(SelectionRadius + selectionIncrement, 2f, 100f);
			SelectionDepthRadius = Mathf.Clamp(SelectionDepthRadius + selectionIncrement, 2f, 100f);
			SelectionProjector.SetRadius(SelectionRadius, SelectionDepthRadius);
		}
	}

	public void UpdateSelectionWidth(float scrollWheel)
	{
		if (!(SelectionProjector == null) && SelectionProjector.GetShape() == ShapedProjector.ProjectorShape.Square)
		{
			SelectionRadius = Mathf.Clamp(SelectionRadius + GetSelectionIncrement(scrollWheel), 2f, 100f);
			SelectionProjector.SetRadius(SelectionRadius, SelectionDepthRadius);
		}
	}

	public void UpdateSelectionDepth(float scrollWheel)
	{
		if (!(SelectionProjector == null) && SelectionProjector.GetShape() == ShapedProjector.ProjectorShape.Square)
		{
			SelectionDepthRadius = Mathf.Clamp(SelectionDepthRadius + GetSelectionIncrement(scrollWheel), 2f, 100f);
			SelectionProjector.SetRadius(SelectionRadius, SelectionDepthRadius);
		}
	}

	public Dictionary<TerrainComp, Indices> GetSelectionIndices()
	{
		Vector3 position = SelectionProjector.GetPosition();
		float radius = SelectionProjector.GetRadius();
		if (SelectionProjector.GetShape() == ShapedProjector.ProjectorShape.Square)
		{
			return TerrainTools.GetCompilerIndicesWithRect(position, radius * 2f, SelectionProjector.GetDepthRadius() * 2f, (float)SelectionProjector.GetRotation() * (float)Math.PI / 180f, BlockCheck.Off);
		}
		return TerrainTools.GetCompilerIndicesWithCircle(position, radius * 2f, BlockCheck.Off);
	}

	public void UpdateSelectionRotation(float scrollWheel)
	{
		if (!(SelectionProjector == null))
		{
			bool flag = scrollWheel < 0f;
			if (Config.InvertRotationScrollConfig.Value)
			{
				flag = !flag;
			}
			if (flag)
			{
				SelectionRotation -= Config.RotationIncrementConfig.Value;
			}
			else
			{
				SelectionRotation += Config.RotationIncrementConfig.Value;
			}
			SelectionProjector.SetRotation(SelectionRotation);
		}
	}

	public void UpdateSelectionSlope(float scrollWheel)
	{
		if (!(SelectionProjector == null))
		{
			bool flag = scrollWheel < 0f;
			if (Config.InvertRotationScrollConfig.Value)
			{
				flag = !flag;
			}
			if (flag)
			{
				SelectionSlope -= Config.RotationIncrementConfig.Value;
			}
			else
			{
				SelectionSlope += Config.RotationIncrementConfig.Value;
			}
			SelectionSlope = Mathf.Clamp(SelectionSlope, -45, 45);
			SelectionProjector.SetSlope(SelectionSlope);
		}
	}

	public void EnableSelectionProjector(Player self, bool enableMask = false)
	{
		if (SelectionProjector == null)
		{
			SelectionProjector = self.m_placementMarkerInstance.AddComponent<ShapedProjector>();
			SelectionProjector.Enable();
			SelectionProjector.SetRadius(SelectionRadius, SelectionDepthRadius);
			SelectionProjector.SetRotation(SelectionRotation);
		}
		if (enableMask)
		{
			SelectionProjector.EnableMask();
		}
		else
		{
			SelectionProjector.DisableMask();
		}
	}

	public void DisableSelectionProjector()
	{
		if (SelectionProjector != null)
		{
			SelectionProjector.Disable();
			UnityEngine.Object.DestroyImmediate(SelectionProjector);
		}
	}

	public void UpdateCameraOffset(float scrollWheel)
	{
		float min = 0f;
		float max = 30f;
		bool flag = scrollWheel < 0f;
		if (Config.InvertCameraOffsetScrollConfig.Value)
		{
			flag = !flag;
		}
		if (flag)
		{
			CameraOffset = Mathf.Clamp(CameraOffset + Config.CameraOffsetIncrementConfig.Value, min, max);
		}
		else
		{
			CameraOffset = Mathf.Clamp(CameraOffset - Config.CameraOffsetIncrementConfig.Value, min, max);
		}
	}

	[HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
	[HarmonyPostfix]
	private static void Player_UpdatePlacementGhost_Postfix(Player __instance)
	{
		if ((bool)__instance.m_placementGhost && __instance.m_placementGhost.TryGetComponent<ToolComponentBase>(out var _) && (bool)__instance.m_placementMarkerInstance)
		{
			__instance.m_placementMarkerInstance.transform.up = Vector3.back;
			if (PlacementOffset != Vector3.zero)
			{
				Quaternion rotation = __instance.m_placementGhost.transform.rotation;
				__instance.m_placementGhost.transform.Rotate(Quaternion.Inverse(rotation).eulerAngles);
				__instance.m_placementGhost.transform.Translate(PlacementOffset);
				__instance.m_placementGhost.transform.Rotate(rotation.eulerAngles);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "PieceRayTest")]
	[HarmonyPostfix]
	private static void Player_PieceRayTest_Postfix(Player __instance, ref Vector3 point, Piece piece, bool __result)
	{
		if ((bool)__instance.m_placementGhost && __instance.m_placementGhost.TryGetComponent<ToolComponentBase>(out var component))
		{
			if (__result && MarkerOffset != Vector3.zero)
			{
				point += __instance.m_placementGhost.transform.TransformDirection(MarkerOffset);
			}
			component.OnPieceHovered(piece);
		}
	}

	public virtual void OnPieceHovered(Piece hoveredPiece)
	{
	}

	[HarmonyPatch(typeof(Player), "TryPlacePiece")]
	[HarmonyPrefix]
	private static bool Player_TryPlacePiece_Prefix(Player __instance, Piece piece, ref bool __result)
	{
		if ((bool)__instance.m_placementGhost && __instance.m_placementGhost.TryGetComponent<ToolComponentBase>(out var component))
		{
			if (!PlanAuthority.Rune)
			{
				__instance.Message(MessageHud.MessageType.Center, "$msg_blueprintrune_disabled");
				return false;
			}
			PlanAction action = PlanAction.Rune;
			HashSet<int> pieces = null;
			float radius = 0;
			if (component is PlacementComponent && BlueprintManager.TryGetBlueprint(piece.name, out var blueprint))
			{
				if (Config.DirectBuildDefault ^ ZInput.GetButton(Config.CtrlModifierButton.Name)) action |= PlanAction.Direct;
				if (blueprint.GetTerrainModCount() > 0) action |= PlanAction.Terrain;
				pieces = new HashSet<int>();
				foreach (var entry in blueprint.GetViewPieceEntries())
				{
					int hash = entry.name.GetStableHashCode();
					if (!pieces.Contains(hash) && PlanAuthority.Allows(ZNetScene.instance.GetPrefab(hash), PlanAuthority.Admin))
						pieces.Add(hash);
					var offset = entry.GetPosition();
					radius = Mathf.Max(radius, new Vector2(offset.x, offset.z).magnitude);
				}
				foreach (var mod in blueprint.GetViewTerrainMods())
				{
					var offset = mod.GetPosition();
					radius = Mathf.Max(radius, new Vector2(offset.x, offset.z).magnitude + 1.42f * mod.radius);
				}
			}
			else if (component is TerrainComponent or DeleteObjectsComponent or PaintComponent ||
				component is MarkerComponent { PieceInstanceName: BlueprintAssets.PieceTerrainModInstanceName })
			{
				action |= PlanAction.Terrain;
				if (SelectionProjector) radius = SelectionProjector.GetOuterRadius();
			}
			else if (component is DeletePlansComponent && SelectionProjector) radius = SelectionProjector.GetOuterRadius();
			var point = component.transform.position;
			var rotation = component.transform.rotation;
			var ctrl = ZInput.GetButton(Config.CtrlModifierButton.Name);
			var alt = ZInput.GetButton(Config.AltModifierButton.Name);
			PlanAuthority.Run(action, point, () =>
			{
				if (!component || !__instance || __instance != Player.m_localPlayer || __instance.IsDead() ||
					__instance.m_placementGhost != component.gameObject || !PlanAuthority.Rune ||
					Vector3.Distance(component.transform.position, point) > 1f || Quaternion.Angle(component.transform.rotation, rotation) > 1f ||
					ctrl != ZInput.GetButton(Config.CtrlModifierButton.Name) || alt != ZInput.GetButton(Config.AltModifierButton.Name)) return;
				if (component is PlacementComponent &&
					(Config.DirectBuildDefault ^ ctrl) != ((action & PlanAction.Direct) != 0)) return;
				component.OnPlacePiece(__instance, piece);
			}, radius, pieces: pieces);
			__result = false;
			return false;
		}
		return true;
	}

	public virtual void OnPlacePiece(Player self, Piece piece)
	{
	}

	[HarmonyPatch(typeof(GameCamera), "UpdateCamera")]
	[HarmonyPostfix]
	private static void GameCamera_UpdateCamera_Postfix(GameCamera __instance)
	{
		using var frameTrace = global::AllInOne.FrameTrace.Measure(global::AllInOne.Phase.BlueprintCamera);
		if (TryGetActive(out var _))
		{
			__instance.transform.position += new Vector3(0f, CameraOffset, 0f);
		}
	}

	[HarmonyPatch(typeof(Hud), "SetupPieceInfo")]
	[HarmonyPostfix]
	private static void Hud_SetupPieceInfo_Postfix(Hud __instance)
	{
		if (!Hud.IsPieceSelectionVisible() && !__instance.m_pieceSelectionWindow.activeSelf && TryGetActive(out var tool))
		{
			tool.UpdateDescription();
		}
	}

	public virtual void UpdateDescription()
	{
	}
}
