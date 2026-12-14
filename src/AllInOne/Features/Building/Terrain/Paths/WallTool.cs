using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class WallTool
{
	private sealed class Placer : PathTool
	{
		protected override string PieceName => "mm_wall";

		protected override string TextPrefix => "wall";

		protected override LandscapeSettings.RampPaint Paint => LandscapeSettings.wallPaint.Value;

		protected override ITerrainPath MakePath(IList<Vector3> points, bool closed)
		{
			return new WallShape(points, closed, LandscapeSettings.wallCrestWidth.Value, LandscapeSettings.wallHeight.Value, LandscapeSettings.wallFaceSlope.Value, LandscapeSettings.wallLevelCrest.Value, GroundAt);
		}

		protected override RoadShape Outline(ITerrainPath path, IList<Vector3> points, bool closed)
		{
			return ((WallShape)path).Line;
		}

		protected override bool CheckLine(ITerrainPath path, out string reason)
		{
			reason = string.Empty;
			if (path.Length < 2f)
			{
				reason = RampText.Get("ramp_err_short");
				return false;
			}
			if (path.EstimatedArea > (float)LandscapeSettings.rampMaxVertices.Value)
			{
				reason = RampText.Get("wall_err_size");
				return false;
			}
			return true;
		}

		protected override string Label(ITerrainPath path)
		{
			WallShape wallShape = (WallShape)path;
			object[] obj = new object[4]
			{
				wallShape.Length.ToString("F0"),
				null,
				null,
				null
			};
			float height = wallShape.Height;
			obj[1] = height.ToString("0.#");
			obj[2] = wallShape.CrestWidth.ToString("0.#");
			obj[3] = wallShape.Footprint.ToString("0.#");
			return RampText.Get("wall_label", obj);
		}

		protected override bool OnScroll(Player player, bool forward)
		{
			if (LandscapeSettings.wallHeightModKey.Value != KeyCode.None && Input.GetKey(LandscapeSettings.wallHeightModKey.Value))
			{
				LandscapeSettings.wallHeight.Value = Step(LandscapeSettings.wallHeight, forward ? 0.5f : (-0.5f));
				player.Message(MessageHud.MessageType.Center, RampText.Get("wall_height_changed", LandscapeSettings.wallHeight.Value.ToString("0.#")));
			}
			else
			{
				LandscapeSettings.wallCrestWidth.Value = Step(LandscapeSettings.wallCrestWidth, forward ? 1f : (-1f));
				player.Message(MessageHud.MessageType.Center, RampText.Get("wall_width_changed", LandscapeSettings.wallCrestWidth.Value.ToString("0.#")));
			}
			return true;
		}

		private static float Step(BrushChoice<float> entry, float step)
		{
			float num = Mathf.Abs(step);
			float num2 = Mathf.Round(entry.Value / num) * num + step;
			if (entry.Description.AcceptableValues == null)
			{
				return num2;
			}
			return (float)entry.Description.AcceptableValues.Clamp(num2);
		}
	}

	internal const string PieceName = "mm_wall";

	private static readonly Placer placer = new Placer();

	internal static bool IsActive => placer.IsActive;

	internal static bool IsPlacing => placer.IsPlacing;

	internal static bool IsWallPiece(Piece piece)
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

	private static float GroundAt(float x, float z)
	{
		if (!(ZoneSystem.instance != null) || !ZoneSystem.instance.GetGroundHeight(new Vector3(x, 0f, z), out var height))
		{
			return -10000f;
		}
		return height;
	}
}
