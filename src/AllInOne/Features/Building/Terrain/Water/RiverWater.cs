using System.Collections.Generic;
using AllInOne.Terrain.Water;
using Jotunn;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllInOne.TerrainTools;

internal sealed class RiverWater : MonoBehaviour
{
	internal sealed class Run
	{
		public readonly List<Vector3> Points = new List<Vector3>();

		public bool Source;

		public bool Mouth;

		public bool CutEnd;

		public Vector3 EndForward;

		public int Start;

		public int End;
	}

	private const int PointsPerBox = 8;

	private const float BoxOverlap = 1.5f;

	private const float Headroom = 2f;

	private const float GridStep = 0.5f;

	private const float ShallowDepth = 0.5f;

	private const float PlacementThickness = 0.1f;

	private static readonly Dictionary<WaterVolume, RiverWater> Volumes = new Dictionary<WaterVolume, RiverWater>();

	private static readonly List<RiverWater> Loaded = new List<RiverWater>();

	private static readonly Collider[] Overlaps = new Collider[16];

	private static int volumeMask;

	private static Material waterMaterial;

	private const string RiverMaterialName = "mm_river_water";

	private static Material riverMaterial;

	private static bool riverMaterialChecked;

	private List<Vector2> groundUvs;

	private List<Color> flowColours;

	private List<Vector2> fadeUvs;

	internal const float CutFadeLength = 1.2f;

	private readonly List<Run> runs = new List<Run>();

	private readonly List<WaterVolume> volumes = new List<WaterVolume>();

	private Material ownMaterial;
	private Mesh ownMesh;

	private float halfWidth;

	private bool still;
	private long waterZone;
	private float[] supply;

	private const float StillDrift = 0.2f;

	internal const float SeaBlend = 1.5f;

	private const float SlopeSpeedUp = 10f;

	private const float MaxSlopeSpeedUp = 3f;

	internal static RiverWater Create(Transform parent, IList<Run> courseRuns, float halfWidth, float depth, Rect? clip, bool still = false)
	{
		GameObject obj = new GameObject("river_water");
		obj.transform.SetParent(parent, worldPositionStays: false);
		RiverWater riverWater = obj.AddComponent<RiverWater>();
		riverWater.still = still;
		riverWater.Build(courseRuns, halfWidth, depth, clip);
		return riverWater;
	}

	internal static bool Owns(WaterVolume volume) => volume && Volumes.ContainsKey(volume);

	internal static bool TryGetSurface(WaterVolume volume, Vector3 point, out float level)
	{
		level = 0f;
		if (Volumes.Count == 0 || volume == null || !Volumes.TryGetValue(volume, out var value) || value == null)
		{
			return false;
		}
		level = value.SurfaceAt(point);
		// Overlapping river triggers must not erase the side channel's level
		// when WaterVolume updates the same swimmer a second time.
		if (level <= -10000f && WaterSystem.QueryActive &&
			WaterSystem.Grid.Query(point.x, point.z, out bool wet, out float local) && wet)
			level = ZoneSystem.instance.m_waterLevel + local;
		return true;
	}

	internal static bool TryGetRiverAt(Vector3 point, out WaterVolume volume, out float level)
	{
		volume = null;
		level = 0f;
		if (Volumes.Count == 0)
		{
			return false;
		}
		if (volumeMask == 0)
		{
			volumeMask = LayerMask.GetMask("WaterVolume");
		}
		int num = Physics.OverlapSphereNonAlloc(point, 0f, Overlaps, volumeMask, QueryTriggerInteraction.Collide);
		for (int i = 0; i < num; i++)
		{
			WaterVolume component = Overlaps[i].GetComponent<WaterVolume>();
			if (component != null && Volumes.TryGetValue(component, out var value) && value != null)
			{
				level = value.SurfaceAt(point);
				if (level <= -10000f) continue;
				volume = component;
				return true;
			}
		}
		return false;
	}

