using System;
using System.Collections.Generic;
using System.Linq;
using Jotunn;
using Jotunn.Managers;
using PlanBuild.Plans;
using Splatform;
using UnityEngine;

namespace PlanBuild.Blueprints.Components;

internal class PlacementComponent : ToolComponentBase
{
	private static readonly int HashFields = "HasFields".GetStableHashCode();

	private static readonly int HashFieldsDestructible = "HasFieldsDestructible".GetStableHashCode();

	private static readonly int HashFieldsMineRock5 = "HasFieldsMineRock5".GetStableHashCode();

	private static readonly int HashFieldsTreeBase = "HasFieldsTreeBase".GetStableHashCode();

	private static readonly int HashFieldsTreeLog = "HasFieldsTreeLog".GetStableHashCode();

	private static readonly int HashToolTierDestructible = "Destructible.m_minToolTier".GetStableHashCode();

	private static readonly int HashToolTierMineRock5 = "MineRock5.m_minToolTier".GetStableHashCode();

	private static readonly int HashToolTierTreeBase = "TreeBase.m_minToolTier".GetStableHashCode();

	private static readonly int HashToolTierTreeLog = "TreeLog.m_minToolTier".GetStableHashCode();

	private static readonly int HashFieldsWearNTear = "HasFieldsWearNTear".GetStableHashCode();

	private static readonly int HashMaxHealth = "WearNTear.m_health".GetStableHashCode();

	public override void OnStart()
	{
		SuppressGizmo = false;
		SuppressPieceHighlight = false;
		ResetPlacementOffset = false;
	}

	public override void OnUpdatePlacement(Player self)
	{
		HandleMirrorKey(self);
		if (!self.m_placementMarkerInstance || !self.m_placementMarkerInstance.activeSelf)
		{
			return;
		}
		DisableSelectionProjector();
		float axis = Input.GetAxis("Mouse ScrollWheel");
		if (axis != 0f)
		{
			bool button = ZInput.GetButton(Config.CtrlModifierButton.Name);
			bool button2 = ZInput.GetButton(Config.AltModifierButton.Name);
			if (button && button2)
			{
				ToolComponentBase.PlacementOffset.y += GetPlacementOffset(axis);
				UndoRotation(self, axis);
			}
			else if (button2)
			{
				ToolComponentBase.PlacementOffset.x += GetPlacementOffset(axis);
				UndoRotation(self, axis);
			}
			else if (button)
			{
				ToolComponentBase.PlacementOffset.z += GetPlacementOffset(axis);
				UndoRotation(self, axis);
			}
			else if (ZInput.GetButton(Config.ShiftModifierButton.Name))
			{
				UpdateCameraOffset(axis);
				UndoRotation(self, axis);
			}
		}
		if (ZInput.GetButton(Config.ToggleButton.Name))
		{
			ToolComponentBase.PlacementOffset = Vector3.zero;
		}
	}

	private void HandleMirrorKey(Player self)
	{
		if (ZInput.GetButtonDown(Config.MirrorButton.Name) && BlueprintManager.TryGetBlueprint(base.gameObject.name, out var blueprint))
		{
			if (ZInput.GetButton(Config.CtrlModifierButton.Name))
			{
				Blueprint blueprint2 = BlueprintManager.CreateMirroredCopy(blueprint);
				MessageHud.instance.ShowMessage(MessageHud.MessageType.TopLeft, (blueprint2 != null) ? Localization.instance.Localize("$msg_bpmirrorcopy", blueprint2.Name) : "$msg_bpmarket_save_failed");
			}
			else
			{
				BlueprintManager.ToggleMirrorView(self, blueprint);
			}
		}
	}

	public override void OnPlacePiece(Player self, Piece piece)
	{
		if (!self.m_placementMarkerInstance || !self.m_placementMarkerInstance.activeSelf || self.m_placementStatus != Player.PlacementStatus.Valid)
		{
			return;
		}
		try
		{
			PlaceBlueprint(self, piece);
		}
		catch (Exception ex)
		{
			AllInOne.AllInOnePlugin.Log.LogWarning($"Exception caught while placing {piece.gameObject.name}: {ex}\n{ex.StackTrace}");
		}
	}

