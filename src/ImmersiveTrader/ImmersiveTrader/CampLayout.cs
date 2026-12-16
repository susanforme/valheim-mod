using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace ImmersiveTrader;

internal static class CampLayout
{
	internal sealed record Entrance(Vector3 Position, Vector3 Outward);

	internal sealed record Result(Vector3 BuildingPosition, float BuildingRotationY, Vector3? TraderPosition, float TraderRotationY, Vector3? BoardPosition, float BoardRotationY, Vector3? CaravanPosition = null, float CaravanRotationY = 0f);

	internal sealed record Placement(CampBlueprintConfig.Building Building, BlueprintLibrary.Blueprint Blueprint, Vector3 Position, float RotationY)
	{
		internal Vector2 Half => new Vector2(Blueprint.Size.x * 0.5f + 1.5f, Blueprint.Size.z * 0.5f + 1.5f);

		internal float Radius => Blueprint.Pieces.Max((BlueprintLibrary.Piece p) => new Vector2(p.Position.x - Blueprint.Origin.x, p.Position.z - Blueprint.Origin.z).magnitude) + 1.5f;

		internal bool Contains(Vector3 campPoint)
		{
			Vector3 vector = Quaternion.Euler(0f, 0f - RotationY, 0f) * (campPoint - Position);
			if (Mathf.Abs(vector.x) <= Half.x - 1.5f)
			{
				return Mathf.Abs(vector.z) <= Half.y - 1.5f;
			}
			return false;
		}
	}

	internal sealed record Plan(IReadOnlyList<Placement> Buildings, Vector3 TraderPosition, float TraderRotationY, bool FindFloor, bool Indoor, Vector3? BoardPosition, float BoardRotationY, bool DependsOnWater, string? Seat = null, Vector3? CaravanPosition = null, float CaravanRotationY = 0f, bool BoardExact = false, float SeatPull = 0f, Vector3? WagonPosition = null, float WagonRotationY = 0f, Vector3? DummyPosition = null, float DummyRotationY = 0f);

	private static bool IsDoor(string prefab)
	{
		if (prefab.IndexOf("door", StringComparison.OrdinalIgnoreCase) < 0)
		{
			return prefab.IndexOf("gate", StringComparison.OrdinalIgnoreCase) >= 0;
		}
		return true;
	}

	internal static Entrance? FindEntrance(CampBlueprintConfig.Building building, BlueprintLibrary.Blueprint blueprint)
	{
		if (building.Entrance.HasValue)
		{
			Vector3 position = new Vector3(building.Entrance.Value.x - blueprint.Origin.x, 0f, building.Entrance.Value.y - blueprint.Origin.z);
			Vector3 outward;
			if (building.EntranceOut.HasValue)
			{
				outward = new Vector3(building.EntranceOut.Value.x, 0f, building.EntranceOut.Value.y).normalized;
			}
			else
			{
				outward = ((position.sqrMagnitude > 0.01f) ? position.normalized : Vector3.forward);
			}
			return new Entrance(position, outward);
		}
		float ground = blueprint.Origin.y;
		List<BlueprintLibrary.Piece> list = blueprint.Pieces.Where((BlueprintLibrary.Piece p) => ((Has(p, "door") && !Has(p, "hanging")) || Has(p, "gate")) && Low(p)).ToList();
		if (list.Count == 0)
		{
			list = blueprint.Pieces.Where((BlueprintLibrary.Piece p) => Has(p, "stair") && Low(p)).ToList();
		}
		if (list.Count == 0)
		{
			list = blueprint.Pieces.Where((BlueprintLibrary.Piece p) => Has(p, "door") && !Has(p, "hanging")).ToList();
		}
		if (list.Count == 0)
		{
			return null;
		}
		BlueprintLibrary.Piece piece = list.OrderByDescending(Cover).ThenByDescending((BlueprintLibrary.Piece p) => Flat(p.Position - blueprint.Origin).magnitude - (p.Position.y - ground) * 0.5f).First();
		Vector3 v = piece.Position - blueprint.Origin;
		float y = (Has(piece, "stair") ? (v.y + 1f) : (v.y - 1f));
		return new Entrance(new Vector3(v.x, y, v.z), Facing(piece, Flat(v)));
		int Cover(BlueprintLibrary.Piece d)
		{
			return Enumerable.Count(blueprint.Pieces, (BlueprintLibrary.Piece p) => (Has(p, "roof") || Has(p, "floor")) && p.Position.y > d.Position.y + 1.2f && p.Position.y < d.Position.y + 6f && new Vector2(p.Position.x - d.Position.x, p.Position.z - d.Position.z).magnitude < 3f);
		}
		static bool Has(BlueprintLibrary.Piece p, string word)
		{
			return p.Prefab.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;
		}
		bool Low(BlueprintLibrary.Piece p)
		{
			if (p.Position.y - ground < 3f)
			{
				return p.Position.y - ground > -1f;
			}
			return false;
		}
	}