	private void Build(IList<Run> courseRuns, float half, float depth, Rect? clip)
	{
		halfWidth = half;
		Vector3 zero = Vector3.zero;
		int num = 0;
		foreach (Run courseRun in courseRuns)
		{
			if (courseRun.Points.Count == 0)
			{
				continue;
			}
			runs.Add(courseRun);
			foreach (Vector3 point in courseRun.Points)
			{
				zero += point;
				num++;
			}
		}
		if (num == 0)
		{
			return;
		}
		base.transform.position = zero / num;
		Loaded.Add(this);
		bool headless = LandscapeTools.IsHeadless();
		MeshRenderer meshRenderer = BuildSurface(clip, headless);
		// Keep the same physics volumes on headless owners for current, swimming and fishing.
		if (headless)
		{
			foreach (var run in runs) BuildVolumes(run, depth, null);
			return;
		}
		MeshRenderer surface = BuildStandIn(meshRenderer);
		foreach (Run run in runs)
		{
			List<Vector3> normals = LeftNormals(run.Points);
			AddPlacementSurface(meshRenderer.transform, run.Points, normals);
			BuildVolumes(run, depth, surface);
		}
	}

	private MeshRenderer BuildStandIn(MeshRenderer surface)
	{
		GameObject obj = new GameObject("surface_standin");
		obj.layer = surface.gameObject.layer;
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		MeshRenderer meshRenderer = obj.AddComponent<MeshRenderer>();
		meshRenderer.enabled = false;
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		if (surface.sharedMaterial != null)
		{
			meshRenderer.sharedMaterial = surface.sharedMaterial;
			ownMaterial = meshRenderer.material;
			surface.sharedMaterial = ownMaterial;
		}
		return meshRenderer;
	}

