using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Voxels;

internal static class DistantLod
{
	private const float DitherStart = 0.7f;

	private const float HideMargin = 16f;

	private const float RestripStep = 8f;

	private static readonly List<Heightmap> LodMaps = new();

	private static readonly TerrainVisualQueue<Heightmap> Pending = new(Refresh);

	private static readonly Dictionary<Heightmap, List<int>> PristineTriangles = new();

	private static int _lastTickFrame = -1;

	private static readonly List<Vector3> StripVertices = new();

	private static readonly List<int> KeptTriangles = new();

	private static readonly HashSet<Vector2Int> Stripped = new();

	private static readonly HashSet<Vector2Int> Scratch = new();

	private static float _lastZoneSize;

	private static Vector3 _lastStripEye;

	private static bool _visible = true;

	public static void Register(Heightmap distantHeightmap)
	{
		if (!Settings.Dedicated && !LodMaps.Contains(distantHeightmap))
		{
			LodMaps.Add(distantHeightmap);
		}
	}

	public static void OnRenderMeshRebuilt(Heightmap distantHeightmap)
	{
		if (Settings.Dedicated) return;
		Register(distantHeightmap);
		// Heightmap.RebuildRenderMesh replaces all indices from the collision
		// mesh. Capture that fresh baseline lazily, only if a cave overlaps.
		if (PristineTriangles.TryGetValue(distantHeightmap, out var previous)) previous.Clear();
		if (distantHeightmap.m_meshRenderer) distantHeightmap.m_meshRenderer.enabled = _visible;
		if (VoxelWorld.Zones.Count > 0) Pending.Schedule(distantHeightmap);
		else PristineTriangles.Remove(distantHeightmap);
	}

	public static void Unregister(Heightmap distantHeightmap)
	{
		LodMaps.Remove(distantHeightmap);
		Pending.Cancel(distantHeightmap);
		PristineTriangles.Remove(distantHeightmap);
	}

	public static void SetVisible(bool visible)
	{
		_visible = visible;
		for (int num = LodMaps.Count - 1; num >= 0; num--)
		{
			Heightmap heightmap = LodMaps[num];
			if (heightmap == null)
			{
				LodMaps.RemoveAt(num);
			}
			else if (heightmap.m_meshRenderer != null)
			{
				heightmap.m_meshRenderer.enabled = visible;
			}
		}
	}

	public static void RefreshAt(Heightmap zoneHeightmap)
	{
		if (!(zoneHeightmap == null))
		{
			QueueOverlapping(zoneHeightmap.transform.position, (float)zoneHeightmap.m_width * zoneHeightmap.m_scale * 0.5f);
		}
	}

	private static void QueueOverlapping(Vector3 centre, float half)
	{
		for (int num = LodMaps.Count - 1; num >= 0; num--)
		{
			Heightmap heightmap = LodMaps[num];
			if (heightmap == null)
			{
				LodMaps.RemoveAt(num);
			}
			else
			{
				float num2 = (float)heightmap.m_width * heightmap.m_scale * 0.5f;
				Vector3 position = heightmap.transform.position;
				if (!(Mathf.Abs(centre.x - position.x) > num2 + half) && !(Mathf.Abs(centre.z - position.z) > num2 + half))
				{
					Pending.Schedule(heightmap);
				}
			}
		}
	}

	public static void Tick()
	{
		if (_lastTickFrame != Time.frameCount)
		{
			_lastTickFrame = Time.frameCount;
			if (LodMaps.Count == 0) return;
			RefreshEligibility();
			Pending.Drain(_lastTickFrame, CanRefresh);
		}
	}

	private static void RefreshEligibility()
	{
		if (Player.m_localPlayer == null)
		{
			foreach (Vector2Int item in Stripped)
			{
				QueueOverlapping(new Vector3((float)item.x * _lastZoneSize, 0f, (float)item.y * _lastZoneSize), _lastZoneSize * 0.5f);
			}
			Stripped.Clear();
			return;
		}
		float num = CollectStrippable(Scratch);
		if (num <= 0f)
		{
			num = _lastZoneSize;
		}
		if (num <= 0f)
		{
			return;
		}
		Vector3 vector = Eye(Player.m_localPlayer);
		bool flag = Utils.DistanceXZ(vector, _lastStripEye) > RestripStep;
		if (!flag && Scratch.SetEquals(Stripped))
		{
			return;
		}
		if (flag)
		{
			_lastStripEye = vector;
		}
		foreach (Vector2Int item2 in Scratch)
		{
			if (flag || !Stripped.Contains(item2))
			{
				QueueOverlapping(new Vector3((float)item2.x * num, 0f, (float)item2.y * num), num * 0.5f);
			}
		}
		foreach (Vector2Int item3 in Stripped)
		{
			if (!Scratch.Contains(item3))
			{
				QueueOverlapping(new Vector3((float)item3.x * num, 0f, (float)item3.y * num), num * 0.5f);
			}
		}
		Stripped.Clear();
		Stripped.UnionWith(Scratch);
	}