	private static Vector3 Facing(BlueprintLibrary.Piece door, Vector3 towards)
	{
		Vector3 vector = ((towards.sqrMagnitude > 0.01f) ? towards.normalized : Vector3.forward);
		Vector3[] array = new Vector3[2]
		{
			door.Rotation * Vector3.forward,
			door.Rotation * Vector3.right
		};
		for (int i = 0; i < array.Length; i++)
		{
			Vector3 vector2 = Flat(array[i]);
			if (!(vector2.sqrMagnitude < 0.01f))
			{
				vector2.Normalize();
				float f = Vector3.Dot(vector2, vector);
				if (Mathf.Abs(f) > 0.6f)
				{
					return vector2 * Mathf.Sign(f);
				}
			}
		}
		return vector;
	}

	private static Vector3 InsideSpot(BlueprintLibrary.Blueprint blueprint, Entrance entrance, float depth, IReadOnlyCollection<string>? skipped = null)
	{
		Vector3 wanted = Flat(entrance.Position) - entrance.Outward * depth;
		float storey = entrance.Position.y;
		List<Vector3> obstacles = (from p in blueprint.Pieces
			where !Gone(p.Prefab) && !Has(p.Prefab, "floor") && !Has(p.Prefab, "rug") && !Has(p.Prefab, "carpet")
			select p.Position - blueprint.Origin into p
			where p.y > storey - 0.2f && p.y < storey + 2f
			select p).Select(Flat).ToList();
		return (from p in (from p in blueprint.Pieces
				where Has(p.Prefab, "floor")
				select p.Position - blueprint.Origin into p
				where p.y > storey - 0.8f && p.y < storey + 1.4f
				select p).Select(Flat)
			where Vector3.Dot(p - Flat(entrance.Position), -entrance.Outward) >= depth - 1f
			orderby Clearance(p) * 3f - (p - wanted).magnitude descending
			select p).Cast<Vector3?>().FirstOrDefault().GetValueOrDefault(wanted);
		float Clearance(Vector3 at)
		{
			if (obstacles.Count != 0)
			{
				return Mathf.Min(3f, obstacles.Min((Vector3 o) => (o - at).magnitude));
			}
			return 3f;
		}
		bool Gone(string prefab)
		{
			if (!BlueprintLibrary.SkippedByDefault(prefab))
			{
				if (skipped != null)
				{
					return skipped.Contains(prefab, StringComparer.OrdinalIgnoreCase);
				}
				return false;
			}
			return true;
		}
		static bool Has(string prefab, string word)
		{
			return prefab.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;
		}
	}