	private MeshRenderer BuildSurface(Rect? clip, bool headless)
	{
		if (headless && still) return null;
		float num2 = float.MaxValue;
		float num3 = float.MinValue;
		float num4 = float.MaxValue;
		float num5 = float.MinValue;
		foreach (Run run in runs)
		{
			foreach (Vector3 point in run.Points)
			{
				num2 = Mathf.Min(num2, point.x);
				num3 = Mathf.Max(num3, point.x);
				num4 = Mathf.Min(num4, point.z);
				num5 = Mathf.Max(num5, point.z);
			}
		}
		float num6 = halfWidth + 0.5f;
		num2 -= num6;
		num3 += num6;
		num4 -= num6;
		num5 += num6;
		if (clip.HasValue)
		{
			num2 = Mathf.Max(num2, clip.Value.xMin);
			num3 = Mathf.Min(num3, clip.Value.xMax);
			num4 = Mathf.Max(num4, clip.Value.yMin);
			num5 = Mathf.Min(num5, clip.Value.yMax);
		}
		num2 = Mathf.Floor(num2 / 0.5f) * 0.5f;
		num4 = Mathf.Floor(num4 / 0.5f) * 0.5f;
		int num7 = Mathf.Max(0, Mathf.CeilToInt((num3 - num2) / 0.5f)) + 1;
		int num8 = Mathf.Max(0, Mathf.CeilToInt((num5 - num4) / 0.5f)) + 1;
		// Reuse the visual samples on clients. A headless owner only needs
		// the integer terrain vertices, including the shared row at the edge.
		float[] array = headless ? null : new float[num7 * num8];
		float[] array2 = headless ? null : new float[num7 * num8];
		bool flowing = !still && clip.HasValue && ZoneSystem.instance;
		float sea = flowing ? ZoneSystem.instance.m_waterLevel : 0f;
		int x0 = flowing ? Mathf.RoundToInt(clip.Value.xMin) : 0;
		int z0 = flowing ? Mathf.RoundToInt(clip.Value.yMin) : 0;
		for (int i = 0; i < num8; i++)
		{
			float z = num4 + i * GridStep;
			bool terrainRow = flowing && z == (int)z;
			if (headless && !terrainRow) continue;
			for (int j = 0; j < num7; j++)
			{
				float x = num2 + j * GridStep;
				bool sample = terrainRow && x == (int)x;
				if (headless && !sample) continue;
				Nearest(x, z, out float distance, out float height);
				if (!headless)
				{
					array[i * num7 + j] = distance;
					array2[i * num7 + j] = height;
				}
				if (!sample || distance > halfWidth || !(height >= sea - .01f && height < sea + 1000f)) continue;
				if (supply == null)
				{
					supply = new float[FloodPage.Count];
					for (int k = 0; k < supply.Length; k++) supply[k] = float.NegativeInfinity;
				}
				supply[((int)z - z0) * FloodPage.Size + (int)x - x0] = Mathf.Max(0f, height - sea);
			}
		}
		if (supply != null)
		{
			waterZone = FloodGrid.Key(FloodGrid.ZoneOf(x0), FloodGrid.ZoneOf(z0));
			WaterSystem.Grid.SetRiver(waterZone, supply, true);
		}
		if (headless) return null;
		GameObject gameObject = new GameObject("surface");
		int num = LayerMask.NameToLayer("Water");
		gameObject.layer = ((num >= 0) ? num : 0);
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		int[] array3 = new int[num7 * num8];
		for (int k = 0; k < array3.Length; k++)
		{
			array3[k] = -1;
		}
		List<Vector3> list = new List<Vector3>();
		List<Vector3> normals = new List<Vector3>();
		List<Vector2> uvs = new List<Vector2>();
		List<int> list2 = new List<int>();
		float uvScale = 1f / Mathf.Max(1f, halfWidth * 2f);
		groundUvs = new List<Vector2>();
		flowColours = new List<Color>();
		fadeUvs = new List<Vector2>();
		for (int l = 0; l + 1 < num8; l++)
		{
			for (int m = 0; m + 1 < num7; m++)
			{
				if (!clip.HasValue || clip.Value.Contains(new Vector2(num2 + ((float)m + 0.5f) * 0.5f, num4 + ((float)l + 0.5f) * 0.5f)))
				{
					int num10 = l * num7 + m;
					int num11 = num10 + 1;
					int num12 = num10 + num7;
					int num13 = num12 + 1;
					// At sea level the ocean already owns all four corners.
					// Omit the second sheet even on shaders without fade support.
					if (supply != null && array2[num10] <= sea && array2[num11] <= sea &&
						array2[num12] <= sea && array2[num13] <= sea) continue;
					if (!(Mathf.Min(Mathf.Min(array[num10], array[num11]), Mathf.Min(array[num12], array[num13])) > halfWidth))
					{
						int item = GridVertex(num10, num7, num2, num4, array2, array3, list, normals, uvs, uvScale);
						int item2 = GridVertex(num11, num7, num2, num4, array2, array3, list, normals, uvs, uvScale);
						int item3 = GridVertex(num12, num7, num2, num4, array2, array3, list, normals, uvs, uvScale);
						int item4 = GridVertex(num13, num7, num2, num4, array2, array3, list, normals, uvs, uvScale);
						list2.Add(item);
						list2.Add(item3);
						list2.Add(item2);
						list2.Add(item2);
						list2.Add(item3);
						list2.Add(item4);
					}
				}
			}
		}
		Mesh mesh = ownMesh = new Mesh
		{
			name = "river_surface"
		};
		if (list.Count > 65000)
		{
			mesh.indexFormat = IndexFormat.UInt32;
		}
		mesh.SetVertices(list);
		mesh.SetNormals(normals);
		mesh.SetUVs(0, uvs);
		mesh.SetUVs(1, groundUvs);
		mesh.SetUVs(2, fadeUvs);
		mesh.SetColors(flowColours);
		mesh.SetTriangles(list2, 0);
		groundUvs = null;
		flowColours = null;
		fadeUvs = null;
		mesh.RecalculateBounds();
		if (list.Count > 0)
		{
			mesh.RecalculateTangents();
		}
		gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
		MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		Material material = RiverMaterial() ?? FindMaterial();
		if (material != null)
		{
			meshRenderer.sharedMaterial = material;
		}
		return meshRenderer;
	}

