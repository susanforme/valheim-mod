using System;
using System.Collections.Generic;
using System.Diagnostics;
using AllInOne.Terrain.Caves.Digging;
using AllInOne.Terrain.Caves.Util;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Voxels;

internal static partial class VoxelWorld
{
	private static int NewOpId()
	{
		return Guid.NewGuid().GetHashCode();
	}

	public static IDisposable ConsoleOps()
	{
		return new OriginScope(1);
	}

	private static byte ShapeOf(bool square)
	{
		if (!square)
		{
			return 0;
		}
		return 1;
	}

	private static byte ShapeOf(CaveSettings.DigShape shape)
	{
		return ShapeOf(shape == CaveSettings.DigShape.Cube);
	}

	private static CarveOp NewOp(VoxelOpType type, byte shape, Vector3 point, float radius)
	{
		return new CarveOp
		{
			Id = NewOpId(),
			Type = (byte)type,
			Shape = shape,
			Point = point,
			Radius = radius,
			FloorHeight = float.NegativeInfinity
		};
	}

	public static CarveOp BuildCarveOp(Vector3 point, DigProfile profile, Vector3? digDirection, float toolDepthCap)
	{
		float radius = Mathf.Clamp(profile.Radius, 0.25f, 8f);
		float floorHeight = float.NegativeInfinity;
		float num = ((_origin == 1) ? toolDepthCap : Mathf.Min(toolDepthCap, CaveSettings.CaveDepth.Value));
		if (!float.IsPositiveInfinity(num) && Heightmap.GetHeight(point, out var height))
		{
			floorHeight = height - Mathf.Max(1f, num);
		}
		bool gradual = digDirection.HasValue && profile.Mode == CaveSettings.DigStyle.Gradual;
		CarveOp result = NewOp(gradual ? VoxelOpType.Scoop : VoxelOpType.Carve, ShapeOf(profile.Shape), point, radius);
		result.FloorHeight = floorHeight;
		if (!gradual) return result;
		result.Direction = digDirection.Value.normalized;
		result.Depth = Mathf.Clamp(CaveSettings.DigDepthPerHit.Value, 0.25f, 2f);
		return result;
	}

	public static bool CarveAt(Vector3 point, float radius)
	{
		return CarveAt(point, new DigProfile(radius, CaveSettings.CarveShape.Value, CaveSettings.DigMode.Value), null);
	}

	public static bool CarveAt(Vector3 point, DigProfile profile, Vector3? digDirection, bool quiet = false, float toolDepthCap = float.PositiveInfinity)
	{
		CarveOp carveOp = BuildCarveOp(point, profile, digDirection, toolDepthCap);
		bool flag = !quiet && !float.IsNegativeInfinity(carveOp.FloorHeight) && point.y - carveOp.Radius < carveOp.FloorHeight + 0.5f;
		LastSwingPrunedVolume = 0f;
		CarveOp operation = carveOp;
		string? noEffectMessage;
		if (quiet)
		{
			noEffectMessage = null;
		}
		else
		{
			noEffectMessage = (flag ? "$hearthbelow_pickaxe_depth_limit" : "$hearthbelow_nothing_to_dig");
		}
		bool flag2 = ApplyPlayerOp(operation, noEffectMessage);
		if (flag2 && (replay || ZNet.instance.IsServer()))
		{
			LastSwingPrunedVolume = PruneAround(carveOp, playerChecks: true);
		}
		return flag2;
	}

	private static int PruneAround(CarveOp source, bool playerChecks)
	{
		if (!CaveSettings.DropUnsupportedTerrain.IsOn())
		{
			return 0;
		}
		float num = Mathf.Min(source.Reach + 8f, 12f);
		PruneBoxes.Clear();
		int samples = 0;
		TemporaryHeightmaps.Clear();
		Heightmap.FindHeightmap(source.Point, num + 3f, TemporaryHeightmaps);
		foreach (Heightmap temporaryHeightmap in TemporaryHeightmaps)
		{
			GetZone(temporaryHeightmap)?.CollectFloatingIslands(source.Point, num, PruneBoxes, ref samples);
		}
		if (PruneBoxes.Count == 0)
		{
			return 0;
		}
		foreach (Bounds pruneBox in PruneBoxes)
		{
			CarveOp operation = NewOp(VoxelOpType.Carve, 2, pruneBox.center, Mathf.Max(pruneBox.extents.x, Mathf.Max(pruneBox.extents.y, pruneBox.extents.z)));
			operation.Direction = pruneBox.extents;
			ApplyPlayerOp(operation, null, playerChecks);
		}
		AllInOnePlugin.Log.Debug?.Write(string.Format("Prune at {0} dropped {1} sample(s) of unsupported rock as {2} carve(s).", source.Point, samples, PruneBoxes.Count));
		return samples;
	}

