using HarmonyLib;
using Jotunn;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class RampTool
{
	private enum Stage
	{
		Start,
		End,
		Width
	}

	internal const string PieceName = "mm_ramp";

	internal const string TerracePieceName = "mm_terrace";

	private const float StepHeightStep = 0.5f;

	private static readonly AccessTools.FieldRef<Player, GameObject> PlacementGhost = AccessTools.FieldRefAccess<Player, GameObject>("m_placementGhost");

	private static RampPreview preview;

	private static bool previewFailed;

	private static bool active;

	private static Stage stage;

	private static Vector3 startPoint;

	private static Vector3 endPoint;

	private static RampPlan plan;

	private static int planWidth = -1;

	private static bool paintChanged;

	private static Vector3 lastCursor;

	private static bool hasCursor;

	private static bool terrace;

	private static bool stepChanged;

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
				return stage != Stage.Start;
			}
			return false;
		}
	}

	internal static float StepHeight => Mathf.Clamp(LandscapeSettings.terraceStepHeight.Value, 0.5f, 4f);

	internal static bool IsRampPiece(Piece piece)
	{
		if (piece == null)
		{
			return false;
		}
		string prefabName = Utils.GetPrefabName(piece.gameObject.name);
		if (!(prefabName == "mm_ramp"))
		{
			return prefabName == "mm_terrace";
		}
		return true;
	}

	private static bool IsTerracePiece(Piece piece)
	{
		if (piece != null)
		{
			return Utils.GetPrefabName(piece.gameObject.name) == "mm_terrace";
		}
		return false;
	}

	private static string PaintName(LandscapeSettings.RampPaint paint)
	{
		return RampText.Get("ramp_paint_" + paint.ToString().ToLowerInvariant());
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
		Piece piece = ((localPlayer != null && localPlayer.InPlaceMode()) ? localPlayer.GetSelectedPiece() : null);
		if (!IsRampPiece(piece))
		{
			if (active)
			{
				Deactivate();
			}
			return;
		}
		bool flag = IsTerracePiece(piece);
		if (active && flag != terrace)
		{
			ResetStages();
		}
		terrace = flag;
		active = true;
		if (Hud.IsPieceSelectionVisible())
		{
			preview?.Hide();
			return;
		}
		EnsurePreview();
		HandleStepBack();
		if (terrace)
		{
			HandleStepScroll(localPlayer);
		}
		else
		{
			HandlePaintScroll(localPlayer);
		}
		bool live = true;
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
			live = false;
		}
		switch (stage)
		{
		case Stage.Start:
			preview?.ShowPoint(snapped);
			break;
		case Stage.End:
			UpdateEndStage(snapped, live);
			break;
		default:
			UpdateWidthStage(snapped, live);
			break;
		}
	}

	internal static bool OnPlaceClicked(Player player)
	{
		if (stage != Stage.Width)
		{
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
		}
		if (!TryGetCursor(player, out var snapped))
		{
			player.Message(MessageHud.MessageType.Center, RampText.Get("ramp_err_terrain"));
			return false;
		}
		switch (stage)
		{
		case Stage.Start:
			startPoint = snapped;
			stage = Stage.End;
			PlayPointEffect(snapped);
			return false;
		case Stage.End:
		{
			if (!IsLineAllowed(new RampShape(startPoint, snapped, 0f, 0f), out var reason2))
			{
				player.Message(MessageHud.MessageType.Center, reason2);
				return false;
			}
			endPoint = snapped;
			stage = Stage.Width;
			plan = null;
			planWidth = -1;
			PlayPointEffect(snapped);
			return false;
		}
		default:
		{
			RampPlan rampPlan = BuildWidthPlan(snapped, fresh: true);
			if (!rampPlan.IsValid)
			{
				player.Message(MessageHud.MessageType.Center, rampPlan.Reason);
				return false;
			}
			if (!RampTerrain.CheckAccess(rampPlan.Shape, out var reason))
			{
				player.Message(MessageHud.MessageType.Center, reason);
				return false;
			}
			if (!HoeAuthority.ConfirmPath(player, rampPlan)) return false;
			RampTerrain.Apply(rampPlan);
			PlayPointEffect(snapped);
			player.Message(MessageHud.MessageType.TopLeft, RampText.Get(terrace ? "terrace_built" : "ramp_built"));
			ResetStages();
			return true;
		}
		}
	}

	private static void UpdateEndStage(Vector3 snapped, bool live)
	{
		string reason;
		bool valid = live && IsLineAllowed(new RampShape(startPoint, snapped, 0f, 0f), out reason);
		preview?.ShowLine(startPoint, snapped, valid);
	}

	private static bool IsLineAllowed(RampShape line, out string reason)
	{
		reason = string.Empty;
		if (line.Length < 2f)
		{
			reason = RampText.Get("ramp_err_short");
			return false;
		}
		float value = LandscapeSettings.rampMaxSlope.Value;
		if (!terrace && line.SlopeDegrees > value)
		{
			reason = RampText.Get("ramp_err_slope", line.SlopeDegrees.ToString("F0"), value.ToString("F0"));
			return false;
		}
		RampPlan rampPlan = BuildPlan(new RampShape(line.Start, line.End, 0f, LandscapeSettings.rampShoulderWidth.Value));
		if (!rampPlan.IsValid)
		{
			reason = rampPlan.Reason;
			return false;
		}
		return true;
	}

	private static void UpdateWidthStage(Vector3 snapped, bool live)
	{
		RampPlan rampPlan = BuildWidthPlan(snapped);
		string extra = null;
		if (terrace)
		{
			TerraceShape terraceShape = new TerraceShape(rampPlan.Shape, StepHeight);
			extra = RampText.Get("terrace_label", terraceShape.Steps, Mathf.Abs(terraceShape.StepHeight).ToString("0.0"));
		}
		preview?.ShowShape(rampPlan.Shape, rampPlan.IsValid && live, extra);
	}

	private static RampPlan BuildPlan(RampShape shape)
	{
		if (!terrace)
		{
			return RampTerrain.BuildPlan(shape);
		}
		TerraceShape terraceShape = new TerraceShape(shape, StepHeight);
		RampPlan rampPlan = ((terraceShape.Steps <= 1 || !(terraceShape.Tread < 1.5f)) ? RampTerrain.BuildPlan(terraceShape, LandscapeSettings.rampPaint.Value, "ramp_err_size") : new RampPlan
		{
			Path = terraceShape,
			Reason = RampText.Get("terrace_err_steep")
		});
		rampPlan.Shape = shape;
		return rampPlan;
	}

	private static RampPlan BuildWidthPlan(Vector3 cursor, bool fresh = false)
	{
		Vector3 vector = endPoint - startPoint;
		Vector2 normalized = new Vector2(vector.x, vector.z).normalized;
		float f = Vector2.Dot(rhs: new Vector2(0f - normalized.y, normalized.x), lhs: new Vector2(cursor.x - startPoint.x, cursor.z - startPoint.z));
		float value = LandscapeSettings.rampMinWidth.Value;
		int num = Mathf.RoundToInt(Mathf.Clamp(max: Mathf.Max(value, LandscapeSettings.rampMaxWidth.Value), value: Mathf.Abs(f) * 2f, min: value));
		if (fresh || plan == null || num != planWidth)
		{
			planWidth = num;
			plan = BuildPlan(new RampShape(startPoint, endPoint, (float)num * 0.5f, LandscapeSettings.rampShoulderWidth.Value));
		}
		return plan;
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

	private static void HandleStepBack()
	{
		if (stage != Stage.Start && !TerrainReset_Patches.IgnoreKeyPresses() && TerrainReset_Patches.CheckKeyDown(LandscapeSettings.rampCancelKey.Value))
		{
			stage = ((stage == Stage.Width) ? Stage.End : Stage.Start);
			plan = null;
			planWidth = -1;
		}
	}

	private static void HandlePaintScroll(Player player)
	{
		float y = Input.mouseScrollDelta.y;
		if (y != 0f && !TerrainReset_Patches.IgnoreKeyPresses())
		{
			LandscapeSettings.rampPaint.Value = RampTerrain.NextPaint(LandscapeSettings.rampPaint.Value, y > 0f, player);
			paintChanged = true;
			player.Message(MessageHud.MessageType.Center, RampText.Get("ramp_paint_changed", PaintName(LandscapeSettings.rampPaint.Value)));
		}
	}

	private static void HandleStepScroll(Player player)
	{
		float y = Input.mouseScrollDelta.y;
		if (y != 0f && !TerrainReset_Patches.IgnoreKeyPresses())
		{
			float num = ((y > 0f) ? 0.5f : (-0.5f));
			LandscapeSettings.terraceStepHeight.Value = Mathf.Clamp(Mathf.Round(StepHeight / 0.5f) * 0.5f + num, 0.5f, 4f);
			stepChanged = true;
			plan = null;
			planWidth = -1;
			player.Message(MessageHud.MessageType.Center, RampText.Get("terrace_step_changed", StepHeight.ToString("0.0")));
		}
	}

	private static void PlayPointEffect(Vector3 position)
	{
		AddPrefabs.buildHoe?.Create(position, Quaternion.identity);
	}

	private static void EnsurePreview()
	{
		if (preview == null && !previewFailed && !LandscapeTools.IsHeadless())
		{
			RampPreview rampPreview = new RampPreview();
			if (rampPreview.IsUsable)
			{
				preview = rampPreview;
				return;
			}
			previewFailed = true;
			AllInOnePlugin.Log.LogWarning("[MyDirtyHoe] No shader available for the ramp preview; the ramp will work without it.");
		}
	}

	private static void ResetStages()
	{
		stage = Stage.Start;
		plan = null;
		planWidth = -1;
		hasCursor = false;
	}

	private static void Deactivate()
	{
		active = false;
		ResetStages();
		preview?.Hide();
		if (paintChanged || stepChanged)
		{
			paintChanged = false;
			stepChanged = false;
		}
	}
}