	private static Vector3 ClearBoardSpot(BlueprintLibrary.Blueprint blueprint, CampBlueprintConfig.Building building, Vector3 wanted, Vector3 facing)
	{
		IReadOnlyCollection<string> skipped = CampBlueprintConfig.SkipFor(building.TraderId);
		List<Vector3> obstacles = (from p in blueprint.Pieces
			where !BlueprintLibrary.SkippedByDefault(p.Prefab) && (skipped == null || !skipped.Contains(p.Prefab, StringComparer.OrdinalIgnoreCase)) && !Has(p.Prefab, "floor") && !Has(p.Prefab, "rug") && !Has(p.Prefab, "carpet") && !Has(p.Prefab, "Pickable") && !Has(p.Prefab, "vines")
			select p.Position - blueprint.Origin into p
			where p.y > -0.5f && p.y < 3f
			select p).Select(Flat).ToList();
		if (obstacles.Count == 0)
		{
			return wanted;
		}
		Vector3 forward = Flat(facing).normalized;
		Vector3 right = Vector3.Cross(Vector3.up, forward);
		Vector3 result = wanted;
		int num = Blocking(wanted);
		float num2 = 0f;
		if (num == 0)
		{
			return wanted;
		}
		float[] array = new float[5] { 0f, -1f, 1f, -2f, 2f };
		foreach (float num4 in array)
		{
			float[] array2 = new float[5] { 0f, -1f, 1f, -2f, 2f };
			foreach (float num6 in array2)
			{
				Vector3 vector = wanted + forward * num4 + right * num6;
				float magnitude = new Vector2(num4, num6).magnitude;
				if (!(magnitude > 2.01f))
				{
					int num7 = Blocking(vector);
					if (num7 < num || (num7 == num && magnitude < num2))
					{
						result = vector;
						num = num7;
						num2 = magnitude;
					}
				}
			}
		}
		return result;
		int Blocking(Vector3 at)
		{
			return Enumerable.Count(obstacles, (Vector3 o) =>
			{
				Vector3 lhs = o - at;
				float f = Vector3.Dot(lhs, right);
				float num8 = Vector3.Dot(lhs, forward);
				return Mathf.Abs(f) < 2.9f && num8 > -1.3f && num8 < 3.1f;
			});
		}
		static bool Has(string prefab, string word)
		{
			return prefab.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;
		}
	}

