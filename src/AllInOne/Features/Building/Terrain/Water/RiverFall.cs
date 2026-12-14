using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Jotunn;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllInOne.TerrainTools;

internal sealed class RiverFall : MonoBehaviour
{
	private sealed class Overlay
	{
		public Mesh Mesh;

		public Vector2[] BaseUvs;

		public Vector2[] Uvs;

		public float Speed;

		public float Scroll;
	}

	private const float BigFallHeight = 8f;

	private const string SmallSound = "waterfall_small.wav";

	private const string BigSound = "waterfall_big.wav";

	private const string SplashPrefab = "fx_WaterImpact_Big";

	private const float EffectRange = 150f;

	private const float RangeCheckInterval = 0.5f;

	private const float StreakLift = 0.06f;

	private const float TopOverlap = 0.75f;

	private const string CurtainMaterialName = "mm_waterfall";

	private const float MaxOvershoot = 4f;

	private const float WidthWander = 0.12f;

	private const float UnderWater = 0.4f;

	private const float BottomFade = 1.6f;

	private static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();

	private static Material sprayMaterial;

	private static bool sprayChecked;

	private static Material curtainMaterial;

	private static bool curtainChecked;

	private static Material bandMaterial;

	private static Material streakMaterial;

	private RiverShape.Fall fall;

	private float topHalfWidth;

	private float seed;

	private float overlap;

	private Vector3 along;

	private Vector3 side;

	private float nextRangeCheck;

	private bool effectsOn = true;

	private readonly List<ParticleSystem> particles = new List<ParticleSystem>();

	private ParticleSystem poolFoam;

	private float poolFoamOpacity = -1f;

	private readonly List<Overlay> overlays = new List<Overlay>();

	internal static RiverFall Create(Transform parent, RiverShape.Fall fall, float topHalfWidth)
	{
		GameObject obj = new GameObject("river_fall");
		obj.transform.SetParent(parent, worldPositionStays: false);
		obj.transform.position = (fall.Lip + fall.Foot) * 0.5f;
		RiverFall riverFall = obj.AddComponent<RiverFall>();
		riverFall.fall = fall;
		riverFall.topHalfWidth = Mathf.Max(fall.HalfWidth, topHalfWidth);
		riverFall.seed = Mathf.Repeat(fall.Lip.x * 0.137f + fall.Lip.z * 0.291f, 500f);
		Vector3 vector = new Vector3(fall.Foot.x - fall.Lip.x, 0f, fall.Foot.z - fall.Lip.z);
		riverFall.along = ((vector.sqrMagnitude > 1E-06f) ? vector.normalized : Vector3.forward);
		riverFall.side = new Vector3(0f - riverFall.along.z, 0f, riverFall.along.x);
		riverFall.BuildSheets();
		riverFall.BuildSound();
		if (!LandscapeTools.IsHeadless())
		{
			riverFall.BuildEffects();
		}
		return riverFall;
	}

	private void Line(List<Vector3> middles, List<float> travelled, List<Vector3> faces, List<float> widths)
	{
		_ = fall.Length;
		float[] array = SmoothedProfile();
		int num = array.Length;
		float num2 = RiverShape.LaunchBend(fall.Height);
		float y = fall.Foot.y;
		if (overlap > 0f)
		{
			int num3 = Mathf.Max(1, Mathf.CeilToInt(overlap / 0.4f));
			for (int num4 = num3; num4 >= 1; num4--)
			{
				float num5 = overlap * (float)num4 / (float)num3;
				middles.Add(new Vector3(fall.Lip.x - along.x * num5, fall.Lip.y, fall.Lip.z - along.z * num5));
			}
		}
		float num6 = fall.Lip.y;
		int num7 = num + Mathf.CeilToInt(8f);
		for (int i = 0; i < num7; i++)
		{
			float num8 = (float)i * 0.5f;
			float b = ((i < num) ? array[i] : fall.Foot.y);
			float num9 = Mathf.Min(num6, Mathf.Max(fall.Lip.y - num2 * num8 * num8, b));
			if (num9 <= y)
			{
				if (i > 0)
				{
					float value = (num6 - y) / Mathf.Max(0.0001f, num6 - num9);
					float num10 = ((float)(i - 1) + Mathf.Clamp01(value)) * 0.5f;
					middles.Add(new Vector3(fall.Lip.x + along.x * num10, y, fall.Lip.z + along.z * num10));
				}
				break;
			}
			num6 = num9;
			middles.Add(new Vector3(fall.Lip.x + along.x * num8, num9, fall.Lip.z + along.z * num8));
		}
		Vector3 vector = middles[middles.Count - 1];
		Vector3 vector2 = ((middles.Count > 1) ? middles[middles.Count - 2] : (vector + Vector3.up));
		Vector3 vector3 = (((vector - vector2).sqrMagnitude > 1E-06f) ? (vector - vector2).normalized : Vector3.down);
		float num11 = Mathf.Min(1f, 0.4f / Mathf.Max(0.2f, 0f - vector3.y));
		middles.Add(vector + vector3 * num11);
		num = middles.Count;
		for (int j = 0; j < num; j++)
		{
			float num12 = Mathf.Clamp01((fall.Lip.y - middles[j].y) / Mathf.Max(1f, fall.Height));
			float num13 = (Mathf.PerlinNoise(seed + (float)j * 0.09f, 0.5f) - 0.5f) * 2f;
			widths.Add(topHalfWidth * (1f + num13 * 0.12f * num12));
		}
		float num14 = 0f;
		for (int k = 0; k < num; k++)
		{
			if (k > 0)
			{
				num14 += Vector3.Distance(middles[k - 1], middles[k]);
			}
			travelled.Add(num14);
			Vector3 vector4 = middles[Mathf.Max(0, k - 1)];
			Vector3 vector5 = middles[Mathf.Min(num - 1, k + 1)];
			Vector3 normalized = Vector3.Cross(((vector5 - vector4).sqrMagnitude > 1E-06f) ? (vector5 - vector4).normalized : along, side).normalized;
			faces.Add((normalized.y < 0f) ? (-normalized) : normalized);
		}
	}