	private int GridVertex(int index, int columns, float minX, float minZ, float[] heights, int[] vertexOf, List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs, float uvScale)
	{
		if (vertexOf[index] >= 0)
		{
			return vertexOf[index];
		}
		float x = minX + (float)(index % columns) * 0.5f;
		float z = minZ + (float)(index / columns) * 0.5f;
		float height = heights[index];
		if (ClampToCut(ref x, ref z))
		{
			Nearest(x, z, out var _, out height, ignoreCuts: true);
		}
		vertexOf[index] = vertices.Count;
		vertices.Add(new Vector3(x, height, z) - base.transform.position);
		normals.Add(Vector3.up);
		uvs.Add(new Vector2(x * uvScale, z * uvScale));
		groundUvs.Add(new Vector2(x, z));
		Color item = new Color(0.5f, 0.5f, 0f, 0f);
		if (Flow(x, z, out var direction, out var slope, out var distance2))
		{
			if (still)
			{
				direction *= 0.2f;
				slope = 0f;
			}
			item = new Color(direction.x * 0.5f + 0.5f, direction.z * 0.5f + 0.5f, Mathf.Clamp01(slope * 10f), Mathf.Clamp01(distance2 / Mathf.Max(0.1f, halfWidth)));
		}
		flowColours.Add(item);
		fadeUvs.Add(new Vector2(Mathf.Max(CutFade(x, z), SeaFade(height)), 0f));
		return vertexOf[index];
	}

	private float SeaFade(float height)
	{
		float sea = ZoneSystem.instance ? ZoneSystem.instance.m_waterLevel : 30f;
		float blend = still ? .6f : SeaBlend;
		return Mathf.SmoothStep(0f, 1f, (sea + blend - height) / blend);
	}

	private float CutFade(float x, float z)
	{
		float num = 0f;
		foreach (Run run in runs)
		{
			if (run.CutEnd)
			{
				Vector3 vector = run.Points[run.Points.Count - 1];
				Vector2 rhs = EndDirection(run);
				Vector2 lhs = new Vector2(x - vector.x, z - vector.z);
				float num2 = Vector2.Dot(lhs, rhs);
				float num3 = Mathf.Abs(lhs.x * rhs.y - lhs.y * rhs.x);
				if (num2 > -1.2f && num3 < halfWidth * 1.5f + 1f)
				{
					num = Mathf.Max(num, Mathf.Clamp01(1f + num2 / 1.2f));
				}
			}
		}
		return num;
	}

	internal static Material RiverMaterial()
	{
		if (riverMaterialChecked)
		{
			return riverMaterial;
		}
		riverMaterialChecked = true;
		riverMaterial = ((LandscapeTools.dirtyhoe != null) ? LandscapeTools.dirtyhoe.LoadAsset<Material>("mm_river_water") : null);
		if (riverMaterial != null && (riverMaterial.shader == null || !riverMaterial.shader.isSupported))
		{
			AllInOnePlugin.Log.LogWarning("[MyDirtyHoe] The river water material's shader can't run here; using the ocean's water instead.");
			riverMaterial = null;
		}
		if (riverMaterial != null)
		{
			AssignTexture(riverMaterial, "_NormalTex", "mm_river_normal");
			AssignTexture(riverMaterial, "_FoamTex", "mm_river_foam");
			AssignTexture(riverMaterial, "_NoiseTex", "mm_river_noise");
		}
		return riverMaterial;
	}

	private static void AssignTexture(Material material, string property, string textureName)
	{
		Texture2D texture2D = LandscapeTools.dirtyhoe.LoadAsset<Texture2D>(textureName);
		if (texture2D != null && material.HasProperty(property))
		{
			material.SetTexture(property, texture2D);
		}
		else if (texture2D == null)
		{
			AllInOnePlugin.Log.LogWarning("[MyDirtyHoe] The river water texture \"" + textureName + "\" isn't in the asset bundle.");
		}
	}

	private static List<Vector3> LeftNormals(List<Vector3> points)
	{
		List<Vector3> list = new List<Vector3>(points.Count);
		for (int i = 0; i < points.Count; i++)
		{
			Vector3 vector = points[Mathf.Max(0, i - 1)];
			Vector3 vector2 = points[Mathf.Min(points.Count - 1, i + 1)];
			Vector2 vector3 = new Vector2(vector2.x - vector.x, vector2.z - vector.z);
			if (vector3.sqrMagnitude < 1E-06f)
			{
				list.Add(Vector3.left);
				continue;
			}
			vector3.Normalize();
			list.Add(new Vector3(0f - vector3.y, 0f, vector3.x));
		}
		return list;
	}