	public static bool FillAt(Vector3 point, float radius)
	{
		return ApplyPlayerOp(NewOp(VoxelOpType.Fill, ShapeOf(CaveSettings.CarveShape.Value), point, Mathf.Clamp(radius, 0.25f, 8f)), null);
	}

	internal static float RaiseRadius(float radius) => Mathf.Clamp(radius, .5f, 6f);

	public static bool RaiseAt(Vector3 point, float radius, float delta, float power, bool square = false)
	{
		if (delta == 0f)
		{
			return FlattenAt(point, radius, square);
		}
		CarveOp operation = NewOp(VoxelOpType.Raise, ShapeOf(square), point, RaiseRadius(radius));
		operation.Depth = ClampRaiseDelta(delta);
		operation.FloorHeight = operation.GradeFloor(VoxelZone.VerticalSpacing);
		operation.Power = Mathf.Clamp(power, 0f, 8f);
		return ApplyPlayerOp(operation, null);
	}

	private static float ClampRaiseDelta(float delta)
	{
		return Mathf.Sign(delta) * Mathf.Clamp(Mathf.Abs(delta), 0.1f, 8f);
	}

	public static bool FlattenAt(Vector3 point, float radius, bool square = false)
	{
		return ApplyPlayerOp(NewOp(VoxelOpType.Flatten, ShapeOf(square), point, Mathf.Clamp(radius, 0.5f, 6f)), null);
	}

	public static bool SmoothAt(Vector3 point, float radius, float power = 3f)
	{
		CarveOp operation = NewOp(VoxelOpType.Smooth, ShapeOf(square: false), point, Mathf.Clamp(radius, 0.5f, 6f));
		operation.Power = Mathf.Clamp(power, 0f, 8f);
		return ApplyPlayerOp(operation, null);
	}

	public static void Prewarm(Vector3 point, float radius)
	{
		if (!PrivateArea.CheckAccess(point, radius, flash: false) || Location.IsInsideNoBuildLocation(point))
		{
			return;
		}
		float num = Mathf.Max(Mathf.Clamp(radius, 0.25f, 8f), 2f);
		TemporaryHeightmaps.Clear();
		Heightmap.FindHeightmap(point, num + 2f, TemporaryHeightmaps);
		foreach (Heightmap temporaryHeightmap in TemporaryHeightmaps)
		{
			Vector3 position = temporaryHeightmap.transform.position;
			float num2 = (float)temporaryHeightmap.m_width * temporaryHeightmap.m_scale * 0.5f;
			if (position.x + num2 <= point.x || position.z + num2 <= point.z || temporaryHeightmap.IsPointInside(point, num + 1f))
			{
				EnsureZone(temporaryHeightmap)?.Rush();
			}
		}
	}

	public static void RushAll()
	{
		foreach (VoxelZone value in Zones.Values)
		{
			value.Rush();
		}
	}

	private static float WriteExtent(CarveOp operation)
	{
		return operation.Reach + 3f;
	}