	internal static BlueprintLibrary.Blueprint WithGreenery(CampBlueprintConfig.Building building, BlueprintLibrary.Blueprint blueprint)
	{
		List<BlueprintLibrary.Piece> list = new List<BlueprintLibrary.Piece>();
		float a = blueprint.Size.x * 0.5f;
		float a2 = blueprint.Size.z * 0.5f;
		Vector3 zero = Vector3.zero;
		int num = 0;
		foreach (BlueprintLibrary.Piece piece in blueprint.Pieces)
		{
			if (piece.Prefab.IndexOf("wall", StringComparison.OrdinalIgnoreCase) < 0 || piece.Prefab.IndexOf("stone", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				continue;
			}
			Vector3 v = piece.Position - blueprint.Origin;
			if (v.y < -0.5f || v.y > 2.5f)
			{
				continue;
			}
			Vector3 vector = Flat(v);
			if (!(Mathf.Max(Mathf.Abs(vector.x) / Mathf.Max(a, 0.1f), Mathf.Abs(vector.z) / Mathf.Max(a2, 0.1f)) < 0.75f) && num++ % 2 != 1)
			{
				Vector3 vector2 = piece.Rotation * Vector3.forward;
				if (Vector3.Dot(vector2, vector - zero) < 0f)
				{
					vector2 = -vector2;
				}
				Quaternion rotation = Quaternion.LookRotation(vector2);
				list.Add(new BlueprintLibrary.Piece("vines", rotation, piece.Position + vector2 * 0.12f, Vector3.one));
			}
		}
		return BlueprintLibrary.WithPieces(blueprint, "@greenery", list);
	}

	internal static BlueprintLibrary.Blueprint WithFence(CampBlueprintConfig.Building building, BlueprintLibrary.Blueprint blueprint, string prefab)
	{
		List<(string Prefab, float Height)> parts = (from p in prefab.Split('+').Select((string s) =>
			{
				string[] array = s.Split('@');
				float item = ((array.Length > 1 && float.TryParse(array[1].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var result)) ? result : 0f);
				return (Prefab: array[0].Trim(), Height: item);
			})
			where p.Prefab.Length > 0
			select p).ToList();
		Entrance entrance = FindEntrance(building, blueprint);
		float num = blueprint.Size.x * 0.5f + 3f;
		float num2 = blueprint.Size.z * 0.5f + 3f;
		Vector3? gap = null;
		if (entrance != null)
		{
			float a = ((Mathf.Abs(entrance.Outward.x) > 0.01f) ? ((Mathf.Sign(entrance.Outward.x) * num - entrance.Position.x) / entrance.Outward.x) : float.MaxValue);
			float b = ((Mathf.Abs(entrance.Outward.z) > 0.01f) ? ((Mathf.Sign(entrance.Outward.z) * num2 - entrance.Position.z) / entrance.Outward.z) : float.MaxValue);
			gap = Flat(entrance.Position) + entrance.Outward * Mathf.Min(a, b);
		}
		List<BlueprintLibrary.Piece> pieces = new List<BlueprintLibrary.Piece>();
		Side(new Vector3(0f - num, 0f, 0f - num2), new Vector3(num, 0f, 0f - num2), 0f);
		Side(new Vector3(0f - num, 0f, num2), new Vector3(num, 0f, num2), 0f);
		Side(new Vector3(0f - num, 0f, 0f - num2), new Vector3(0f - num, 0f, num2), 90f);
		Side(new Vector3(num, 0f, 0f - num2), new Vector3(num, 0f, num2), 90f);
		return BlueprintLibrary.WithPieces(blueprint, "@fence-" + prefab, pieces);
		void Side(Vector3 from, Vector3 to, float yaw)
		{
			int num3 = Mathf.Max(1, Mathf.RoundToInt((to - from).magnitude / 2f));
			for (int i = 0; i < num3; i++)
			{
				Vector3 vector = Vector3.Lerp(from, to, ((float)i + 0.5f) / (float)num3);
				if (!gap.HasValue || !((vector - gap.Value).magnitude < 2.5f))
				{
					foreach (var item2 in parts)
					{
						pieces.Add(new BlueprintLibrary.Piece(item2.Prefab, Quaternion.Euler(0f, yaw, 0f), new Vector3(vector.x, item2.Height, vector.z) + blueprint.Origin, Vector3.one));
					}
				}
			}
		}
	}

	internal static Result Solve(CampBlueprintConfig.Building building, BlueprintLibrary.Blueprint blueprint, float rotationY, CampBlueprintConfig.TraderSpot? trader, CampBlueprintConfig.BoardSpot? board)
	{
		Quaternion quaternion = Quaternion.Euler(0f, rotationY, 0f);
		Entrance entrance = FindEntrance(building, blueprint);
		Vector3 vector = new Vector3(building.Offset.x, 0f, building.Offset.y);
		Vector3? vector2 = null;
		float num = 0f;
		string text = trader?.Mode;
		bool flag = ((text == "file" || text == "seat") ? true : false);
		string text2 = (flag ? trader.Base : (trader?.Mode ?? string.Empty));
		flag = entrance != null;
		if (flag)
		{
			bool flag2 = ((text2 == "inside" || text2 == "front") ? true : false);
			flag = flag2;
		}
		if (flag)
		{
			Vector3 normalized = Vector3.Cross(Vector3.up, entrance.Outward).normalized;
			vector2 = ((text2 == "inside") ? (InsideSpot(blueprint, entrance, Mathf.Max(5f, building.Step), CampBlueprintConfig.SkipFor(building.TraderId)) + normalized * building.Side) : (Flat(entrance.Position) + entrance.Outward * building.Step + normalized * building.Side));
			if (text2 == "inside")
			{
				vector2 = vector2.Value + Vector3.up * building.FloorHint;
			}
			num = Yaw(entrance.Outward);
		}
		Vector3? vector3 = vector2;
		if (trader?.Mode == "file")
		{
			vector2 = new Vector3(trader.Offset.x, trader.Height ?? blueprint.Origin.y, trader.Offset.y) - blueprint.Origin;
			num = trader.RotationY;
		}
		else if (trader?.Mode == "seat")
		{
			BlueprintLibrary.Piece piece = (from p in blueprint.Pieces
				where string.Equals(p.Prefab, trader.Prefab, StringComparison.OrdinalIgnoreCase)
				orderby (!(trader.Offset == Vector2.zero)) ? (new Vector2(p.Position.x, p.Position.z) - trader.Offset).sqrMagnitude : 0f
				select p).FirstOrDefault();
			if (piece != null)
			{
				vector2 = piece.Position - blueprint.Origin;
				num = piece.Rotation.eulerAngles.y;
			}
		}
		Vector3? vector4 = vector3;
		if (!vector4.HasValue)
		{
			vector3 = vector2;
		}
		if (building.AutoPosition && vector3.HasValue)
		{
			vector = -(quaternion * Flat(vector3.Value));
		}
		Vector3? vector5 = null;
		float traderRotationY = trader?.RotationY ?? 0f;
		if (vector2.HasValue)
		{
			vector5 = vector + quaternion * vector2.Value;
			traderRotationY = rotationY + num;
		}
		else if (trader != null && trader.Mode == "fixed")
		{
			vector5 = new Vector3(trader.Offset.x, 0f, trader.Offset.y);
		}
		Vector3? boardPosition = null;
		float boardRotationY = board?.RotationY ?? 0f;
		Vector3? caravanPosition = null;
		float caravanRotationY = 0f;
		if (board != null && board.Mode == "door" && entrance != null)
		{
			Vector3 vector6 = Vector3.Cross(Vector3.up, entrance.Outward).normalized * ((building.Side > 0f) ? (-1f) : 1f);
			float num2 = building.BoardOffset?.x ?? ((trader?.Mode == "front") ? (building.Step + 3f) : 7.5f);
			float num3 = building.BoardOffset?.y ?? 5f;
			Vector3 vector7 = ClearBoardSpot(blueprint, building, Flat(entrance.Position) + entrance.Outward * num2 + vector6 * num3, entrance.Outward);
			boardPosition = vector + quaternion * vector7;
			boardRotationY = rotationY + Yaw(entrance.Outward);
			Vector3 vector8 = ClearBoardSpot(blueprint, building, Flat(entrance.Position) + entrance.Outward * (num2 + 1f) - vector6 * (num3 + 1.5f), entrance.Outward);
			caravanPosition = vector + quaternion * vector8;
			caravanRotationY = rotationY + Yaw(vector6);
		}
		else if (board != null && board.Mode == "near")
		{
			Vector3 traderInBuilding = Quaternion.Inverse(quaternion) * ((vector5 ?? Vector3.zero) - vector);
			BlueprintLibrary.Piece piece2 = (from p in blueprint.Pieces
				where IsDoor(p.Prefab)
				orderby (Flat(p.Position - blueprint.Origin) - Flat(traderInBuilding)).sqrMagnitude
				select p).FirstOrDefault();
			if (piece2 != null)
			{
				Vector3 vector9 = Flat(piece2.Position - blueprint.Origin);
				Vector3 vector10 = Facing(piece2, Flat(traderInBuilding) - vector9);
				Vector3 normalized2 = Vector3.Cross(Vector3.up, vector10).normalized;
				boardPosition = vector + quaternion * ClearBoardSpot(blueprint, building, vector9 + vector10 * 3.5f + normalized2 * 2.5f, vector10);
				boardRotationY = rotationY + Yaw(vector10);
				caravanPosition = vector + quaternion * ClearBoardSpot(blueprint, building, vector9 + vector10 * 4.5f - normalized2 * 4f, vector10);
				caravanRotationY = rotationY + Yaw(normalized2);
			}
		}
		else if (board != null && board.Mode == "fixed")
		{
			boardPosition = new Vector3(board.Offset.x, 0f, board.Offset.y);
		}
		else if (board != null && board.Mode == "file")
		{
			boardPosition = vector + quaternion * (new Vector3(board.Offset.x, board.Height ?? blueprint.Origin.y, board.Offset.y) - blueprint.Origin);
			boardRotationY = rotationY + board.RotationY;
		}
		return new Result(vector, rotationY, vector5, traderRotationY, boardPosition, boardRotationY, caravanPosition, caravanRotationY);
	}

	internal static float FaceWater(CampBlueprintConfig.Building building, BlueprintLibrary.Blueprint blueprint, Transform camp)
	{
		Entrance entrance = FindEntrance(building, blueprint);
		if (entrance == null || ZoneSystem.instance == null)
		{
			return 0f;
		}
		float waterLevel = ZoneSystem.instance.m_waterLevel;
		float num = float.MaxValue;
		float num2 = 0f;
		for (int i = 0; i < 24; i++)
		{
			float num3 = (float)i * 15f;
			Vector3 vector = Quaternion.Euler(0f, num3, 0f) * Vector3.forward;
			float num4 = 0f;
			float[] array = new float[4] { 10f, 16f, 22f, 30f };
			foreach (float num5 in array)
			{
				float num6 = CoastalCampPlacement.Height(camp.position + vector * num5);
				num4 += ((num6 < waterLevel) ? ((num6 - waterLevel) * 2f - 5f) : (num6 - waterLevel));
			}
			if (num4 < num)
			{
				num = num4;
				num2 = num3;
			}
		}
		return num2 - camp.eulerAngles.y - Yaw(entrance.Outward);
	}

	internal static Plan? PlanFor(string traderId, Func<CampBlueprintConfig.Building, BlueprintLibrary.Blueprint, float>? waterRotation = null)
	{
		List<CampBlueprintConfig.Building> list = CampBlueprintConfig.For(traderId).ToList();
		CampBlueprintConfig.TraderSpot traderSpot = CampBlueprintConfig.TraderFor(traderId);
		CampBlueprintConfig.BoardSpot boardSpot = CampBlueprintConfig.BoardFor(traderId);
		CampBlueprintConfig.BoardSpot boardSpot2 = CampBlueprintConfig.CaravanFor(traderId);
		CampBlueprintConfig.BoardSpot boardSpot3 = CampBlueprintConfig.WagonFor(traderId);
		CampBlueprintConfig.BoardSpot boardSpot4 = CampBlueprintConfig.DummyFor(traderId);
		if (list.Count == 0 && traderSpot == null && boardSpot == null && boardSpot2 == null && boardSpot3 == null && boardSpot4 == null)
		{
			return null;
		}
		List<Placement> list2 = new List<Placement>();
		Vector3? vector = null;
		Vector3? boardPosition = null;
		float traderRotationY = traderSpot?.RotationY ?? 0f;
		float num = boardSpot?.RotationY ?? 0f;
		Vector3? caravanPosition = null;
		float caravanRotationY = 0f;
		bool dependsOnWater = false;
		foreach (CampBlueprintConfig.Building item in list)
		{
			BlueprintLibrary.Blueprint blueprint = item.Load(out string error);
			if (blueprint == null)
			{
				Plugin.Log.LogWarning("Camp " + traderId + ": " + error);
				continue;
			}
			float rotationY = item.RotationY;
			if (item.FaceWater)
			{
				dependsOnWater = true;
				rotationY = waterRotation?.Invoke(item, blueprint) ?? 0f;
			}
			Result result = Solve(item, blueprint, rotationY, (!vector.HasValue) ? traderSpot : null, (!boardPosition.HasValue) ? boardSpot : null);
			list2.Add(new Placement(item, blueprint, result.BuildingPosition, rotationY));
			if (!vector.HasValue && result.TraderPosition.HasValue)
			{
				vector = result.TraderPosition;
				traderRotationY = result.TraderRotationY;
			}
			if (!boardPosition.HasValue && result.BoardPosition.HasValue)
			{
				boardPosition = result.BoardPosition;
				num = result.BoardRotationY;
			}
			if (!caravanPosition.HasValue && result.CaravanPosition.HasValue)
			{
				caravanPosition = result.CaravanPosition;
				caravanRotationY = result.CaravanRotationY;
			}
		}
		if (!vector.HasValue && traderSpot?.Mode == "fixed")
		{
			vector = new Vector3(traderSpot.Offset.x, 0f, traderSpot.Offset.y);
		}
		if (!boardPosition.HasValue && boardSpot?.Mode == "fixed")
		{
			boardPosition = new Vector3(boardSpot.Offset.x, 0f, boardSpot.Offset.y);
		}
		Vector3 spot = vector ?? Vector3.zero;
		bool indoor = traderSpot?.Mode == "inside" || (traderSpot?.Mode != "front" && list2.Any((Placement p) => p.Contains(spot)));
		if (traderSpot?.Mode == "fixed" && traderSpot.Height.HasValue)
		{
			spot.y = traderSpot.Height.Value;
		}
		bool findFloor = traderSpot != null && !traderSpot.Height.HasValue;
		if (boardSpot2?.Mode == "file" && list2.Count > 0)
		{
			Placement placement = list2[0];
			caravanPosition = placement.Position + Quaternion.Euler(0f, placement.RotationY, 0f) * (new Vector3(boardSpot2.Offset.x, boardSpot2.Height ?? placement.Blueprint.Origin.y, boardSpot2.Offset.y) - placement.Blueprint.Origin);
			caravanRotationY = placement.RotationY + boardSpot2.RotationY;
		}
		else if (boardSpot2?.Mode == "local")
		{
			caravanPosition = new Vector3(boardSpot2.Offset.x, 0f, boardSpot2.Offset.y);
			caravanRotationY = boardSpot2.RotationY;
		}
		if (!caravanPosition.HasValue && boardPosition.HasValue)
		{
			caravanPosition = boardPosition.Value + Quaternion.Euler(0f, num, 0f) * new Vector3(-5.5f, 0f, 0.5f);
			caravanRotationY = num + 90f;
		}
		Vector3? wagonPosition = null;
		float wagonRotationY = 0f;
		if (boardSpot3?.Mode == "file" && list2.Count > 0)
		{
			Placement placement2 = list2[0];
			wagonPosition = placement2.Position + Quaternion.Euler(0f, placement2.RotationY, 0f) * (new Vector3(boardSpot3.Offset.x, boardSpot3.Height ?? placement2.Blueprint.Origin.y, boardSpot3.Offset.y) - placement2.Blueprint.Origin);
			wagonRotationY = placement2.RotationY + boardSpot3.RotationY;
		}
		else if (boardSpot3?.Mode == "local")
		{
			wagonPosition = new Vector3(boardSpot3.Offset.x, 0f, boardSpot3.Offset.y);
			wagonRotationY = boardSpot3.RotationY;
		}
		Vector3? dummyPosition = null;
		float dummyRotationY = 0f;
		if (boardSpot4?.Mode == "file" && list2.Count > 0)
		{
			Placement placement3 = list2[0];
			dummyPosition = placement3.Position + Quaternion.Euler(0f, placement3.RotationY, 0f) * (new Vector3(boardSpot4.Offset.x, boardSpot4.Height ?? placement3.Blueprint.Origin.y, boardSpot4.Offset.y) - placement3.Blueprint.Origin);
			dummyRotationY = placement3.RotationY + boardSpot4.RotationY;
		}
		else if (boardSpot4?.Mode == "local")
		{
			dummyPosition = new Vector3(boardSpot4.Offset.x, 0f, boardSpot4.Offset.y);
			dummyRotationY = boardSpot4.RotationY;
		}
		else if (boardPosition.HasValue)
		{
			dummyPosition = boardPosition.Value + Quaternion.Euler(0f, num, 0f) * new Vector3(5.5f, 0f, 0.5f);
			dummyRotationY = num;
		}
		return new Plan(list2, spot, traderRotationY, findFloor, indoor, boardPosition, num, dependsOnWater, (traderSpot?.Mode == "seat") ? traderSpot.Prefab : null, caravanPosition, caravanRotationY, boardSpot?.Mode == "file", (traderSpot?.Mode == "seat") ? traderSpot.Pull : 0f, wagonPosition, wagonRotationY, dummyPosition, dummyRotationY);
	}

	private static Vector3 Flat(Vector3 v)
	{
		return new Vector3(v.x, 0f, v.z);
	}

	private static float Yaw(Vector3 dir)
	{
		return Mathf.Atan2(dir.x, dir.z) * 57.29578f;
	}
}