	private float[] SmoothedProfile()
	{
		float[] array = (float[])fall.Profile.Clone();
		int num = array.Length;
		for (int i = 0; i < 2; i++)
		{
			float[] array2 = (float[])array.Clone();
			for (int j = 1; j < num - 1; j++)
			{
				float num2 = 0f;
				int num3 = 0;
				for (int k = Mathf.Max(0, j - 3); k <= Mathf.Min(num - 1, j + 3); k++)
				{
					num2 += array[k];
					num3++;
				}
				array2[j] = Mathf.Max(array[j], num2 / (float)num3);
			}
			array = array2;
		}
		for (int l = 1; l < num; l++)
		{
			array[l] = Mathf.Min(array[l], array[l - 1]);
		}
		return array;
	}

	private void BuildSheets()
	{
		if (fall.Profile == null || fall.Profile.Length < 2 || fall.Length < 0.01f)
		{
			return;
		}
		List<Vector3> middles = new List<Vector3>();
		List<float> travelled = new List<float>();
		List<Vector3> faces = new List<Vector3>();
		List<float> widths = new List<float>();
		Material material = (LandscapeTools.IsHeadless() ? null : CurtainMaterial());
		overlap = ((material != null) ? 1.2f : 0.75f);
		Line(middles, travelled, faces, widths);
		if (!LandscapeTools.IsHeadless())
		{
			BuildWaterSheet(middles, travelled, faces, widths);
			if (material != null)
			{
				BuildCurtain(middles, travelled, faces, widths, material);
			}
			else
			{
				BuildOverlays(middles, travelled, faces, widths);
			}
		}
	}

	private static Material CurtainMaterial()
	{
		if (curtainChecked)
		{
			return curtainMaterial;
		}
		curtainChecked = true;
		curtainMaterial = ((LandscapeTools.dirtyhoe != null) ? LandscapeTools.dirtyhoe.LoadAsset<Material>("mm_waterfall") : null);
		if (curtainMaterial != null && (curtainMaterial.shader == null || !curtainMaterial.shader.isSupported))
		{
			AllInOnePlugin.Log.LogWarning("[MyDirtyHoe] The waterfall material's shader can't run here; using the simpler waterfall look.");
			curtainMaterial = null;
		}
		Material material = RiverWater.RiverMaterial();
		if (curtainMaterial != null && material != null)
		{
			if (material.HasProperty("_ShallowColor") && material.HasProperty("_DeepColor") && curtainMaterial.HasProperty("_WaterColor"))
			{
				Color value = Color.Lerp(material.GetColor("_DeepColor"), material.GetColor("_ShallowColor"), 0.6f);
				value.a = curtainMaterial.GetColor("_WaterColor").a;
				curtainMaterial.SetColor("_WaterColor", value);
			}
			if (material.HasProperty("_FoamColor") && curtainMaterial.HasProperty("_FoamColor"))
			{
				Color color = material.GetColor("_FoamColor");
				color.a = curtainMaterial.GetColor("_FoamColor").a;
				curtainMaterial.SetColor("_FoamColor", color);
			}
		}
		return curtainMaterial;
	}

