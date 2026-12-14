using System;
using System.Collections.Generic;
using System.Linq;
using AllInOne.PortalList;
using UnityEngine;

namespace AllInOne.DirtyHoe;

internal static partial class HoeAuthority
{
	// A path can cross wards far from either end. Send the actual edited rows of
	// each heightmap. Positive lengths count vertices, negative lengths paint cells.
	private const int MaxRows = 16384;
	private static byte[] approvedPath;

	private static bool IsPath(string name) => name is RampTool.PieceName or RampTool.TerracePieceName
		or RoadTool.PieceName or WallTool.PieceName or MoatTool.PieceName or RiverTool.PieceName;

	private static ZPackage Describe(RampPlan plan)
	{
		var data = new ZPackage();
		data.Write(plan.Path.SlopeDegrees);
		data.Write(plan.Path.EstimatedArea);
		foreach (var edit in plan.Edits)
		{
			var map = edit.Heightmap;
			var centre = map.transform.position;
			float step = map.m_scale;
			int half = map.m_width / 2;
			void WriteRow(int x, int y, int count, bool paint)
			{
				float offset = half + (paint ? .5f : 0f);
				data.Write(centre.x + (x - offset) * step);
				data.Write(centre.z + (y - offset) * step);
				data.Write(step);
				data.Write(paint ? -count : count);
			}
			for (int i = 0; i < edit.Vertices.Count;)
			{
				var first = edit.Vertices[i++];
				int count = 1;
				while (i < edit.Vertices.Count && edit.Vertices[i].Y == first.Y && edit.Vertices[i].X == first.X + count)
				{ i++; count++; }
				WriteRow(first.X, first.Y, count, false);
			}
			for (int i = 0; i < edit.Paint.Count;)
			{
				var first = edit.Paint[i++];
				int count = 1;
				while (i < edit.Paint.Count && edit.Paint[i].Y == first.Y && edit.Paint[i].X == first.X + count)
				{ i++; count++; }
				WriteRow(first.X, first.Y, count, true);
			}
		}
		return data;
	}

	// The preview is local. Only the final click can change terrain or consume resources.
	internal static bool ConfirmPath(Player player, RampPlan plan)
	{
		var piece = player.GetSelectedPiece();
		if (!net || !piece || !IsPath(piece.name) || !player.m_placementGhost || !plan.IsValid) return false;
		var point = player.m_placementGhost.transform.position;
		var data = Describe(plan);
		if (net.IsServer())
		{
			data.SetPos(0);
			if (CheckPath(data, point, player.GetPlayerID())) return true;
			Notice(Loc.T("PathPermission.Path_exceeds_range_slope_or_point_limits"));
			return false;
		}
		var bytes = data.GetArray();
		if (replaying) return approvedPath != null && approvedPath.SequenceEqual(bytes);
		if (waiting != null) return false;
		if (bytes.Length > 8 + MaxRows * 16)
		{
			Notice(Loc.T("PathPermission.Path_too_large_Work_in_sections"));
			return false;
		}
		float radius = Radius(piece);
		Run(Operation.Path, point, radius, () =>
		{
			if (player != Player.m_localPlayer) return;
			approved = piece;
			approvedPoint = point;
			approvedRadius = radius;
			approvedPath = bytes;
		}, piece.name.GetStableHashCode(), path: bytes);
		return false;
	}

	private static bool CheckPath(ZPackage data, Vector3 click, long player)
	{
		int size = data.Size() - data.GetPos();
		if (size < 24 || size > 8 + MaxRows * 16 || (size - 8) % 16 != 0) return false;
		int max = MainConfig.rampMaxVertices.Value;
		float slope = data.ReadSingle(), area = data.ReadSingle();
		if (!(slope >= 0 && slope <= MainConfig.rampMaxSlope.Value && area >= 0 && area <= 3 * max)) return false;
		int vertices = 0, paint = 0;
		var cells = new Dictionary<Vector2Int, List<Vector3>>();
		while (data.GetPos() < data.Size())
		{
			float x = data.ReadSingle(), z = data.ReadSingle(), step = data.ReadSingle();
			int n = data.ReadInt();
			if (n == 0 || n < -1024 || n > 1024 || !(step > 0 && step <= 64)) return false;
			if (n > 0) vertices += n;
			else paint -= n;
			if (vertices > max || paint > 4 * max) return false;
			for (int i = 0; i < Math.Abs(n); ++i)
			{
				var point = new Vector3(x + i * step, click.y, z);
				if (!PortalMapPolicy.Near(point.x - click.x, 0, z - click.z, 512f)) return false;
				var tile = new Vector2Int(Mathf.FloorToInt(point.x / 64f), Mathf.FloorToInt(z / 64f));
				if (!cells.TryGetValue(tile, out var batch)) cells.Add(tile, batch = new List<Vector3>());
				batch.Add(point);
			}
		}
		foreach (var pair in cells)
		{
			var centre = new Vector3(pair.Key.x * 64f + 32, click.y, pair.Key.y * 64f + 32);
			if (!PortalPermissions.CanChange(centre, player, 46f, pair.Value)) return false;
		}
		return true;
	}
}
