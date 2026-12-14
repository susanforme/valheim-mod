using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.DirtyHoe;

internal static class MoatTool
{
	private sealed class Placer : PathTool
	{
		protected override string PieceName => "mm_moat";

		protected override string TextPrefix => "moat";

		protected override MainConfig.RampPaint Paint
		{
			get
			{
				if (MainConfig.riverPaint.Value != MainConfig.RampPaint.Snow)
				{
					return MainConfig.riverPaint.Value;
				}
				return MainConfig.RampPaint.Dirt;
			}
		}

		protected override Color PreviewColor => RoadPreview.WaterColor;

		protected override ITerrainPath MakePath(IList<Vector3> points, bool closed)
		{
			return new RiverShape(points, Width * 0.5f, MainConfig.rampShoulderWidth.Value, Depth, MainConfig.riverMaxSlope.Value, null, level: true, closed);
		}

		protected override RoadShape Outline(ITerrainPath path, IList<Vector3> points, bool closed)
		{
			RiverShape riverShape = (RiverShape)path;
			float num = riverShape.HalfWidth + riverShape.Bank;
			return new RoadShape(points, riverShape.StripHalfWidth, Mathf.Max(0f, num - riverShape.StripHalfWidth), riverShape.Closed);
		}

		protected override bool CheckLine(ITerrainPath path, out string reason)
		{
			reason = string.Empty;
			if (path.Length < 2f)
			{
				reason = RampText.Get("ramp_err_short");
				return false;
			}
			if (path.EstimatedArea > (float)MainConfig.rampMaxVertices.Value)
			{
				reason = RampText.Get("moat_err_size");
				return false;
			}
			return true;
		}

		protected override string Label(ITerrainPath path)
		{
			RiverShape riverShape = (RiverShape)path;
			return RampText.Get("moat_label", riverShape.Length.ToString("F0"), Width.ToString("0.#"), Depth.ToString("0.#"), riverShape.MaxDig.ToString("0.#"));
		}

		protected override bool OnScroll(Player player, bool forward)
		{
			float num = (forward ? 1f : (-1f));
			if (MainConfig.riverDepthModKey.Value != KeyCode.None && Input.GetKey(MainConfig.riverDepthModKey.Value))
			{
				MainConfig.moatDepth.Value = Mathf.Clamp(Mathf.Round(Depth / 0.5f) * 0.5f + num * 0.5f, 0.5f, 6f);
				player.Message(MessageHud.MessageType.Center, RampText.Get("moat_depth_changed", Depth.ToString("0.#")));
			}
			else
			{
				MainConfig.moatWidth.Value = Mathf.Clamp(Mathf.Round(Width) + num, 2f, 30f);
				player.Message(MessageHud.MessageType.Center, RampText.Get("moat_width_changed", Width.ToString("0.#")));
			}
			return true;
		}

		protected override void OnUpdate(Player player)
		{
			RiverTool.HandleRemove(player);
		}

		protected override bool CanBuild(ITerrainPath path, out string reason)
		{
			if (!CheckLine(path, out reason))
			{
				return false;
			}
			RiverShape riverShape = (RiverShape)path;
			for (int i = 0; i < riverShape.Points.Count; i += 4)
			{
				Heightmap heightmap = Heightmap.FindHeightmap(riverShape.Points[i]);
				if (heightmap == null || heightmap.IsDistantLod)
				{
					reason = RampText.Get("river_err_far");
					return false;
				}
			}
			return true;
		}

		protected override void Apply(RampPlan plan, ITerrainPath path)
		{
			Dictionary<long, byte[]> groundByZone = new Dictionary<long, byte[]>();
			RampTerrain.Apply(plan, delegate(Heightmap heightmap, TerrainComp comp, RampHeightmapEdit edit)
			{
				groundByZone[RiverSection.ZoneKey(heightmap.transform.position)] = RiverSection.CaptureGround(heightmap, comp, edit);
			});
			long riverId = RiverSection.Spawn((RiverShape)path, groundByZone);
			BankPlants.Plant((RiverShape)path, riverId);
			RiverSection.RememberUndo(plan, riverId);
		}
	}

	internal const string PieceName = "mm_moat";

	private const float DepthStep = 0.5f;

	private static readonly Placer placer = new Placer();

	internal static bool IsActive => placer.IsActive;

	internal static bool IsPlacing => placer.IsPlacing;

	internal static float Width => Mathf.Clamp(MainConfig.moatWidth.Value, 2f, 30f);

	internal static float Depth => Mathf.Clamp(MainConfig.moatDepth.Value, 0.5f, 6f);

	internal static bool IsMoatPiece(Piece piece)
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
