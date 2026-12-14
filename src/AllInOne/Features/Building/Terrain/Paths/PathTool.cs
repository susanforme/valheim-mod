using System.Collections.Generic;
using HarmonyLib;
using Jotunn;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal abstract class PathTool
{
	private const float BuildDistance = 1f;

	private const int MinLoopPoints = 3;

	private static readonly AccessTools.FieldRef<Player, GameObject> PlacementGhost = AccessTools.FieldRefAccess<Player, GameObject>("m_placementGhost");

	private readonly List<Vector3> waypoints = new List<Vector3>();

	private readonly List<Vector3> tentative = new List<Vector3>();

	private RoadPreview preview;

	private bool previewFailed;

	private bool active;

	private bool settingsChanged;

	private Vector3 lastCursor;

	private bool hasCursor;

	private ITerrainPath shown;

	private RoadShape shownOutline;

	private Vector3 shownCursor;

	private int shownVersion = -1;

	private int version;

	private bool shownValid;

	protected abstract string PieceName { get; }

	protected abstract string TextPrefix { get; }

	protected abstract LandscapeSettings.RampPaint Paint { get; }

	protected virtual Color PreviewColor => RoadPreview.RoadColor;

	internal bool IsActive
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

	internal bool IsPlacing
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

	protected abstract ITerrainPath MakePath(IList<Vector3> points, bool closed);

	protected abstract RoadShape Outline(ITerrainPath path, IList<Vector3> points, bool closed);

	protected abstract bool CheckLine(ITerrainPath path, out string reason);

	protected abstract bool OnScroll(Player player, bool forward);

	protected virtual string Label(ITerrainPath path)
	{
		return null;
	}

	protected virtual void OnUpdate(Player player)
	{
	}

	protected virtual bool CanBuild(ITerrainPath path, out string reason)
	{
		reason = string.Empty;
		return true;
	}

	protected virtual void Apply(RampPlan plan, ITerrainPath path)
	{
		RampTerrain.Apply(plan);
	}

	internal bool IsPiece(Piece piece)
	{
		if (piece != null)
		{
			return Utils.GetPrefabName(piece.gameObject.name) == PieceName;
		}
		return false;
	}

	internal void Dispose()
	{
		Deactivate();
		preview?.Dispose();
		preview = null;
	}

	internal void Update()
	{
		Player localPlayer = Player.m_localPlayer;
		Piece piece = ((localPlayer != null && localPlayer.InPlaceMode()) ? localPlayer.GetSelectedPiece() : null);
		if (!IsPiece(piece))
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
		OnUpdate(localPlayer);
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
			bool closed;
			List<Vector3> list = Planned(snapped, out closed);
			shown = MakePath(list, closed);
			shownOutline = Outline(shown, list, closed);
			shownValid = list.Count < 2 || CheckLine(shown, out var _);
		}
		bool flag2 = ClosesLoop(snapped);
		preview?.Show(shownOutline, tentative, shownValid && flag, flag2 || IsBuildClick(snapped), Label(shown), flag2 ? RampText.Get("path_label_close") : null);
	}

	internal bool OnPlaceClicked(Player player)
	{
		if (!TryGetCursor(player, out var snapped))
		{
			player.Message(MessageHud.MessageType.Center, RampText.Get("ramp_err_terrain"));
			return false;
		}
		if (IsBuildClick(snapped))
		{
			return Build(player, snapped, closed: false);
		}
		if (ClosesLoop(snapped))
		{
			return Build(player, snapped, closed: true);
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
		if (waypoints.Count > 0 && !CheckLine(MakePath(Planned(snapped, out var closed), closed), out var reason))
		{
			player.Message(MessageHud.MessageType.Center, reason);
			return false;
		}
		waypoints.Add(snapped);
		version++;
		PlayPointEffect(snapped);
		player.Message(MessageHud.MessageType.TopLeft, RampText.Get(TextPrefix + "_point_set", waypoints.Count));
		return false;
	}

	private bool Build(Player player, Vector3 at, bool closed)
	{
		ITerrainPath path = MakePath(waypoints, closed);
		if (!CanBuild(path, out var reason))
		{
			player.Message(MessageHud.MessageType.Center, reason);
			return false;
		}
		RampPlan rampPlan = RampTerrain.BuildPlan(path, Paint, TextPrefix + "_err_size");
		if (!rampPlan.IsValid)
		{
			player.Message(MessageHud.MessageType.Center, rampPlan.Reason);
			return false;
		}
		if (!RampTerrain.CheckAccess(path, out reason))
		{
			player.Message(MessageHud.MessageType.Center, reason);
			return false;
		}
		if (!HoeAuthority.ConfirmPath(player, rampPlan)) return false;
		Apply(rampPlan, path);
		PlayPointEffect(at);
		player.Message(MessageHud.MessageType.TopLeft, RampText.Get(TextPrefix + "_built"));
		ResetPoints();
		return true;
	}

	private bool IsBuildClick(Vector3 cursor)
	{
		if (waypoints.Count >= 2)
		{
			return RoadShape.Flat(waypoints[waypoints.Count - 1], cursor) < 1f;
		}
		return false;
	}

	private bool ClosesLoop(Vector3 cursor)
	{
		if (waypoints.Count >= 3 && RoadShape.Flat(waypoints[0], cursor) < 1f)
		{
			return !IsBuildClick(cursor);
		}
		return false;
	}

	private List<Vector3> Planned(Vector3 cursor, out bool closed)
	{
		closed = ClosesLoop(cursor);
		tentative.Clear();
		tentative.AddRange(waypoints);
		if (!closed && (waypoints.Count == 0 || RoadShape.Flat(waypoints[waypoints.Count - 1], cursor) >= 1f))
		{
			tentative.Add(cursor);
		}
		return tentative;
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

	private void HandleStepBack(Player player)
	{
		if (waypoints.Count != 0 && !TerrainReset_Patches.IgnoreKeyPresses() && TerrainReset_Patches.CheckKeyDown(LandscapeSettings.rampCancelKey.Value))
		{
			waypoints.RemoveAt(waypoints.Count - 1);
			version++;
			player.Message(MessageHud.MessageType.TopLeft, RampText.Get(TextPrefix + "_point_removed", waypoints.Count));
		}
	}

	private void HandleScroll(Player player)
	{
		float y = Input.mouseScrollDelta.y;
		if (y != 0f && !TerrainReset_Patches.IgnoreKeyPresses())
		{
			if (OnScroll(player, y > 0f))
			{
				version++;
			}
			settingsChanged = true;
		}
	}

	private static void PlayPointEffect(Vector3 position)
	{
		AddPrefabs.buildHoe?.Create(position, Quaternion.identity);
	}

	private void EnsurePreview()
	{
		if (preview == null && !previewFailed && !LandscapeTools.IsHeadless())
		{
			RoadPreview roadPreview = new RoadPreview(PreviewColor);
			if (roadPreview.IsUsable)
			{
				preview = roadPreview;
				return;
			}
			previewFailed = true;
			AllInOnePlugin.Log.LogWarning("[MyDirtyHoe] No shader available for the " + TextPrefix + " preview; the " + TextPrefix + " will work without it.");
		}
	}

	private void ResetPoints()
	{
		waypoints.Clear();
		version++;
		hasCursor = false;
	}

	private void Deactivate()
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