	private void PlaceBlueprint(Player player, Piece piece)
	{
		if (!BlueprintManager.TryGetBlueprint(piece.gameObject.name, out var blueprint))
		{
			return;
		}
		Transform transform = player.m_placementGhost.transform;
		Vector3 position = transform.position;
		Quaternion rotation = transform.rotation;
		bool directBuildDefault = Config.DirectBuildDefault;
		directBuildDefault ^= ZInput.GetButton(Config.CtrlModifierButton.Name);
		if (directBuildDefault && !Config.AllowDirectBuildConfig.Value && !PlanAuthority.Admin)
		{
			MessageHud.instance.ShowMessage(MessageHud.MessageType.Center, "$msg_direct_build_disabled");
			return;
		}
		TerrainModEntry[] viewTerrainMods = blueprint.GetViewTerrainMods();
		if (viewTerrainMods.Length > 0 && !PlanAuthority.Terrain) return;
		PieceEntry[] viewPieceEntries = blueprint.GetViewPieceEntries();
		foreach (TerrainModEntry terrainModEntry in viewTerrainMods)
		{
			try
			{
				Vector3 vector = transform.TransformPoint(terrainModEntry.GetPosition());
				Quaternion quaternion = transform.rotation * terrainModEntry.GetRotation();
				Dictionary<TerrainComp, Indices> compilerIndices = null;
				if (terrainModEntry.shape.Equals("Circle", StringComparison.OrdinalIgnoreCase))
				{
					compilerIndices = TerrainTools.GetCompilerIndicesWithCircle(vector, terrainModEntry.radius * 2f, BlockCheck.Off);
				}
				if (terrainModEntry.shape.Equals("Square", StringComparison.OrdinalIgnoreCase))
				{
					compilerIndices = TerrainTools.GetCompilerIndicesWithRect(vector, terrainModEntry.radius * 2f, terrainModEntry.radius * 2f, quaternion.eulerAngles.y * (float)Math.PI / 180f, BlockCheck.Off);
				}
				TerrainTools.LevelTerrain(compilerIndices, vector, terrainModEntry.radius, terrainModEntry.smooth, vector.y);
				if (!string.IsNullOrEmpty(terrainModEntry.paint))
				{
					TerrainTools.PaintTerrain(compilerIndices, vector, terrainModEntry.radius, (TerrainModifier.PaintType)Enum.Parse(typeof(TerrainModifier.PaintType), terrainModEntry.paint));
				}
			}
			catch (Exception arg)
			{
				AllInOne.AllInOnePlugin.Log.LogWarning($"Error while placing terrain mod line: {terrainModEntry.line}\n{arg}");
			}
		}
		uint num = 0u;
		uint num2 = 10u;
		List<ZDO> list = new List<ZDO>();
		foreach (PieceEntry pieceEntry in viewPieceEntries)
		{
			try
			{
				if (pieceEntry.name == "piece_blueprint")
				{
					continue;
				}
				Vector3 vector2 = transform.TransformPoint(pieceEntry.GetPosition());
				if (!PrivateArea.CheckAccess(vector2, 0f, false) || Location.IsInsideNoBuildLocation(vector2)) continue;
				Quaternion rotation2 = transform.rotation * pieceEntry.GetRotation();
				if (!PlanAuthority.Allows(ZNetScene.instance.GetPrefab(pieceEntry.name), PlanAuthority.Admin))
				{
					AllInOne.AllInOnePlugin.Log.LogWarning($"{pieceEntry.name} is blacklisted, not placing @{vector2}");
					continue;
				}
				string text = pieceEntry.name;
				if (!directBuildDefault)
				{
					text += "_planned";
				}
				GameObject prefab = PrefabManager.Instance.GetPrefab(text);
				if (!prefab)
				{
					AllInOne.AllInOnePlugin.Log.LogWarning($"{text} not found, you are probably missing a dependency, not placing @{vector2}");
					continue;
				}
				GameObject gameObject = UnityEngine.Object.Instantiate(prefab, vector2, rotation2);
				if (!gameObject)
				{
					AllInOne.AllInOnePlugin.Log.LogWarning("Invalid PieceEntry: " + pieceEntry.name);
					continue;
				}
				OnPiecePlaced(gameObject);
				ZNetView component = gameObject.GetComponent<ZNetView>();
				if (!component)
				{
					AllInOne.AllInOnePlugin.Log.LogWarning($"No ZNetView for {gameObject}!!??");
				}
				else
				{
					list.Add(component.m_zdo);
					component.SetLocalScale(pieceEntry.GetScale());
				}
				Piece component2 = gameObject.GetComponent<Piece>();
				if ((bool)component2)
				{
					component2.SetCreator(player.GetPlayerID(), PlatformUserID.None);
					if (directBuildDefault && num < num2)
					{
						component2.m_placeEffect.Create(gameObject.transform.position, rotation, gameObject.transform);
						player.AddNoise(50f);
						num++;
					}
					if (directBuildDefault)
					{
						Game.instance.GetPlayerProfile().IncrementStat(PlayerStatType.Builds);
					}
				}
				CraftingStation componentInChildren = gameObject.GetComponentInChildren<CraftingStation>();
				if ((bool)componentInChildren)
				{
					player.AddKnownStation(componentInChildren);
				}
				PrivateArea component3 = gameObject.GetComponent<PrivateArea>();
				if ((bool)component3)
				{
					component3.Setup(Game.instance.GetPlayerProfile().GetName());
					if (directBuildDefault && (bool)component && !string.IsNullOrEmpty(pieceEntry.additionalInfo))
					{
						component.m_zdo.Set("enabled", bool.Parse(pieceEntry.additionalInfo));
					}
				}
				WearNTear component4 = gameObject.GetComponent<WearNTear>();
				if ((bool)component4)
				{
					component4.OnPlaced();
				}
				TextReceiver component5 = gameObject.GetComponent<TextReceiver>();
				if (!directBuildDefault && component && component.IsValid() && !string.IsNullOrEmpty(pieceEntry.additionalInfo))
					component.GetZDO().Set(AllInOne.SaveKeys.PlanText, pieceEntry.additionalInfo);
				if (component5 != null && !string.IsNullOrEmpty(pieceEntry.additionalInfo))
				{
					component5.SetText(pieceEntry.additionalInfo);
				}
				ItemStand component6 = gameObject.GetComponent<ItemStand>();
				if (component6 != null && directBuildDefault && (bool)component && !string.IsNullOrEmpty(pieceEntry.additionalInfo))
				{
					string[] array = pieceEntry.additionalInfo.Split(new char[1] { ':' });
					if (array.Length < 2)
					{
						AllInOne.AllInOnePlugin.Log.LogWarning($"ItemStand items not found, not adding items @{vector2}");
					}
					else
					{
						string str = array[0];
						int num3 = PieceEntry.InvariantInt(array[1]);
						int num4 = 1;
						if (array.Length > 2)
						{
							num4 = PieceEntry.InvariantInt(array[2]);
						}
						int num5 = 0;
						if (array.Length > 3)
						{
							num5 = PieceEntry.InvariantInt(array[3]);
						}
						int stableHashCode = str.GetStableHashCode();
						component.m_zdo.Set("item", stableHashCode);
						component.m_zdo.Set("variant", num3);
						component.m_zdo.Set("quality", num4);
						component.m_zdo.Set("type", num5);
						component6.SetVisualItem(stableHashCode, num3, num4, num5);
					}
				}
				ArmorStand component7 = gameObject.GetComponent<ArmorStand>();
				if (component7 != null && directBuildDefault && (bool)component && !string.IsNullOrEmpty(pieceEntry.additionalInfo))
				{
					string[] array2 = pieceEntry.additionalInfo.Split(new char[1] { ':' });
					if (array2.Length < 2)
					{
						AllInOne.AllInOnePlugin.Log.LogWarning($"ArmorStand items not found, not adding items @{vector2}");
					}
					else
					{
						int num6 = PieceEntry.InvariantInt(array2[0]);
						component.m_zdo.Set("pose", num6);
						component7.SetPose(num6, effect: false);
						int num7 = PieceEntry.InvariantInt(array2[1]);
						for (int k = 0; k < num7; k++)
						{
							string text2 = array2[k * 2 + 2];
							int num8 = PieceEntry.InvariantInt(array2[k * 2 + 3]);
							int num9 = ((!string.IsNullOrEmpty(text2)) ? text2.GetStableHashCode() : 0);
							component.m_zdo.Set($"{k}_item", num9);
							component.m_zdo.Set($"{k}_variant", num8);
							component7.SetVisualItem(k, num9, num8);
						}
					}
				}
				Door component8 = gameObject.GetComponent<Door>();
				if (component8 != null && directBuildDefault && (bool)component && !string.IsNullOrEmpty(pieceEntry.additionalInfo))
				{
					component.m_zdo.Set("state", PieceEntry.InvariantInt(pieceEntry.additionalInfo));
				}
				Container component9 = gameObject.GetComponent<Container>();
				if (component9 != null && directBuildDefault && (bool)component && !string.IsNullOrEmpty(pieceEntry.additionalInfo))
				{
					try
					{
						component.m_zdo.Set(ZDOVars.s_items, Convert.FromBase64String(pieceEntry.additionalInfo));
					}
					catch (FormatException)
					{
						AllInOne.AllInOnePlugin.Log.LogWarning($"Invalid container contents for {pieceEntry.name} @{vector2}, placing it empty");
					}
				}
				ItemDrop component10 = gameObject.GetComponent<ItemDrop>();
				if (component10 != null)
				{
					component10.MakePiece(sendRPC: true);
				}
				if (directBuildDefault && (bool)component && Config.UnlimitedHealthConfig.Value)
				{
					if ((bool)component.GetComponent<WearNTear>())
					{
						component.m_zdo.Set(ZDOVars.s_health, -1f);
						component.m_zdo.Set(HashFields, value: true);
						component.m_zdo.Set(HashFieldsWearNTear, value: true);
						component.m_zdo.Set(HashMaxHealth, -1f);
						component.LoadFields();
					}
					if ((bool)component.GetComponent<MineRock5>())
					{
						component.m_zdo.Set(HashFields, value: true);
						component.m_zdo.Set(HashFieldsMineRock5, value: true);
						component.m_zdo.Set(HashToolTierMineRock5, 1073741823);
						component.LoadFields();
					}
					if ((bool)component.GetComponent<TreeBase>())
					{
						component.m_zdo.Set(HashFields, value: true);
						component.m_zdo.Set(HashFieldsTreeBase, value: true);
						component.m_zdo.Set(HashToolTierTreeBase, 1073741823);
						component.LoadFields();
					}
					if ((bool)component.GetComponent<TreeLog>())
					{
						component.m_zdo.Set(HashFields, value: true);
						component.m_zdo.Set(HashFieldsTreeLog, value: true);
						component.m_zdo.Set(HashToolTierTreeLog, 1073741823);
						component.LoadFields();
					}
					if ((bool)component.GetComponent<Destructible>())
					{
						component.m_zdo.Set(HashFields, value: true);
						component.m_zdo.Set(HashFieldsDestructible, value: true);
						component.m_zdo.Set(HashToolTierDestructible, 1073741823);
						component.LoadFields();
					}
				}
			}
			catch (Exception arg2)
			{
				AllInOne.AllInOnePlugin.Log.LogWarning($"Error while placing piece line: {pieceEntry.line}\n{arg2}");
			}
		}
		if (list.Any())
		{
			UndoCreate action = new UndoCreate(list);
			BlueprintUndo.Add(action, directBuildDefault ? PlanAction.Direct : 0, position);
		}
		Hud.instance.m_buildUi.AddRecentPiece(piece);
		ToolComponentBase.PlacementOffset = Vector3.zero;
	}

	internal virtual void OnPiecePlaced(GameObject placedPiece)
	{
	}
}
