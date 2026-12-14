using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class RoadTool
{
	private sealed class Placer : PathTool
	{
		protected override string PieceName => "mm_road";

		protected override string TextPrefix => "road";

		protected override LandscapeSettings.RampPaint Paint => LandscapeSettings.roadPaint.Value;

		protected override ITerrainPath MakePath(IList<Vector3> points, bool closed)
		{
			return new RoadShape(points, Width * 0.5f, LandscapeSettings.rampShoulderWidth.Value, closed);
		}

		protected override RoadShape Outline(ITerrainPath path, IList<Vector3> points, bool closed)
		{
			return (RoadShape)path;
		}

		protected override bool CheckLine(ITerrainPath path, out string reason)
		{
			reason = string.Empty;
			float value = LandscapeSettings.rampMaxSlope.Value;
			if (path.Length < 2f)
			{
				reason = RampText.Get("ramp_err_short");
				return false;
			}
			if (path.SlopeDegrees > value)
			{
				reason = RampText.Get("ramp_err_slope", path.SlopeDegrees.ToString("F0"), value.ToString("F0"));
				return false;
			}
			if (path.EstimatedArea > (float)LandscapeSettings.rampMaxVertices.Value)
			{
				reason = RampText.Get("road_err_size");
				return false;
			}
			return true;
		}

		protected override bool OnScroll(Player player, bool forward)
		{
			if (LandscapeSettings.roadPaintModKey.Value != KeyCode.None && Input.GetKey(LandscapeSettings.roadPaintModKey.Value))
			{
				LandscapeSettings.roadPaint.Value = RampTerrain.NextPaint(LandscapeSettings.roadPaint.Value, forward, player);
				player.Message(MessageHud.MessageType.Center, RampText.Get("road_paint_changed", RampText.Get("ramp_paint_" + LandscapeSettings.roadPaint.Value.ToString().ToLowerInvariant())));
				return false;
			}
			float value = LandscapeSettings.rampMinWidth.Value;
			float max = Mathf.Max(value, LandscapeSettings.rampMaxWidth.Value);
			LandscapeSettings.roadWidth.Value = Mathf.Clamp(Mathf.Round(Width) + (forward ? 1f : (-1f)), value, max);
			player.Message(MessageHud.MessageType.Center, RampText.Get("road_width_changed", Width.ToString("0.#")));
			return true;
		}
	}

	internal const string PieceName = "mm_road";

	private static readonly Placer placer = new Placer();

	internal static bool IsActive => placer.IsActive;

	internal static bool IsPlacing => placer.IsPlacing;

	internal static float Width
	{
		get
		{
			float value = LandscapeSettings.rampMinWidth.Value;
			return Mathf.Clamp(LandscapeSettings.roadWidth.Value, value, Mathf.Max(value, LandscapeSettings.rampMaxWidth.Value));
		}
	}

	internal static bool IsRoadPiece(Piece piece)
	{
		return placer.IsPiece(piece);
	}

	internal static void Dispose()
	{
		placer.Dispose();
	}

	internal static void Update()
	{
		placer.Update();
	}

	internal static bool OnPlaceClicked(Player player)
	{
		return placer.OnPlaceClicked(player);
	}
}