	private void AddPlacementSurface(Transform parent, List<Vector3> points, List<Vector3> normals)
	{
		for (int i = 0; i + 1 < points.Count; i++)
		{
			Vector3 vector = points[i];
			Vector3 vector2 = points[i + 1];
			Vector3 vector3 = vector2 - vector;
			float magnitude = vector3.magnitude;
			if (!(magnitude < 0.01f))
			{
				Vector3 normalized = (normals[i] + normals[i + 1]).normalized;
				GameObject obj = new GameObject("placement");
				obj.layer = parent.gameObject.layer;
				obj.transform.SetParent(parent, worldPositionStays: false);
				obj.transform.position = (vector + vector2) * 0.5f + Vector3.down * 0.1f * 0.5f;
				obj.transform.rotation = Quaternion.LookRotation(vector3 / magnitude, Vector3.Cross(vector3, normalized).normalized * -1f);
				BoxCollider boxCollider = obj.AddComponent<BoxCollider>();
				boxCollider.isTrigger = true;
				boxCollider.size = new Vector3(halfWidth * 2f, 0.1f, magnitude + 0.3f);
			}
		}
	}

	private void BuildVolumes(Run run, float depth, MeshRenderer surface)
	{
		List<Vector3> points = run.Points;
		int volumeLayer = LayerMask.NameToLayer("WaterVolume");
		if (points.Count == 1)
		{
			AddVolume(points[0], Vector3.forward, halfWidth * 2f, halfWidth * 2f, points[0].y + 2f, points[0].y - depth - 1f, volumeLayer, surface);
			return;
		}
		for (int i = 0; i + 1 < points.Count; i += 8)
		{
			int num = Mathf.Min(i + 8, points.Count - 1);
			Vector3 vector = points[i];
			Vector3 vector2 = points[num];
			float num2 = float.MinValue;
			float num3 = float.MaxValue;
			for (int j = i; j <= num; j++)
			{
				num2 = Mathf.Max(num2, points[j].y);
				num3 = Mathf.Min(num3, points[j].y);
			}
			Vector3 vector3 = new Vector3(vector2.x - vector.x, 0f, vector2.z - vector.z);
			float magnitude = vector3.magnitude;
			if (!(magnitude < 0.01f))
			{
				vector3 /= magnitude;
				Vector3 rhs = new Vector3(0f - vector3.z, 0f, vector3.x);
				float num4 = 0f;
				for (int k = i; k <= num; k++)
				{
					num4 = Mathf.Max(num4, Mathf.Abs(Vector3.Dot(points[k] - vector, rhs)));
				}
				float top = num2 + 2f;
				float bottom = num3 - depth - 1f;
				float num5 = ((i == 0 && run.Source) ? Mathf.Max(1.5f, halfWidth) : 1.5f);
				float num6 = ((num != points.Count - 1) ? 1.5f : (run.CutEnd ? 0f : (run.Mouth ? Mathf.Max(1.5f, halfWidth) : 1.5f)));
				Vector3 middle = (vector + vector2) * 0.5f + vector3 * ((num6 - num5) * 0.5f);
				AddVolume(middle, vector3, (halfWidth + num4) * 2f, magnitude + num5 + num6, top, bottom, volumeLayer, surface);
			}
		}
	}

	private void AddVolume(Vector3 middle, Vector3 forward, float width, float length, float top, float bottom, int volumeLayer, MeshRenderer surface)
	{
		GameObject obj = new GameObject("volume");
		obj.layer = ((volumeLayer >= 0) ? volumeLayer : 0);
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		obj.transform.position = new Vector3(middle.x, (top + bottom) * 0.5f, middle.z);
		obj.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
		BoxCollider boxCollider = obj.AddComponent<BoxCollider>();
		boxCollider.isTrigger = true;
		boxCollider.size = new Vector3(width, top - bottom, length);
		WaterVolume waterVolume = obj.AddComponent<WaterVolume>();
		waterVolume.m_useGlobalWind = false;
		waterVolume.m_forceDepth = 0.5f;
		waterVolume.m_surfaceOffset = 0f;
		waterVolume.m_heightmap = Heightmap.FindHeightmap(middle);
		waterVolume.m_waterSurface = surface;
		volumes.Add(waterVolume);
		Volumes[waterVolume] = this;
	}