	private void BuildCurtain(List<Vector3> middles, List<float> travelled, List<Vector3> faces, List<float> widths, Material material)
	{
		int count = middles.Count;
		float num = Mathf.Max(0.01f, travelled[count - 1]);
		List<Vector3> list = new List<Vector3>(count * 9);
		List<Vector3> list2 = new List<Vector3>(count * 9);
		List<Vector2> list3 = new List<Vector2>(count * 9);
		List<Color> list4 = new List<Color>(count * 9);
		List<int> list5 = new List<int>((count - 1) * 8 * 6);
		for (int i = 0; i < count; i++)
		{
			float num2 = travelled[i] / num;
			float num3 = Mathf.Clamp01((travelled[i] - overlap * 0.6f) / 1.2f);
			float num4 = middles[i].y - fall.Foot.y;
			float y = Mathf.Max(0f, travelled[i] - overlap);
			for (int j = 0; j <= 8; j++)
			{
				float num5 = (float)j / 8f;
				float num6 = widths[i] * Mathf.Lerp(1f, 1.1f, num2);
				float num7 = Mathf.Lerp(num6, 0f - num6, num5);
				list.Add(middles[i] + side * num7 - base.transform.position);
				list2.Add(faces[i]);
				list3.Add(new Vector2(num7, y));
				float num8 = Mathf.Lerp(0.6f, 1.4f, Mathf.PerlinNoise(seed + num5 * 6f, 11.3f));
				float num9 = Mathf.Clamp01(num4 / (1.6f * num8));
				list4.Add(new Color(1f, num2, 1f, num3 * num9 * Fray(i, num5, num2)));
			}
		}
		for (int k = 0; k + 1 < count; k++)
		{
			for (int l = 0; l < 8; l++)
			{
				int num10 = k * 9 + l;
				int num11 = num10 + 8 + 1;
				list5.Add(num10);
				list5.Add(num11);
				list5.Add(num10 + 1);
				list5.Add(num10 + 1);
				list5.Add(num11);
				list5.Add(num11 + 1);
			}
		}
		Mesh mesh = new Mesh
		{
			name = "river_fall_curtain"
		};
		mesh.SetVertices(list);
		mesh.SetNormals(list2);
		mesh.SetUVs(0, list3);
		mesh.SetColors(list4);
		mesh.SetTriangles(list5, 0);
		mesh.RecalculateBounds();
		mesh.bounds = new Bounds(mesh.bounds.center, mesh.bounds.size + Vector3.one);
		AddMesh("curtain", mesh, LayerMask.NameToLayer("Water")).sharedMaterial = material;
	}

	private void BuildWaterSheet(List<Vector3> middles, List<float> travelled, List<Vector3> faces, List<float> widths)
	{
		int count = middles.Count;
		List<Vector3> list = new List<Vector3>(count * 5 * 2);
		List<Vector3> list2 = new List<Vector3>(count * 5 * 2);
		List<Vector2> list3 = new List<Vector2>(count * 5 * 2);
		List<Vector2> list4 = new List<Vector2>(count * 5 * 2);
		List<Color> list5 = new List<Color>(count * 5 * 2);
		List<Vector2> list6 = new List<Vector2>(count * 5 * 2);
		float num = Mathf.Max(0.01f, travelled[count - 1]);
		List<int> triangles = new List<int>((count - 1) * 4 * 12);
		for (int i = 0; i < 2; i++)
		{
			for (int j = 0; j < count; j++)
			{
				float y = travelled[j] / Mathf.Max(1f, fall.HalfWidth * 2f);
				float b = Mathf.Clamp01((fall.Lip.y - middles[j].y) / 1.5f);
				for (int k = 0; k < 5; k++)
				{
					float num2 = (float)k / 4f;
					Vector3 vector = middles[j] + side * Mathf.Lerp(widths[j], 0f - widths[j], num2);
					list.Add(vector - base.transform.position);
					list2.Add((i == 0) ? faces[j] : (-faces[j]));
					list3.Add(new Vector2(num2, y));
					list4.Add(new Vector2(vector.x, vector.z));
					list5.Add(new Color(along.x * 0.5f + 0.5f, along.z * 0.5f + 0.5f, b, Mathf.Abs(num2 * 2f - 1f)));
					float num3 = ((overlap > 0f) ? Mathf.Clamp01(travelled[j] / overlap) : 1f);
					float num4 = Mathf.Clamp01((middles[j].y - fall.Foot.y) / 1.6f);
					list6.Add(new Vector2(1f - num3 * num4 * Fray(j, num2, travelled[j] / num), 0f));
				}
			}
		}
		int num5 = count * 5;
		for (int l = 0; l < 2; l++)
		{
			int num6 = l * num5;
			for (int m = 0; m + 1 < count; m++)
			{
				for (int n = 0; n < 4; n++)
				{
					int num7 = num6 + m * 5 + n;
					int num8 = num7 + 5;
					AddFacing(triangles, list, list2, num7, num7 + 1, num8);
					AddFacing(triangles, list, list2, num8, num7 + 1, num8 + 1);
				}
			}
		}
		Mesh mesh = new Mesh
		{
			name = "river_fall"
		};
		mesh.SetVertices(list);
		mesh.SetNormals(list2);
		mesh.SetUVs(0, list3);
		mesh.SetUVs(1, list4);
		mesh.SetUVs(2, list6);
		mesh.SetColors(list5);
		mesh.SetTriangles(triangles, 0);
		mesh.RecalculateBounds();
		mesh.RecalculateTangents();
		MeshRenderer meshRenderer = AddMesh("sheet", mesh, LayerMask.NameToLayer("Water"));
		Material material = RiverWater.RiverMaterial() ?? RiverWater.FindMaterial();
		if (material != null)
		{
			meshRenderer.sharedMaterial = material;
		}
	}

	private float Fray(int row, float share, float down)
	{
		float num = Mathf.Min(share, 1f - share);
		bool flag = share < 0.5f;
		float t = Mathf.PerlinNoise(seed + (float)row * 0.21f, flag ? 3.1f : 7.7f);
		float b = Mathf.Lerp(0.06f, 0.3f, down) * Mathf.Lerp(0.5f, 1.5f, t);
		float num2 = Mathf.Clamp01(num / Mathf.Max(0.01f, b));
		float num3 = Mathf.PerlinNoise(seed + (float)row * 0.6f, share * 9f);
		return num2 * Mathf.Lerp(1f, Mathf.Clamp01(num3 * 1.8f - 0.2f), down * (1f - num2) * 0.8f + down * 0.15f);
	}

