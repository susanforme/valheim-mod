using System.Collections.Generic;
using HarmonyLib;
using Jotunn;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class RiverTool
{
	internal const string PieceName = "mm_river";

	private const float BuildDistance = 1f;

	private const float DepthStep = 0.5f;

	private const float RemoveConfirmTime = 3f;

	private const float RemoveReach = 50f;

	private static long pendingRemove;

	private static float pendingRemoveAt;

	private static readonly AccessTools.FieldRef<Player, GameObject> PlacementGhost = AccessTools.FieldRefAccess<Player, GameObject>("m_placementGhost");

	private static readonly List<Vector3> waypoints = new List<Vector3>();

	private static readonly List<Vector3> tentative = new List<Vector3>();

	private static RoadPreview preview;

	private static bool previewFailed;

	private static bool active;

	private static bool settingsChanged;

	private static Vector3 lastCursor;

	private static bool hasCursor;

	private static RiverShape shown;

	private static RoadShape shownCourse;

	private static Vector3 shownCursor;

	private static int shownVersion = -1;

	private static int version;

	private static bool shownValid;

	internal static bool IsActive
	{
		get
		{
			if (active && !Hud.IsPieceSelectionVisible())
			{
				return !TerrainReset_Patches.IgnoreKeyPresses();
			}
			return false;
		}
	}

	internal static bool IsPlacing
	{
		get
		{
			if (IsActive)
			{
				return waypoints.Count > 0;
			}
			return false;
		}
	}

	internal static float Width => Mathf.Clamp(LandscapeSettings.riverWidth.Value, 2f, 30f);

	internal static float Depth => Mathf.Clamp(LandscapeSettings.riverDepth.Value, 0.5f, 6f);

	internal static bool IsRiverPiece(Piece piece)
	{
		if (piece != null)
		{
			return Utils.GetPrefabName(piece.gameObject.name) == "mm_river";
		}
		return false;
	}

	internal static void Dispose()
	{
		Deactivate();
		preview?.Dispose();
		preview = null;
	}

	internal static void Update()
	{
		Player localPlayer = Player.m_localPlayer;
		if (!IsRiverPiece((localPlayer != null && localPlayer.InPlaceMode()) ? localPlayer.GetSelectedPiece() : null))
		{
			if (active)
			{
				Deactivate();
			}
			return;
		}
		active = true;
		if (Hud.IsPieceSelectionVisible())
		{
			preview?.Hide();
			return;
		}
		EnsurePreview();
		HandleStepBack(localPlayer);
		HandleScroll(localPlayer);
		HandleRemove(localPlayer);
		bool flag = true;
		if (TryGetCursor(localPlayer, out var snapped))
		{
			lastCursor = snapped;
			hasCursor = true;
		}
		else
		{
			if (!hasCursor)
			{
				preview?.Hide();
				return;
			}
			snapped = lastCursor;
			flag = false;
		}
		if (version != shownVersion || snapped != shownCursor)
		{
			shownVersion = version;
			shownCursor = snapped;
			List<Vector3> points = Planned(snapped);
			shown = MakeShape(points);
			shownCourse = CourseOnGround(points, shown);
			shownValid = tentative.Count < 2 || CheckLine(shown, out var _);
		}
		bool flag2 = IsBuildClick(snapped);
		preview?.Show(shownCourse, tentative, shownValid && flag, flag2, Label(shown, flag2));
	}

	internal static bool OnPlaceClicked(Player player)
	{
		if (!TryGetCursor(player, out var snapped))
		{
			player.Message(MessageHud.MessageType.Center, RampText.Get("ramp_err_terrain"));
			return false;
		}
		if (IsBuildClick(snapped))
		{
			return Build(player, snapped);
		}
		if (waypoints.Count > 0 && RoadShape.Flat(waypoints[waypoints.Count - 1], snapped) < 1f)
		{
			player.Message(MessageHud.MessageType.Center, RampText.Get("road_err_need_two"));
			return false;
		}
		Player.PlacementStatus placementStatus = player.GetPlacementStatus();
		if (placementStatus != Player.PlacementStatus.Valid)
		{
			player.Message(MessageHud.MessageType.Center, placementStatus switch
			{
				Player.PlacementStatus.NoBuildZone => "$msg_nobuildzone",
				Player.PlacementStatus.PrivateZone => "$msg_privatezone",
				_ => "$msg_invalidplacement",
			});
			return false;
		}
		if (waypoints.Count > 0 && !CheckLine(MakeShape(Planned(snapped)), out var reason))
		{
			player.Message(MessageHud.MessageType.Center, reason);
			return false;
		}
		waypoints.Add(snapped);
		version++;
		PlayPointEffect(snapped);
		player.Message(MessageHud.MessageType.TopLeft, RampText.Get("river_point_set", waypoints.Count));
		return false;
	}

	private static bool Build(Player player, Vector3 at)
	{
		RiverShape riverShape = MakeShape(waypoints);
		if (!CheckLine(riverShape, out var reason))
		{
			player.Message(MessageHud.MessageType.Center, reason);
			return false;
		}
		for (int i = 0; i < riverShape.Points.Count; i += 4)
		{
			Heightmap heightmap = Heightmap.FindHeightmap(riverShape.Points[i]);
			if (heightmap == null || heightmap.IsDistantLod)
			{
				player.Message(MessageHud.MessageType.Center, RampText.Get("river_err_far"));
				return false;
			}
		}
		RampPlan rampPlan = RampTerrain.BuildPlan(riverShape, (LandscapeSettings.riverPaint.Value == LandscapeSettings.RampPaint.Snow) ? LandscapeSettings.RampPaint.Dirt : LandscapeSettings.riverPaint.Value, "river_err_size");
		if (!rampPlan.IsValid)
		{
			player.Message(MessageHud.MessageType.Center, rampPlan.Reason);
			return false;
		}
		if (!RampTerrain.CheckAccess(riverShape, out reason))
		{
			player.Message(MessageHud.MessageType.Center, reason);
			return false;
		}
		if (!HoeAuthority.ConfirmPath(player, rampPlan)) return false;
		Dictionary<long, byte[]> groundByZone = new Dictionary<long, byte[]>();
		RampTerrain.Apply(rampPlan, delegate(Heightmap heightmap2, TerrainComp comp, RampHeightmapEdit edit)
		{
			groundByZone[RiverSection.ZoneKey(heightmap2.transform.position)] = RiverSection.CaptureGround(heightmap2, comp, edit);
		});
		long riverId = RiverSection.Spawn(riverShape, groundByZone);
		BankPlants.Plant(riverShape, riverId);
		RiverSection.RememberUndo(rampPlan, riverId);
		PlayPointEffect(at);
		player.Message(MessageHud.MessageType.TopLeft, RampText.Get("river_built"));
		ResetPoints();
		return true;
	}

	private static bool IsBuildClick(Vector3 cursor)
	{
		if (waypoints.Count >= 2)
		{
			return RoadShape.Flat(waypoints[waypoints.Count - 1], cursor) < 1f;
		}
		return false;
	}

	private static List<Vector3> Planned(Vector3 cursor)
	{
		tentative.Clear();
		tentative.AddRange(waypoints);
		if (waypoints.Count == 0 || RoadShape.Flat(waypoints[waypoints.Count - 1], cursor) >= 1f)
		{
			tentative.Add(cursor);
		}
		return tentative;
	}

	private static RiverShape MakeShape(IList<Vector3> points)
	{
		return new RiverShape(points, Width * 0.5f, LandscapeSettings.rampShoulderWidth.Value, Depth, LandscapeSettings.riverMaxSlope.Value, GroundAt);
	}

	internal static float GroundAt(float x, float z)
	{
		if (!(ZoneSystem.instance != null) || !ZoneSystem.instance.GetGroundHeight(new Vector3(x, 0f, z), out var height))
		{
			return -10000f;
		}
		return height;
	}

	private static RoadShape CourseOnGround(IList<Vector3> points, RiverShape river)
	{
		float num = river.HalfWidth + river.Bank;
		return new RoadShape(points, river.StripHalfWidth, Mathf.Max(0f, num - river.StripHalfWidth));
	}

	private static string Label(RiverShape river, bool ready)
	{
		string text = RampText.Get("river_label", river.Length.ToString("F0"), Width.ToString("0.#"), Depth.ToString("0.#"));
		if (river.Points.Count >= 2)
		{
			text = text + "\n" + RampText.Get("river_label_fall", river.TotalFall.ToString("0.#"));
		}
		foreach (RiverShape.Fall fall in river.Falls)
		{
			text = text + "\n" + RampText.Get("river_label_waterfall", fall.Height.ToString("0.#"));
		}
		if (ready)
		{
			text = text + "\n" + RampText.Get("road_label_build");
		}
		return text;
	}

	private static bool CheckLine(RiverShape shape, out string reason)
	{
		reason = string.Empty;
		float value = LandscapeSettings.riverMaxSlope.Value;
		if (shape.Length < 2f)
		{
			reason = RampText.Get("ramp_err_short");
			return false;
		}
		if (shape.SlopeDegrees > value)
		{
			reason = RampText.Get("ramp_err_slope", shape.SlopeDegrees.ToString("F0"), value.ToString("F0"));
			return false;
		}
		float value2 = LandscapeSettings.riverMaxFallHeight.Value;
		foreach (RiverShape.Fall fall in shape.Falls)
		{
			if (fall.Height > value2)
			{
				reason = RampText.Get("river_err_fall_high", fall.Height.ToString("F0"), value2.ToString("F0"));
				return false;
			}
		}
		if (shape.EstimatedArea > (float)LandscapeSettings.rampMaxVertices.Value)
		{
			reason = RampText.Get("river_err_size");
			return false;
		}
		return true;
	}

	private static bool TryGetCursor(Player player, out Vector3 snapped)
	{
		snapped = default(Vector3);
		GameObject gameObject = PlacementGhost(player);
		if (gameObject != null && gameObject.activeSelf)
		{
			return RampTerrain.TrySnapToVertex(gameObject.transform.position, out snapped);
		}
		return false;
	}

	private static void HandleStepBack(Player player)
	{
		if (waypoints.Count != 0 && !TerrainReset_Patches.IgnoreKeyPresses() && TerrainReset_Patches.CheckKeyDown(LandscapeSettings.rampCancelKey.Value))
		{
			waypoints.RemoveAt(waypoints.Count - 1);
			version++;
			player.Message(MessageHud.MessageType.TopLeft, RampText.Get("river_point_removed", waypoints.Count));
		}
	}

	private static void HandleScroll(Player player)
	{
		float y = Input.mouseScrollDelta.y;
		if (y != 0f && !TerrainReset_Patches.IgnoreKeyPresses())
		{
			float num = ((y > 0f) ? 1f : (-1f));
			if (LandscapeSettings.riverDepthModKey.Value != KeyCode.None && Input.GetKey(LandscapeSettings.riverDepthModKey.Value))
			{
				LandscapeSettings.riverDepth.Value = Mathf.Clamp(Mathf.Round(Depth / 0.5f) * 0.5f + num * 0.5f, 0.5f, 6f);
				player.Message(MessageHud.MessageType.Center, RampText.Get("river_depth_changed", Depth.ToString("0.#")));
			}
			else
			{
				LandscapeSettings.riverWidth.Value = Mathf.Clamp(Mathf.Round(Width) + num, 2f, 30f);
				player.Message(MessageHud.MessageType.Center, RampText.Get("river_width_changed", Width.ToString("0.#")));
			}
			version++;
			settingsChanged = true;
		}
	}

	internal static void HandleRemove(Player player)
	{
		KeyCode value = LandscapeSettings.riverRemoveKey.Value;
		if (value != KeyCode.None && !TerrainReset_Patches.IgnoreKeyPresses() && (TerrainReset_Patches.CheckKeyDown(value) || (value == KeyCode.Delete && TerrainReset_Patches.CheckKeyDown(KeyCode.KeypadPeriod))))
		{
			if (!TryAimAtRiver(out var riverId, out var point))
			{
				pendingRemove = 0L;
				player.Message(MessageHud.MessageType.Center, RampText.Get("river_err_aim"));
			}
			else if (!PrivateArea.CheckAccess(point))
			{
				pendingRemove = 0L;
				player.Message(MessageHud.MessageType.Center, "$msg_privatezone");
			}
			else if (pendingRemove != riverId || Time.time - pendingRemoveAt > 3f)
			{
				pendingRemove = riverId;
				pendingRemoveAt = Time.time;
				player.Message(MessageHud.MessageType.Center, RampText.Get("river_remove_confirm", value.ToString()));
			}
			else
			{
				pendingRemove = 0L;
				HoeAuthority.Run(HoeAuthority.Operation.River, player.transform.position, 0, () =>
				{
					PlayPointEffect(point);
					player.Message(MessageHud.MessageType.Center, RampText.Get("river_removed"));
				}, river: riverId);
			}
		}
	}

	private static bool TryAimAtRiver(out long riverId, out Vector3 point)
	{
		riverId = 0L;
		point = Vector3.zero;
		if (GameCamera.instance == null)
		{
			return false;
		}
		Transform transform = GameCamera.instance.transform;
		RaycastHit[] array = Physics.RaycastAll(transform.position, transform.forward, 50f, LayerMask.GetMask("Water"), QueryTriggerInteraction.Collide);
		float num = float.MaxValue;
		RaycastHit[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			RaycastHit raycastHit = array2[i];
			if (raycastHit.distance < num && RiverSection.TryGetRiver(raycastHit.collider, out var riverId2))
			{
				num = raycastHit.distance;
				riverId = riverId2;
				point = raycastHit.point;
			}
		}
		return riverId != 0;
	}

	private static void PlayPointEffect(Vector3 position)
	{
		AddPrefabs.buildHoe?.Create(position, Quaternion.identity);
	}

	private static void EnsurePreview()
	{
		if (preview == null && !previewFailed && !LandscapeTools.IsHeadless())
		{
			RoadPreview roadPreview = new RoadPreview(RoadPreview.WaterColor);
			if (roadPreview.IsUsable)
			{
				preview = roadPreview;
				return;
			}
			previewFailed = true;
			AllInOnePlugin.Log.LogWarning("[MyDirtyHoe] No shader available for the river preview; the river will work without it.");
		}
	}

	private static void ResetPoints()
	{
		waypoints.Clear();
		version++;
		hasCursor = false;
	}

	private static void Deactivate()
	{
		active = false;
		ResetPoints();
		preview?.Hide();
		if (settingsChanged)
		{
			settingsChanged = false;
		}
	}
}