	internal static Material FindMaterial()
	{
		if (waterMaterial != null)
		{
			return waterMaterial;
		}
		WaterVolume waterVolume = ((ZoneSystem.instance != null && ZoneSystem.instance.m_zonePrefab != null) ? ZoneSystem.instance.m_zonePrefab.GetComponentInChildren<WaterVolume>(includeInactive: true) : null);
		waterMaterial = ((waterVolume != null && waterVolume.m_waterSurface != null) ? waterVolume.m_waterSurface.sharedMaterial : null);
		if (waterMaterial == null)
		{
			AllInOnePlugin.Log.LogWarning("[MyDirtyHoe] Could not find the ocean's water material; rivers will be invisible.");
		}
		return waterMaterial;
	}

	internal static bool TryGetFlow(Vector3 point, float strength, out Vector3 direction, out float speed, out float level)
	{
		direction = Vector3.zero;
		speed = 0f;
		level = 0f;
		if (!TryGetRiverAt(point, out var volume, out level) || !Volumes.TryGetValue(volume, out var value) || value.still)
		{
			return false;
		}
		if (!value.Flow(point.x, point.z, out direction, out var slope, out var distance))
		{
			return false;
		}
		float num = ((value.halfWidth > 0.01f) ? Mathf.Clamp01(distance / value.halfWidth) : 0f);
		float num2 = Mathf.Lerp(1f, 0.3f, num * num);
		speed = strength * Mathf.Min(1f + slope * 10f, 3f) * num2;
		return speed > 0f;
	}

	private bool Flow(float x, float z, out Vector3 direction, out float slope, out float distance)
	{
		direction = Vector3.zero;
		slope = 0f;
		float num = float.MaxValue;
		foreach (Run run in runs)
		{
			List<Vector3> points = run.Points;
			for (int i = 0; i + 1 < points.Count; i++)
			{
				Vector3 vector = points[i];
				Vector3 vector2 = points[i + 1];
				float num2 = vector2.x - vector.x;
				float num3 = vector2.z - vector.z;
				float num4 = num2 * num2 + num3 * num3;
				if (!(num4 < 1E-08f))
				{
					float num5 = Mathf.Clamp01(((x - vector.x) * num2 + (z - vector.z) * num3) / num4);
					float num6 = x - (vector.x + num2 * num5);
					float num7 = z - (vector.z + num3 * num5);
					float num8 = num6 * num6 + num7 * num7;
					if (num8 < num)
					{
						num = num8;
						float num9 = Mathf.Sqrt(num4);
						direction = new Vector3(num2 / num9, 0f, num3 / num9);
						slope = Mathf.Max(0f, (vector.y - vector2.y) / num9);
					}
				}
			}
		}
		distance = Mathf.Sqrt(num);
		return num < float.MaxValue;
	}

	internal float SurfaceAt(Vector3 point)
	{
		Nearest(point.x, point.z, out float distance, out float height);
		return still || distance <= halfWidth ? height : -10000f;
	}