	private static void AddFacing(List<int> triangles, List<Vector3> vertices, List<Vector3> normals, int a, int b, int c)
	{
		bool flag = Vector3.Dot(Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]), normals[a]) < 0f;
		triangles.Add(a);
		triangles.Add(flag ? c : b);
		triangles.Add(flag ? b : c);
	}

	private void BuildOverlays(List<Vector3> middles, List<float> travelled, List<Vector3> faces, List<float> widths)
	{
		Material material = BandMaterial();
		if (material != null)
		{
			BuildOverlay("bands", middles, travelled, faces, widths, material, 0.04f, 0.6f, 0.88f, 0.7f, 0.6f, new Color(0.86f, 0.93f, 1f));
		}
		Material material2 = StreakMaterial();
		if (material2 != null)
		{
			BuildOverlay("streaks", middles, travelled, faces, widths, material2, 0.09f, 0.25f, 0.45f, 1.25f, 1.1f, Color.white);
		}
	}

	private void BuildOverlay(string name, List<Vector3> middles, List<float> travelled, List<Vector3> faces, List<float> widths, Material material, float lift, float alphaTop, float alphaBottom, float speed, float repeatsDown, Color tint)
	{
		int count = middles.Count;
		float num = Mathf.Max(0.01f, travelled[count - 1]);
		float num2 = Mathf.Max(1f, fall.HalfWidth * 2f / 3f);
		List<Vector3> list = new List<Vector3>(count * 7);
		List<Color> list2 = new List<Color>(count * 7);
		List<int> list3 = new List<int>((count - 1) * 6 * 6);
		Vector2[] array = new Vector2[count * 7];
		for (int i = 0; i < count; i++)
		{
			float t = travelled[i] / num;
			float num3 = Mathf.Clamp01((travelled[i] - overlap) / 1.2f);
			float num4 = Mathf.Clamp01((num - travelled[i]) / 1f);
			float y = repeatsDown * Mathf.Sqrt(Mathf.Max(0f, travelled[i] - overlap));
			for (int j = 0; j <= 6; j++)
			{
				float num5 = (float)j / 6f;
				float num6 = widths[i] * Mathf.Lerp(1f, 1.1f, t);
				list.Add(middles[i] + side * Mathf.Lerp(num6, 0f - num6, num5) + faces[i] * lift - base.transform.position);
				float num7 = Mathf.Clamp01(Mathf.Min(num5, 1f - num5) * 3f);
				list2.Add(new Color(tint.r, tint.g, tint.b, Mathf.Lerp(alphaTop, alphaBottom, t) * num3 * num4 * num7));
				array[i * 7 + j] = new Vector2(num5 * num2, y);
			}
		}
		for (int k = 0; k + 1 < count; k++)
		{
			for (int l = 0; l < 6; l++)
			{
				int num8 = k * 7 + l;
				int num9 = num8 + 6 + 1;
				list3.Add(num8);
				list3.Add(num9);
				list3.Add(num8 + 1);
				list3.Add(num8 + 1);
				list3.Add(num9);
				list3.Add(num9 + 1);
			}
		}
		Overlay overlay = new Overlay
		{
			Mesh = new Mesh
			{
				name = "river_fall_" + name
			},
			BaseUvs = array,
			Uvs = (Vector2[])array.Clone(),
			Speed = speed
		};
		overlay.Mesh.MarkDynamic();
		overlay.Mesh.SetVertices(list);
		overlay.Mesh.SetColors(list2);
		overlay.Mesh.uv = overlay.Uvs;
		overlay.Mesh.SetTriangles(list3, 0);
		overlay.Mesh.RecalculateBounds();
		AddMesh(name, overlay.Mesh, 0).sharedMaterial = material;
		overlays.Add(overlay);
	}

	private MeshRenderer AddMesh(string name, Mesh mesh, int layer)
	{
		GameObject obj = new GameObject(name);
		obj.layer = ((layer >= 0) ? layer : 0);
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		obj.AddComponent<MeshFilter>().sharedMesh = mesh;
		MeshRenderer meshRenderer = obj.AddComponent<MeshRenderer>();
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		meshRenderer.receiveShadows = false;
		return meshRenderer;
	}

	private static Material BandMaterial()
	{
		if (bandMaterial != null)
		{
			return bandMaterial;
		}
		System.Random random = new System.Random(2189);
		float[] array = new float[128];
		for (int i = 0; i < 128; i++)
		{
			array[i] = (float)random.NextDouble();
		}
		float[] array2 = new float[128];
		float num = float.MaxValue;
		float num2 = float.MinValue;
		for (int j = 0; j < 128; j++)
		{
			float num3 = 0f;
			float num4 = 0f;
			for (int k = -6; k <= 6; k++)
			{
				float num5 = 7 - Mathf.Abs(k);
				num3 += array[(j + k + 128) % 128] * num5;
				num4 += num5;
			}
			array2[j] = num3 / num4;
			num = Mathf.Min(num, array2[j]);
			num2 = Mathf.Max(num2, array2[j]);
		}
		float[] array3 = new float[128];
		float[] array4 = new float[128];
		for (int l = 0; l < 128; l++)
		{
			array2[l] = ((num2 > num) ? ((array2[l] - num) / (num2 - num)) : 0.5f);
			array3[l] = (float)(random.NextDouble() * 3.1415927410125732 * 2.0);
			array4[l] = (float)(random.NextDouble() * 3.1415927410125732 * 2.0);
		}
		Color[] array5 = new Color[16384];
		for (int m = 0; m < 128; m++)
		{
			float num6 = (float)m / 128f * (float)Math.PI * 2f;
			for (int n = 0; n < 128; n++)
			{
				float t = Mathf.Clamp01(array2[n] + 0.15f * Mathf.Sin(num6 + array3[n]) + 0.1f * Mathf.Sin(num6 * 3f + array4[n]));
				float num7 = Mathf.Lerp(0.78f, 1f, t);
				array5[m * 128 + n] = new Color(num7, num7, num7, Mathf.Lerp(0.5f, 1f, t));
			}
		}
		bandMaterial = MakeOverlayMaterial("river_fall_bands", array5, 128, 128);
		return bandMaterial;
	}

	private static Material StreakMaterial()
	{
		if (streakMaterial != null)
		{
			return streakMaterial;
		}
		System.Random random = new System.Random(7341);
		float[] array = new float[128];
		for (int i = 0; i < 128; i++)
		{
			array[i] = (float)random.NextDouble();
		}
		float[] array2 = new float[128];
		for (int j = 0; j < 128; j++)
		{
			float num = 0f;
			for (int k = -2; k <= 2; k++)
			{
				num += array[(j + k + 128) % 128] * (float)(3 - Mathf.Abs(k));
			}
			array2[j] = num / 9f;
		}
		float[] array3 = new float[128];
		float[] array4 = new float[128];
		float[] array5 = new float[128];
		for (int l = 0; l < 128; l++)
		{
			array3[l] = (float)(random.NextDouble() * 3.1415927410125732 * 2.0);
			array4[l] = (float)(random.NextDouble() * 3.1415927410125732 * 2.0);
			array5[l] = (float)(random.NextDouble() * 3.1415927410125732 * 2.0);
		}
		Color[] array6 = new Color[32768];
		for (int m = 0; m < 256; m++)
		{
			float num2 = (float)m / 256f * (float)Math.PI * 2f;
			for (int n = 0; n < 128; n++)
			{
				float num3 = 0.35f + 0.3f * Mathf.Sin(num2 * 2f + array3[n]) + 0.2f * Mathf.Sin(num2 * 5f + array4[n]) + 0.15f * Mathf.Sin(num2 * 11f + array5[n]);
				float num4 = Mathf.Clamp01((array2[n] - 0.42f) * 3f) * Mathf.Clamp01(num3 * 1.6f);
				array6[m * 128 + n] = new Color(1f, 1f, 1f, num4 * 0.85f);
			}
		}
		streakMaterial = MakeOverlayMaterial("river_fall_streaks", array6, 128, 256);
		return streakMaterial;
	}

	private static Material MakeOverlayMaterial(string name, Color[] pixels, int width, int height)
	{
		Shader shader = Shader.Find("Sprites/Default");
		if (shader == null)
		{
			return null;
		}
		Texture2D texture2D = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: true)
		{
			name = name,
			wrapMode = TextureWrapMode.Repeat,
			filterMode = FilterMode.Bilinear,
			hideFlags = HideFlags.HideAndDontSave
		};
		texture2D.SetPixels(pixels);
		texture2D.Apply(updateMipmaps: true);
		return new Material(shader)
		{
			name = name,
			mainTexture = texture2D,
			hideFlags = HideFlags.HideAndDontSave,
			renderQueue = 3100
		};
	}

	private void BuildEffects()
	{
		Material material = SprayMaterial();
		if (!(material == null))
		{
			float height = fall.Height;
			float num = fall.HalfWidth * 2f;
			float num2 = Mathf.Sqrt(2f * Mathf.Max(1f, height) / 9.81f);
			ParticleSystem particleSystem = NewParticles("spray", fall.Lip + along * 0.3f, Quaternion.LookRotation((along - Vector3.up * 0.4f).normalized, Vector3.up), material, ParticleSystemRenderMode.Billboard);
			ParticleSystem.MainModule main = particleSystem.main;
			main.startLifetime = new ParticleSystem.MinMaxCurve(num2 * 0.7f, num2 * 1.1f);
			main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.2f);
			main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.2f);
			main.gravityModifier = 0.75f;
			main.startColor = new Color(1f, 1f, 1f, 0.3f);
			main.maxParticles = 300;
			ParticleSystem.ShapeModule shape = particleSystem.shape;
			shape.shapeType = ParticleSystemShapeType.Box;
			shape.scale = new Vector3(num, 0.2f, 0.2f);
			ParticleSystem.EmissionModule emission = particleSystem.emission;
			emission.rateOverTime = Mathf.Clamp(num * 5f + height * 1.5f, 10f, 80f);
			Grow(particleSystem, 0.6f, 2.2f);
			Fade(particleSystem, 0.1f, 0.7f);
			float num3 = Mathf.Clamp(1.2f + height * 0.12f, 1.2f, 4f);
			ParticleSystem particleSystem2 = NewParticles("mist", fall.Foot + Vector3.up * 0.3f, Quaternion.Euler(90f, 0f, 0f), material, ParticleSystemRenderMode.Billboard);
			ParticleSystem.MainModule main2 = particleSystem2.main;
			main2.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 3f);
			main2.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
			main2.startSize = new ParticleSystem.MinMaxCurve(num3 * 0.6f, num3);
			main2.gravityModifier = -0.02f;
			main2.startColor = new Color(1f, 1f, 1f, Mathf.Clamp(0.06f + height * 0.003f, 0.06f, 0.14f));
			main2.maxParticles = 40;
			ParticleSystem.ShapeModule shape2 = particleSystem2.shape;
			shape2.shapeType = ParticleSystemShapeType.Circle;
			shape2.radius = Mathf.Max(0.5f, fall.HalfWidth * 0.7f);
			ParticleSystem.EmissionModule emission2 = particleSystem2.emission;
			emission2.rateOverTime = Mathf.Clamp(1.5f + height * 0.2f, 1.5f, 8f);
			Drift(particleSystem2, along * 0.4f + Vector3.up * 0.3f);
			Grow(particleSystem2, 0.7f, 1.4f);
			Fade(particleSystem2, 0.2f, 0.6f);
			poolFoam = NewParticles("foam", fall.Foot + Vector3.up * 0.05f, Quaternion.LookRotation(along, Vector3.up), material, ParticleSystemRenderMode.HorizontalBillboard);
			ParticleSystem.MainModule main3 = poolFoam.main;
			main3.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4f);
			main3.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
			main3.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.8f);
			main3.startRotation = new ParticleSystem.MinMaxCurve(0f, (float)Math.PI * 2f);
			main3.startColor = new Color(1f, 1f, 1f, LandscapeSettings.riverFallPoolFoam.Value);
			poolFoamOpacity = LandscapeSettings.riverFallPoolFoam.Value;
			main3.maxParticles = 220;
			ParticleSystem.ShapeModule shape3 = poolFoam.shape;
			shape3.shapeType = ParticleSystemShapeType.Box;
			shape3.scale = new Vector3(topHalfWidth * 2.1f, 0.01f, 2f);
			ParticleSystem.EmissionModule emission3 = poolFoam.emission;
			emission3.rateOverTime = Mathf.Clamp(topHalfWidth * 6f + height, 15f, 60f);
			Drift(poolFoam, along * 0.7f);
			Grow(poolFoam, 0.6f, 1.8f);
			Fade(poolFoam, 0.15f, 0.55f);
			ParticleSystem particleSystem3 = NewParticles("splash", fall.Foot + Vector3.up * 0.1f, Quaternion.Euler(-90f, 0f, 0f), material, ParticleSystemRenderMode.Billboard);
			ParticleSystem.MainModule main4 = particleSystem3.main;
			main4.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
			main4.startSpeed = new ParticleSystem.MinMaxCurve(1.5f + height * 0.08f, 3f + height * 0.15f);
			main4.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.3f);
			main4.startRotation = new ParticleSystem.MinMaxCurve(0f, (float)Math.PI * 2f);
			main4.gravityModifier = 0.9f;
			main4.startColor = new Color(1f, 1f, 1f, 0.55f);
			main4.maxParticles = 200;
			ParticleSystem.ShapeModule shape4 = particleSystem3.shape;
			shape4.shapeType = ParticleSystemShapeType.Cone;
			shape4.angle = 35f;
			shape4.radius = Mathf.Max(0.5f, fall.HalfWidth * 0.7f);
			ParticleSystem.EmissionModule emission4 = particleSystem3.emission;
			emission4.rateOverTime = Mathf.Clamp(num * 4f + height * 2f, 12f, 70f);
			Grow(particleSystem3, 0.7f, 1.5f);
			Fade(particleSystem3, 0.05f, 0.5f);
			float num4 = Mathf.Min(6f, 2f + height * 0.3f);
			float num5 = Mathf.Clamp(1f + height * 0.05f, 1f, 2.5f);
			Vector3 position = fall.Lip - along * (num4 * 0.5f + num5 * 2f * 0.8f) + Vector3.up * 0.05f;
			ParticleSystem particleSystem4 = NewParticles("rapids", position, Quaternion.LookRotation(along, Vector3.up), material, ParticleSystemRenderMode.HorizontalBillboard);
			ParticleSystem.MainModule main5 = particleSystem4.main;
			main5.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2f);
			main5.startSpeed = 0f;
			main5.startSize = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
			main5.startRotation = new ParticleSystem.MinMaxCurve(0f, (float)Math.PI * 2f);
			main5.startColor = new Color(1f, 1f, 1f, 0.45f);
			main5.maxParticles = 150;
			ParticleSystem.ShapeModule shape5 = particleSystem4.shape;
			shape5.shapeType = ParticleSystemShapeType.Box;
			shape5.scale = new Vector3(num * 0.9f, 0.01f, num4);
			ParticleSystem.EmissionModule emission5 = particleSystem4.emission;
			emission5.rateOverTime = Mathf.Clamp(num * num4 * 0.6f, 6f, 40f);
			Drift(particleSystem4, along * num5);
			Grow(particleSystem4, 0.8f, 1.3f);
			Fade(particleSystem4, 0.2f, 0.7f);
		}
	}

	private ParticleSystem NewParticles(string name, Vector3 position, Quaternion rotation, Material material, ParticleSystemRenderMode mode)
	{
		GameObject obj = new GameObject(name);
		obj.SetActive(value: false);
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		obj.transform.position = position;
		obj.transform.rotation = rotation;
		ParticleSystem particleSystem = obj.AddComponent<ParticleSystem>();
		ParticleSystem.MainModule main = particleSystem.main;
		main.loop = true;
		main.playOnAwake = true;
		main.duration = 5f;
		main.prewarm = true;
		main.simulationSpace = ParticleSystemSimulationSpace.World;
		main.scalingMode = ParticleSystemScalingMode.Hierarchy;
		ParticleSystemRenderer component = obj.GetComponent<ParticleSystemRenderer>();
		component.sharedMaterial = material;
		component.renderMode = mode;
		component.shadowCastingMode = ShadowCastingMode.Off;
		component.receiveShadows = false;
		component.maxParticleSize = 1.5f;
		component.sortingFudge = -50f;
		obj.SetActive(value: true);
		particles.Add(particleSystem);
		return particleSystem;
	}

	private static void Grow(ParticleSystem system, float from, float to)
	{
		ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = system.sizeOverLifetime;
		sizeOverLifetime.enabled = true;
		sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, from, 1f, to));
	}

	private static void Fade(ParticleSystem system, float inUntil, float outFrom)
	{
		Gradient gradient = new Gradient();
		gradient.SetKeys(new GradientColorKey[2]
		{
			new GradientColorKey(Color.white, 0f),
			new GradientColorKey(Color.white, 1f)
		}, new GradientAlphaKey[4]
		{
			new GradientAlphaKey(0f, 0f),
			new GradientAlphaKey(1f, inUntil),
			new GradientAlphaKey(1f, outFrom),
			new GradientAlphaKey(0f, 1f)
		});
		ParticleSystem.ColorOverLifetimeModule colorOverLifetime = system.colorOverLifetime;
		colorOverLifetime.enabled = true;
		colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);
	}

	private static void Drift(ParticleSystem system, Vector3 velocity)
	{
		ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = system.velocityOverLifetime;
		velocityOverLifetime.enabled = true;
		velocityOverLifetime.space = ParticleSystemSimulationSpace.World;
		velocityOverLifetime.x = new ParticleSystem.MinMaxCurve(velocity.x);
		velocityOverLifetime.y = new ParticleSystem.MinMaxCurve(velocity.y);
		velocityOverLifetime.z = new ParticleSystem.MinMaxCurve(velocity.z);
	}

	private static Material SprayMaterial()
	{
		if (sprayChecked)
		{
			return sprayMaterial;
		}
		sprayChecked = true;
		GameObject prefab = PrefabManager.Cache.GetPrefab<GameObject>("fx_WaterImpact_Big");
		ParticleSystemRenderer particleSystemRenderer = ((prefab != null) ? prefab.GetComponentInChildren<ParticleSystemRenderer>(includeInactive: true) : null);
		sprayMaterial = ((particleSystemRenderer != null) ? particleSystemRenderer.sharedMaterial : null);
		if (sprayMaterial == null)
		{
			AllInOnePlugin.Log.LogWarning("[MyDirtyHoe] Could not find the water spray material; waterfalls will have no spray, mist or foam.");
		}
		return sprayMaterial;
	}

	private void BuildSound()
	{
		AudioClip audioClip = Clip((fall.Height >= 8f) ? "waterfall_big.wav" : "waterfall_small.wav");
		if (!(audioClip == null))
		{
			AudioSource audioSource = base.gameObject.AddComponent<AudioSource>();
			audioSource.clip = audioClip;
			audioSource.loop = true;
			audioSource.spatialBlend = 1f;
			audioSource.dopplerLevel = 0f;
			audioSource.rolloffMode = AudioRolloffMode.Linear;
			audioSource.minDistance = 4f + fall.Height * 0.5f;
			audioSource.maxDistance = 30f + fall.Height * 3f;
			audioSource.volume = Mathf.Clamp(0.4f + fall.Height * 0.04f, 0.4f, 1f);
			if (AudioMan.instance != null)
			{
				audioSource.outputAudioMixerGroup = AudioMan.instance.m_ambientMixer;
			}
			audioSource.time = UnityEngine.Random.Range(0f, audioClip.length);
			audioSource.Play();
		}
	}

	private void Update()
	{
		if (fall != null)
		{
			if (Time.time >= nextRangeCheck)
			{
				nextRangeCheck = Time.time + 0.5f;
				Camera mainCamera = Utils.GetMainCamera();
				bool effects = mainCamera != null && Vector3.Distance(mainCamera.transform.position, base.transform.position) < 150f + fall.Height;
				SetEffects(effects);
				TintStreaks();
				UpdatePoolFoam();
			}
			if (effectsOn)
			{
				ScrollStreaks();
			}
		}
	}

	private void UpdatePoolFoam()
	{
		float value = LandscapeSettings.riverFallPoolFoam.Value;
		if (!(poolFoam == null) && !Mathf.Approximately(value, poolFoamOpacity))
		{
			poolFoamOpacity = value;
			ParticleSystem.MainModule main = poolFoam.main;
			main.startColor = new Color(1f, 1f, 1f, value);
			ParticleSystem.EmissionModule emission = poolFoam.emission;
			emission.enabled = value > 0f;
		}
	}

	private void SetEffects(bool on)
	{
		if (on == effectsOn)
		{
			return;
		}
		effectsOn = on;
		foreach (ParticleSystem particle in particles)
		{
			if (!(particle == null))
			{
				if (on)
				{
					particle.Play(withChildren: true);
				}
				else
				{
					particle.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
				}
			}
		}
	}

	private void ScrollStreaks()
	{
		foreach (Overlay overlay in overlays)
		{
			overlay.Scroll = (overlay.Scroll + Time.deltaTime * overlay.Speed) % 1f;
			for (int i = 0; i < overlay.Uvs.Length; i++)
			{
				overlay.Uvs[i] = new Vector2(overlay.BaseUvs[i].x, overlay.BaseUvs[i].y - overlay.Scroll);
			}
			overlay.Mesh.uv = overlay.Uvs;
		}
	}

	private static void TintStreaks()
	{
		Color ambientLight = RenderSettings.ambientLight;
		float t = Mathf.Clamp01(Mathf.Max(ambientLight.r, Mathf.Max(ambientLight.g, ambientLight.b)) * 1.6f);
		Color color = Color.Lerp(new Color(0.22f, 0.25f, 0.3f, 1f), Color.white, t);
		if (bandMaterial != null)
		{
			bandMaterial.color = color;
		}
		if (streakMaterial != null)
		{
			streakMaterial.color = color;
		}
	}

	private static AudioClip Clip(string name)
	{
		if (Clips.TryGetValue(name, out var value))
		{
			return value;
		}
		AudioClip audioClip = null;
		try
		{
			audioClip = LoadWav(name);
		}
		catch (Exception ex)
		{
			AllInOnePlugin.Log.LogWarning("[MyDirtyHoe] Could not load the sound " + name + ": " + ex.Message);
		}
		Clips[name] = audioClip;
		return audioClip;
	}

	private static AudioClip LoadWav(string name)
	{
		Assembly executingAssembly = Assembly.GetExecutingAssembly();
		string text = null;
		string[] manifestResourceNames = AllInOne.CommunityPatch.PackAssets.ResourcesFor(executingAssembly);
		foreach (string text2 in manifestResourceNames)
		{
			if (text2.EndsWith(name, StringComparison.OrdinalIgnoreCase))
			{
				text = text2;
				break;
			}
		}
		if (text == null)
		{
			throw new FileNotFoundException("not embedded");
		}
		using (Stream stream = executingAssembly.GetManifestResourceStream(text))
		{
			using BinaryReader binaryReader = new BinaryReader(stream);
			if (Encoding.ASCII.GetString(binaryReader.ReadBytes(4)) != "RIFF")
			{
				throw new InvalidDataException("not a WAV file");
			}
			binaryReader.ReadInt32();
			if (Encoding.ASCII.GetString(binaryReader.ReadBytes(4)) != "WAVE")
			{
				throw new InvalidDataException("not a WAV file");
			}
			int num = 0;
			int num2 = 0;
			int num3 = 0;
			while (stream.Position + 8 <= stream.Length)
			{
				string text3 = Encoding.ASCII.GetString(binaryReader.ReadBytes(4));
				int num4 = binaryReader.ReadInt32();
				long position = stream.Position + num4 + (num4 & 1);
				if (text3 == "fmt ")
				{
					binaryReader.ReadInt16();
					num = binaryReader.ReadInt16();
					num2 = binaryReader.ReadInt32();
					binaryReader.ReadInt32();
					binaryReader.ReadInt16();
					num3 = binaryReader.ReadInt16();
				}
				else if (text3 == "data")
				{
					if (num3 != 16 || num < 1 || num2 <= 0)
					{
						throw new InvalidDataException("needs 16-bit PCM");
					}
					int num5 = num4 / 2;
					float[] array = new float[num5];
					for (int j = 0; j < num5; j++)
					{
						array[j] = (float)binaryReader.ReadInt16() / 32768f;
					}
					AudioClip audioClip = AudioClip.Create(Path.GetFileNameWithoutExtension(name), num5 / num, num, num2, stream: false);
					MethodInfo? method = typeof(AudioClip).GetMethod("SetData", new Type[2]
					{
						typeof(float[]),
						typeof(int)
					});
					if (method == null)
					{
						throw new MissingMethodException("AudioClip.SetData(float[], int)");
					}
					method.Invoke(audioClip, new object[2] { array, 0 });
					return audioClip;
				}
				stream.Position = position;
			}
		}
		throw new InvalidDataException("no sound data");
	}
}
