using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Voxels;

internal static class DistantLod
{
	private const float DitherStart = 0.7f;

	private const float HideMargin = 16f;

	private const float RestripStep = 8f;

	private static readonly List<Heightmap> LodMaps = new();

	private static readonly HashSet<Heightmap> Pending = new();

	private static readonly Dictionary<Heightmap, List<int>> PristineTriangles = new();

	private static int _lastTickFrame = -1;

	private static readonly List<Vector3> StripVertices = new();

	private static readonly List<int> KeptTriangles = new();

	private static readonly HashSet<Vector2Int> ActiveZones = new();

	private static readonly HashSet<Vector2Int> Stripped = new();

	private static readonly HashSet<Vector2Int> Scratch = new();

	private static float _lastZoneSize;

	private static Vector3 _lastStripEye;

	private static bool _visible = true;

	public static void Register(Heightmap distantHeightmap)
	{
		if (!LodMaps.Contains(distantHeightmap))
		{
			LodMaps.Add(distantHeightmap);
		}
	}

	public static void OnRenderMeshRebuilt(Heightmap distantHeightmap)
	{
		Register(distantHeightmap);
		Mesh renderMesh = distantHeightmap.m_renderMesh;
		if (!(renderMesh == null))
		{
			if (!PristineTriangles.TryGetValue(distantHeightmap, out List<int> value))
			{
				value = (PristineTriangles[distantHeightmap] = new List<int>());
			}
			renderMesh.GetTriangles(value, 0);
			if (distantHeightmap.m_meshRenderer != null)
			{
				distantHeightmap.m_meshRenderer.enabled = _visible;
			}
			StripUnderActiveZones(distantHeightmap, renderMesh);
		}
	}

	public static void Unregister(Heightmap distantHeightmap)
	{
		LodMaps.Remove(distantHeightmap);
		Pending.Remove(distantHeightmap);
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
					Pending.Add(heightmap);
				}
			}
		}
	}

	public static void Tick()
	{
		if (_lastTickFrame != Time.frameCount)
		{
			_lastTickFrame = Time.frameCount;
			RefreshEligibility();
			FlushPending();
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
		bool flag = Utils.DistanceXZ(vector, _lastStripEye) > 8f;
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

	private static void FlushPending()
	{
		if (Pending.Count == 0)
		{
			return;
		}
		foreach (Heightmap item in Pending)
		{
			if (item != null)
			{
				StripUnderActiveZones(item, item.m_renderMesh);
			}
		}
		Pending.Clear();
	}

	public static bool StripUnderActiveZones(Heightmap distantHeightmap, Mesh? mesh)
	{
		if (distantHeightmap == null || mesh == null)
		{
			return false;
		}
		if (!PristineTriangles.TryGetValue(distantHeightmap, out List<int> value))
		{
			value = (PristineTriangles[distantHeightmap] = new List<int>());
			mesh.GetTriangles(value, 0);
		}
		if (value.Count == 0)
		{
			return false;
		}
		float num = CollectStrippable(ActiveZones);
		if (ActiveZones.Count == 0 || num <= 0f)
		{
			if (mesh.GetIndexCount(0) == (uint)value.Count)
			{
				return false;
			}
			mesh.SetTriangles(value, 0);
			return true;
		}
		StripVertices.Clear();
		mesh.GetVertices(StripVertices);
		Transform transform = distantHeightmap.transform;
		Vector3 vector = Eye(Player.m_localPlayer);
		float num2 = StripReach();
		float num3 = num2 * num2;
		KeptTriangles.Clear();
		for (int i = 0; i + 2 < value.Count; i += 3)
		{
			Vector3 position = (StripVertices[value[i]] + StripVertices[value[i + 1]] + StripVertices[value[i + 2]]) / 3f;
			Vector3 vector2 = transform.TransformPoint(position);
			float num4 = vector2.x - vector.x;
			float num5 = vector2.z - vector.z;
			if (!(num4 * num4 + num5 * num5 < num3) || !ActiveZones.Contains(ZoneKey(vector2.x, vector2.z, num)))
			{
				KeptTriangles.Add(value[i]);
				KeptTriangles.Add(value[i + 1]);
				KeptTriangles.Add(value[i + 2]);
			}
		}
		if (KeptTriangles.Count == value.Count && mesh.GetIndexCount(0) == (uint)value.Count)
		{
			return false;
		}
		mesh.SetTriangles(KeptTriangles, 0);
		return true;
	}

	private static float StripReach()
	{
		return Mathf.Max(0f, VoxelZone.LodHideDistance() * 0.7f - 16f);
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
		ActiveZones.Clear(); Stripped.Clear(); Scratch.Clear();
		_lastTickFrame = -1;
		_lastZoneSize = 0;
		_lastStripEye = default;
		_visible = true;
	}
}