	private static bool ApplyPlayerOp(CarveOp operation, string? noEffectMessage, bool playerChecks = true)
	{
		if (!Settings.Ready || !ZNet.instance) return false;
		if (playerChecks && !replay && !ZNet.instance.IsServer())
		{
			byte origin = _origin;
			// Digs require PermitSwing. A client can only request grading with
			// a building tool, matching the server's Intent.Grade validation.
			if (origin != 1 && (!operation.IsPlane || !Player.m_localPlayer ||
				!Player.m_localPlayer.GetRightItem()?.m_shared?.m_buildPieces)) return false;
			return Submit(origin == 1 ? Intent.Console : Intent.Grade, operation, () =>
			{
				using var scope = new OriginScope(origin);
				if (ApplyPlayerOp(operation, noEffectMessage) && operation.IsCarve)
					PruneAround(operation, playerChecks: true);
			});
		}
		if (playerChecks && !PrivateArea.CheckAccess(operation.Point, operation.Radius))
		{
			return false;
		}
		if (playerChecks && Location.IsInsideNoBuildLocation(operation.Point))
		{
			return false;
		}
		TemporaryHeightmaps.Clear();
		Heightmap.FindHeightmap(operation.Point, WriteExtent(operation), TemporaryHeightmaps);
		if (TemporaryHeightmaps.Count == 0)
		{
			return false;
		}
		bool flag = false;
		foreach (Heightmap temporaryHeightmap in TemporaryHeightmaps)
		{
			if (!operation.IsCube && !operation.IsBox && !operation.IsPlane && GetZone(temporaryHeightmap) == null && !temporaryHeightmap.IsPointInside(operation.Point, VoxelZone.OpExtentXZ(operation) + 1f))
			{
				continue;
			}
			VoxelZone voxelZone = EnsureZone(temporaryHeightmap);
			voxelZone?.Rush();
			if (voxelZone != null && !voxelZone.WouldChange(operation))
			{
				continue;
			}
			TerrainComp terrainComp = TerrainCompDedup.Acquire(temporaryHeightmap);
			if (terrainComp == null)
			{
				continue;
			}
			ZNetView nview = terrainComp.m_nview;
			if (nview == null || !nview.IsValid())
			{
				continue;
			}
			if (!nview.IsOwner() && !nview.GetZDO().HasOwner())
			{
				nview.ClaimOwnership();
			}
			if (nview.IsOwner())
			{
				if (AppendAndSave(terrainComp, operation, out byte[] savedPayload))
				{
					flag = true;
					if (ApplyLocal(temporaryHeightmap, operation))
					{
						MarkSynced(terrainComp, savedPayload);
					}
				}
				continue;
			}
			ZoneOps zoneOps = Cache(terrainComp);
			if (!zoneOps.Unreadable && zoneOps.Operations.Count < CaveSettings.MaxOpsPerZone.Value)
			{
				flag |= Route(nview, operation);
			}
		}
		if (flag)
		{
			_lastEffectTime = Time.time;
		}
		else if (noEffectMessage != null)
		{
			float num = Time.time - _lastEffectTime;
			if (num > 2.5f)
			{
				Player.m_localPlayer?.Message(MessageHud.MessageType.Center, noEffectMessage);
			}
			else
			{
				AllInOnePlugin.Log.Debug?.Write(string.Format("Carve at {0} changed nothing {1:F0} ms after one that did - extra op from the same swing?", operation.Point, num * 1000f));
			}
		}
		return flag;
	}

	private static bool ApplyLocal(Heightmap heightmap, CarveOp operation)
	{
		VoxelZone voxelZone = EnsureZone(heightmap);
		if (voxelZone == null)
		{
			return false;
		}
		if (!voxelZone.ApplyOp(operation))
		{
			return true;
		}
		EnsureRimZones(heightmap, voxelZone, rush: true);
		voxelZone.SwapNow();
		voxelZone.MeshOpNow(operation);
		DirtyNeighborsForOp(heightmap, operation);
		MeshNeighborsForOpNow(heightmap, operation);
		OnOpApplied(operation);
		return true;
	}

	private static void OnOpApplied(CarveOp operation)
	{
		ClutterSystem.instance?.ResetGrass(operation.Point, operation.Radius + 2f);
		bool flag = operation.Type == 5 && operation.Depth < 0f;
		if ((operation.IsCarve | flag) || operation.Type == 6)
		{
			MineRockSupport.ShakeLoose(operation.Point, operation.Reach);
		}
		else
		{
			Rescue.EjectBuried(operation.Point, operation.Radius + 1f);
		}
	}
}