	private static float CollectStrippable(HashSet<Vector2Int> into)
	{
		into.Clear();
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return 0f;
		}
		Vector3 vector = Eye(localPlayer);
		float num = StripReach();
		float result = 0f;
		foreach (KeyValuePair<Heightmap, VoxelZone> zone in VoxelWorld.Zones)
		{
			Heightmap key = zone.Key;
			if (key == null)
			{
				continue;
			}
			VoxelZone value = zone.Value;
			if (value == null || !value.IsActive || (!value.HasCarvedGeometry && !value.SurfaceIsModified))
			{
				continue;
			}
			float num2 = (float)key.m_width * key.m_scale;
			if (num2 <= 0f)
			{
				continue;
			}
			result = (_lastZoneSize = num2);
			Vector3 position = key.transform.position;
			float num3 = num2 * 0.5f;
			if (Mathf.Abs(vector.x - position.x) > num3 + num || Mathf.Abs(vector.z - position.z) > num3 + num)
			{
				continue;
			}
			Vector2Int item = ZoneKey(position.x, position.z, num2);
			into.Add(item);
			if (value.Operations.Count == 0)
			{
				continue;
			}
			for (int i = -1; i <= 1; i++)
			{
				for (int j = -1; j <= 1; j++)
				{
					if (ZoneSystem.instance != null && ZoneSystem.instance.IsZoneLoaded(position + new Vector3((float)j * num2, 0f, (float)i * num2)))
					{
						into.Add(new Vector2Int(item.x + j, item.y + i));
					}
				}
			}
		}
		return result;
	}

	private static bool CanRefresh() => Stripped.Count == 0 ||
		(Player.m_localPlayer && Player.m_localPlayer.IsTeleporting()) || TerrainDomain.HasDisplayTime();

	private static void Refresh(Heightmap distantHeightmap)
	{
		if (!distantHeightmap) return;
		var mesh = distantHeightmap.m_renderMesh;
		if (!mesh) return;
		// Eligibility was collected once this tick. All queued maps use the
		// same latest set, even if the player moved while they were waiting.
		float num = _lastZoneSize;
		PristineTriangles.TryGetValue(distantHeightmap, out var value);
		Vector3 center = distantHeightmap.transform.position;
		float half = distantHeightmap.m_width * distantHeightmap.m_scale * .5f;
		if (Stripped.Count == 0 || num <= 0f || !Overlaps(center, half, num))
		{
			if (value != null && value.Count != 0) mesh.SetTriangles(value, 0);
			PristineTriangles.Remove(distantHeightmap);
			return;
		}
		if (value == null) PristineTriangles[distantHeightmap] = value = new List<int>();
		if (value.Count == 0) mesh.GetTriangles(value, 0);
		if (value.Count == 0) return;
		StripVertices.Clear();
		mesh.GetVertices(StripVertices);
		Matrix4x4 toWorld = distantHeightmap.transform.localToWorldMatrix;
		Vector3 vector = Eye(Player.m_localPlayer);
		float num2 = StripReach();
		float num3 = num2 * num2;
		KeptTriangles.Clear();
		for (int i = 0; i + 2 < value.Count; i += 3)
		{
			Vector3 position = (StripVertices[value[i]] + StripVertices[value[i + 1]] + StripVertices[value[i + 2]]) / 3f;
			Vector3 vector2 = toWorld.MultiplyPoint3x4(position);
			float num4 = vector2.x - vector.x;
			float num5 = vector2.z - vector.z;
			if (!(num4 * num4 + num5 * num5 < num3) || !Stripped.Contains(ZoneKey(vector2.x, vector2.z, num)))
			{
				KeptTriangles.Add(value[i]);
				KeptTriangles.Add(value[i + 1]);
				KeptTriangles.Add(value[i + 2]);
			}
		}
		if (KeptTriangles.Count == value.Count)
		{
			if (mesh.GetIndexCount(0) != (uint)value.Count) mesh.SetTriangles(value, 0);
			PristineTriangles.Remove(distantHeightmap);
			return;
		}
		mesh.SetTriangles(KeptTriangles, 0);
	}

	private static bool Overlaps(Vector3 center, float half, float width)
	{
		float span = half + width * .5f;
		foreach (var zone in Stripped)
			if (Mathf.Abs(zone.x * width - center.x) <= span && Mathf.Abs(zone.y * width - center.z) <= span)
				return true;
		return false;
	}

	private static float StripReach()
	{
		return Mathf.Max(0f, VoxelZone.LodHideDistance() * DitherStart - HideMargin);
	}

	private static Vector3 Eye(Player player)
	{
		Camera mainCamera = Utils.GetMainCamera();
		if (!(mainCamera != null))
		{
			return player.transform.position;
		}
		return mainCamera.transform.position;
	}

	private static Vector2Int ZoneKey(float worldX, float worldZ, float zoneSize)
	{
		return new Vector2Int(Mathf.FloorToInt(worldX / zoneSize + 0.5f), Mathf.FloorToInt(worldZ / zoneSize + 0.5f));
	}

	internal static void Reset()
	{
		LodMaps.Clear(); Pending.Clear(); PristineTriangles.Clear();
		StripVertices.Clear(); KeptTriangles.Clear();
		Stripped.Clear(); Scratch.Clear();
		_lastTickFrame = -1;
		_lastZoneSize = 0;
		_lastStripEye = default;
		_visible = true;
	}
}