	private void Nearest(float x, float z, out float distance, out float height, bool ignoreCuts = false)
	{
		height = 0f;
		float num = float.MaxValue;
		foreach (Run run in runs)
		{
			List<Vector3> points = run.Points;
			if (!ignoreCuts && run.CutEnd && BeyondEnd(run, x, z))
			{
				continue;
			}
			if (points.Count == 1)
			{
				float num2 = x - points[0].x;
				float num3 = z - points[0].z;
				if (num2 * num2 + num3 * num3 < num)
				{
					num = num2 * num2 + num3 * num3;
					height = points[0].y;
				}
			}
			for (int i = 0; i + 1 < points.Count; i++)
			{
				Vector3 vector = points[i];
				Vector3 vector2 = points[i + 1];
				float num4 = vector2.x - vector.x;
				float num5 = vector2.z - vector.z;
				float num6 = num4 * num4 + num5 * num5;
				float num7 = ((num6 > 1E-08f) ? Mathf.Clamp01(((x - vector.x) * num4 + (z - vector.z) * num5) / num6) : 0f);
				float num8 = x - (vector.x + num4 * num7);
				float num9 = z - (vector.z + num5 * num7);
				float num10 = num8 * num8 + num9 * num9;
				if (num10 < num)
				{
					num = num10;
					height = Mathf.Lerp(vector.y, vector2.y, num7);
				}
			}
		}
		distance = Mathf.Sqrt(num);
	}

	private bool BeyondEnd(Run run, float x, float z)
	{
		Vector2 lhs = new Vector2(x - run.Points[run.Points.Count - 1].x, z - run.Points[run.Points.Count - 1].z);
		float num = halfWidth * 2f + 1f;
		if (lhs.sqrMagnitude < num * num)
		{
			return Vector2.Dot(lhs, EndDirection(run)) > 0f;
		}
		return false;
	}

	private static Vector2 EndDirection(Run run)
	{
		List<Vector3> points = run.Points;
		Vector3 vector = points[points.Count - 1];
		Vector2 vector2 = new Vector2(run.EndForward.x, run.EndForward.z);
		if (vector2.sqrMagnitude < 1E-06f && points.Count >= 2)
		{
			vector2 = new Vector2(vector.x - points[points.Count - 2].x, vector.z - points[points.Count - 2].z);
		}
		if (!(vector2.sqrMagnitude > 1E-06f))
		{
			return Vector2.up;
		}
		return vector2.normalized;
	}

	private bool ClampToCut(ref float x, ref float z)
	{
		foreach (Run run in runs)
		{
			if (run.CutEnd && BeyondEnd(run, x, z))
			{
				Vector3 vector = run.Points[run.Points.Count - 1];
				Vector2 vector2 = EndDirection(run);
				float num = (x - vector.x) * vector2.x + (z - vector.z) * vector2.y;
				x -= vector2.x * num;
				z -= vector2.y * num;
				return true;
			}
		}
		return false;
	}

	internal static bool TryGetNearest(Vector3 point, float range, out Vector3 nearest, out float slope)
	{
		nearest = Vector3.zero;
		slope = 0f;
		float num = range * range;
		bool result = false;
		foreach (RiverWater item in Loaded)
		{
			if (item == null || item.still)
			{
				continue;
			}
			foreach (Run run in item.runs)
			{
				List<Vector3> points = run.Points;
				for (int i = 0; i < points.Count; i++)
				{
					Vector3 a = points[i];
					Vector3 b = points[Mathf.Min(i + 1, points.Count - 1)];
					float num2 = b.x - a.x;
					float num3 = b.z - a.z;
					float num4 = num2 * num2 + num3 * num3;
					float t = ((num4 > 1E-08f) ? Mathf.Clamp01(((point.x - a.x) * num2 + (point.z - a.z) * num3) / num4) : 0f);
					Vector3 vector = Vector3.Lerp(a, b, t);
					float num5 = point.x - vector.x;
					float num6 = point.z - vector.z;
					float num7 = num5 * num5 + num6 * num6;
					if (num7 < num)
					{
						num = num7;
						nearest = vector;
						slope = ((num4 > 1E-08f) ? Mathf.Max(0f, (a.y - b.y) / Mathf.Sqrt(num4)) : 0f);
						result = true;
					}
				}
			}
		}
		return result;
	}

	private void OnDestroy()
	{
		if (supply != null) WaterSystem.Grid.SetRiver(waterZone, supply, false);
		Loaded.Remove(this);
		foreach (WaterVolume volume in volumes)
		{
			Volumes.Remove(volume);
		}
		volumes.Clear();
		if (ownMesh) Object.Destroy(ownMesh);
		if (ownMaterial != null)
		{
			Object.Destroy(ownMaterial);
		}
	}
}
