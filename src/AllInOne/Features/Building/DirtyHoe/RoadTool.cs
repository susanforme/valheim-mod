using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.DirtyHoe;

internal static class RoadTool
{
	private sealed class Placer : PathTool
	{
		protected override string PieceName => "mm_road";

		protected override string TextPrefix => "road";

		protected override MainConfig.RampPaint Paint => MainConfig.roadPaint.Value;

		protected override ITerrainPath MakePath(IList<Vector3> points, bool closed)
		{
			return new RoadShape(points, Width * 0.5f, MainConfig.rampShoulderWidth.Value, closed);
		}

		protected override RoadShape Outline(ITerrainPath path, IList<Vector3> points, bool closed)
		{
			return (RoadShape)path;
		}

		protected override bool CheckLine(ITerrainPath path, out string reason)
		{
			reason = string.Empty;
			float value = MainConfig.rampMaxSlope.Value;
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
			if (path.EstimatedArea > (float)MainConfig.rampMaxVertices.Value)
			{
				reason = RampText.Get("road_err_size");
				return false;
			}
			return true;
		}

		protected override bool OnScroll(Player player, bool forward)
		{
			if (MainConfig.roadPaintModKey.Value != KeyCode.None && Input.GetKey(MainConfig.roadPaintModKey.Value))
			{
				MainConfig.roadPaint.Value = RampTerrain.NextPaint(MainConfig.roadPaint.Value, forward, player);
				player.Message(MessageHud.MessageType.Center, RampText.Get("road_paint_changed", RampText.Get("ramp_paint_" + MainConfig.roadPaint.Value.ToString().ToLowerInvariant())));
				return false;
			}
			float value = MainConfig.rampMinWidth.Value;
			float max = Mathf.Max(value, MainConfig.rampMaxWidth.Value);
			MainConfig.roadWidth.Value = Mathf.Clamp(Mathf.Round(Width) + (forward ? 1f : (-1f)), value, max);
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
			float value = MainConfig.rampMinWidth.Value;
			return Mathf.Clamp(MainConfig.roadWidth.Value, value, Mathf.Max(value, MainConfig.rampMaxWidth.Value));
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
