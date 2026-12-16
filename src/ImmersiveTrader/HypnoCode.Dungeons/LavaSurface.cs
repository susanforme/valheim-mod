using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Dungeons;

internal sealed class LavaSurface : MonoBehaviour
{
	private Mesh a;

	private Mesh b;

	private Vector2 size;

	private Light[] lamps;

	private float[] phase;

	private const float Tile = 14f;

	private const float Cell = 3f;

	private int nx;

	private int nz;

	private float[] xs;

	private float[] zs;

	private Vector3[] va;

	private Vector3[] vb;

	private Vector2[] ua;

	private Vector2[] ub;

	private float nextBubble;

	private float nextSplash;

	private float nextBlast;

	private float flashLeft;

	private float nextShape;

	private Light flash;

	internal static void Make(Transform root, Vector3 surface, Vector3 scale)
	{
		GameObject gameObject = new GameObject("Lava");
		gameObject.transform.SetParent(root, worldPositionStays: false);
		gameObject.transform.localPosition = surface;
		LavaSurface lavaSurface = gameObject.AddComponent<LavaSurface>();
		lavaSurface.size = new Vector2(scale.x, scale.z);
		lavaSurface.Build();
		GameObject gameObject2 = new GameObject("LavaKill");
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		gameObject2.transform.localPosition = new Vector3(0f, -1.2f, 0f);
		gameObject2.AddComponent<KillZone>().Half = new Vector3(scale.x / 2f, 2f, scale.z / 2f);
	}

	private static Texture2D Crust()
	{
		Texture2D texture2D = new Texture2D(128, 128, TextureFormat.RGBA32, mipChain: true)
		{
			wrapMode = TextureWrapMode.Repeat,
			name = "IT dung lava"
		};
		Color32[] array = new Color32[16384];
		for (int i = 0; i < 128; i++)
		{
			for (int j = 0; j < 128; j++)
			{
				float num = (float)j * 2f * MathF.PI / 128f;
				float num2 = (float)i * 2f * MathF.PI / 128f;
				float f = Mathf.Sin(num * 3f + Mathf.Sin(num2 * 2f) * 1.4f) + Mathf.Sin(num2 * 3f + Mathf.Sin(num * 2f + 1f) * 1.4f) + Mathf.Sin((num + num2) * 2f + 0.5f) * 0.8f;
				float num3 = Mathf.Clamp01(1f - Mathf.Abs(f) * 1.1f);
				num3 *= num3;
				Color color = new Color(0.12f, 0.03f, 0.015f);
				Color color2 = new Color(1f, 0.5f, 0.08f);
				Color color3 = new Color(1f, 0.85f, 0.4f);
				Color color4 = Color.Lerp(color, color2, num3);
				color4 = Color.Lerp(color4, color3, num3 * num3 * 0.6f);
				array[i * 128 + j] = color4;
			}
		}
		texture2D.SetPixels32(array);
		texture2D.Apply();
		return texture2D;
	}

	private static float Height(float x, float z, float t)
	{
		float num = Mathf.PerlinNoise(x * 0.045f - t * 0.17f + 40f, z * 0.045f - t * 0.08f + 17f);
		float num2 = Mathf.PerlinNoise(x * 0.14f - t * 0.45f, z * 0.14f - t * 0.2f + 91f);
		float num3 = Mathf.PerlinNoise(x * 0.42f - t * 0.9f + 7f, z * 0.42f + t * 0.3f);
		return (num - 0.5f) * 2.4f + (num2 - 0.5f) * 1.1f + (num3 - 0.5f) * 0.35f;
	}

	private Mesh Grid()
	{
		Mesh mesh = new Mesh
		{
			name = "IT dung lava"
		};
		mesh.MarkDynamic();
		int num = (nx + 1) * (nz + 1);
		mesh.vertices = new Vector3[num];
		mesh.uv = new Vector2[num];
		int[] array = new int[nx * nz * 6];
		int num2 = 0;
		for (int i = 0; i < nz; i++)
		{
			for (int j = 0; j < nx; j++)
			{
				int num3 = i * (nx + 1) + j;
				int num4 = num3 + 1;
				int num5 = num3 + nx + 1;
				int num6 = num5 + 1;
				array[num2++] = num3;
				array[num2++] = num5;
				array[num2++] = num6;
				array[num2++] = num3;
				array[num2++] = num6;
				array[num2++] = num4;
			}
		}
		mesh.triangles = array;
		mesh.bounds = new Bounds(Vector3.zero, new Vector3(size.x, 14f, size.y));
		return mesh;
	}

	private void Build()
	{
		Shader shader = Shader.Find("Sprites/Default");
		if (shader == null)
		{
			Host.Log.LogWarning("IT dung lava: no Sprites/Default shader.");
			return;
		}
		nx = Mathf.Max(2, Mathf.CeilToInt(size.x / 3f));
		nz = Mathf.Max(2, Mathf.CeilToInt(size.y / 3f));
		int num = (nx + 1) * (nz + 1);
		xs = new float[num];
		zs = new float[num];
		int i = 0;
		int num2 = 0;
		for (; i <= nz; i++)
		{
			int num3 = 0;
			while (num3 <= nx)
			{
				xs[num2] = (0f - size.x) / 2f + size.x * (float)num3 / (float)nx;
				zs[num2] = (0f - size.y) / 2f + size.y * (float)i / (float)nz;
				num3++;
				num2++;
			}
		}
		va = new Vector3[num];
		vb = new Vector3[num];
		ua = new Vector2[num];
		ub = new Vector2[num];
		flash = new GameObject("LavaFlash").AddComponent<Light>();
		flash.transform.SetParent(transform, worldPositionStays: false);
		flash.type = LightType.Point;
		flash.color = new Color(1f, 0.6f, 0.2f);
		flash.range = 40f;
		flash.intensity = 0f;
		flash.shadows = LightShadows.None;
		Material material = null;
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab("BlobLava") : null);
		if (gameObject != null)
		{
			Renderer[] componentsInChildren = gameObject.GetComponentsInChildren<Renderer>(includeInactive: true);
			for (int j = 0; j < componentsInChildren.Length; j++)
			{
				Material[] sharedMaterials = componentsInChildren[j].sharedMaterials;
				foreach (Material material2 in sharedMaterials)
				{
					if (material2 != null && material2.name.StartsWith("LavaBlob_mat", StringComparison.Ordinal))
					{
						material = material2;
						break;
					}
				}
				if (material != null)
				{
					break;
				}
			}
		}
		if (material != null)
		{
			a = Grid();
			GameObject gameObject2 = new GameObject("Layer");
			gameObject2.transform.SetParent(transform, worldPositionStays: false);
			gameObject2.AddComponent<MeshFilter>().sharedMesh = a;
			MeshRenderer meshRenderer = gameObject2.AddComponent<MeshRenderer>();
			meshRenderer.sharedMaterial = new Material(material);
			meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
			b = null;
			Shape(0f);
			AddLamps();
			return;
		}
		Texture2D mainTexture = Crust();
		a = Grid();
		b = Grid();
		KeyValuePair<Mesh, float>[] array = new KeyValuePair<Mesh, float>[2]
		{
			new KeyValuePair<Mesh, float>(a, 1f),
			new KeyValuePair<Mesh, float>(b, 0.55f)
		};
		for (int j = 0; j < array.Length; j++)
		{
			KeyValuePair<Mesh, float> keyValuePair = array[j];
			GameObject gameObject3 = new GameObject("Layer");
			gameObject3.transform.SetParent(transform, worldPositionStays: false);
			gameObject3.AddComponent<MeshFilter>().sharedMesh = keyValuePair.Key;
			MeshRenderer meshRenderer2 = gameObject3.AddComponent<MeshRenderer>();
			meshRenderer2.sharedMaterial = new Material(shader)
			{
				mainTexture = mainTexture,
				color = new Color(1f, 1f, 1f, keyValuePair.Value)
			};
			meshRenderer2.shadowCastingMode = ShadowCastingMode.Off;
		}
		AddLamps();
	}

	private void AddLamps()
	{
		List<Light> list = new List<Light>();
		for (float num = (0f - size.x) / 2f + 12f; num < size.x / 2f; num += 24f)
		{
			for (float num2 = (0f - size.y) / 2f + 12f; num2 < size.y / 2f; num2 += 24f)
			{
				Light light = new GameObject("LavaLight").AddComponent<Light>();
				light.transform.SetParent(transform, worldPositionStays: false);
				light.transform.localPosition = new Vector3(num, 3f, num2);
				light.type = LightType.Point;
				light.color = new Color(1f, 0.42f, 0.1f);
				light.range = 26f;
				light.intensity = 2.4f;
				light.shadows = LightShadows.None;
				list.Add(light);
			}
		}
		lamps = list.ToArray();
		phase = new float[lamps.Length];
		for (int i = 0; i < phase.Length; i++)
		{
			phase[i] = UnityEngine.Random.value * 6.28f;
		}
	}

	private void Burst(string effect, Vector3 around, float min, float max, float scale, float life)
	{
		float f = UnityEngine.Random.value * 6.2832f;
		float num = UnityEngine.Random.Range(min, max);
		float x = Mathf.Clamp(around.x + Mathf.Cos(f) * num, (0f - size.x) / 2f + 1f, size.x / 2f - 1f);
		float z = Mathf.Clamp(around.z + Mathf.Sin(f) * num, (0f - size.y) / 2f + 1f, size.y / 2f - 1f);
		Vector3 vector = transform.TransformPoint(new Vector3(x, Height(x, z, (b == null) ? 0f : Time.time) + 0.2f, z));
		Fx.Play(effect, vector, Quaternion.identity, life, scale);
		if (effect == "fx_lavabomb_explosion")
		{
			flash.transform.position = vector + Vector3.up * 4f;
			flashLeft = 0.5f;
		}
	}

	private void Erupt(float t)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return;
		}
		Vector3 around = transform.InverseTransformPoint(localPlayer.transform.position);
		if (!(Mathf.Abs(around.x) > size.x / 2f + 40f) && !(Mathf.Abs(around.z) > size.y / 2f + 40f))
		{
			if (t >= nextBubble)
			{
				nextBubble = t + UnityEngine.Random.Range(0.35f, 0.9f);
				Burst("fx_lavabubbling", around, 5f, 30f, 1.4f, 4f);
			}
			if (t >= nextSplash)
			{
				nextSplash = t + UnityEngine.Random.Range(1.4f, 3.2f);
				Burst((UnityEngine.Random.value < 0.5f) ? "fx_lavasplash_large" : "fx_lavasplash_medium", around, 8f, 36f, 1.7f, 5f);
			}
			if (t >= nextBlast)
			{
				nextBlast = t + UnityEngine.Random.Range(7f, 14f);
				Burst("fx_lavabomb_explosion", around, 14f, 42f, 1.6f, 6f);
			}
		}
	}

	private void Shape(float t)
	{
		for (int i = 0; i < xs.Length; i++)
		{
			float num = Height(xs[i], zs[i], t);
			va[i] = new Vector3(xs[i], num, zs[i]);
			vb[i] = new Vector3(xs[i], num + 0.08f, zs[i]);
			ua[i] = new Vector2(xs[i] / 14f + t * 0.012f, zs[i] / 14f + t * 0.006f);
			ub[i] = new Vector2(xs[i] * 0.7f / 14f - t * 0.009f + 0.37f, zs[i] * 0.7f / 14f + t * 0.015f + 0.11f);
		}
		a.vertices = va;
		a.uv = ua;
		a.RecalculateNormals();
		if (b != null)
		{
			b.vertices = vb;
			b.uv = ub;
			b.RecalculateNormals();
		}
	}

	private void Update()
	{
		if (a == null)
		{
			return;
		}
		float time = Time.time;
		if (b != null && time >= nextShape)
		{
			nextShape = time + 0.05f;
			Shape(time);
		}
		Erupt(time);
		if (flashLeft > 0f)
		{
			flashLeft -= Time.deltaTime;
			flash.intensity = Mathf.Max(0f, flashLeft) * 14f;
		}
		else if (flash.intensity > 0f)
		{
			flash.intensity = 0f;
		}
		for (int i = 0; i < lamps.Length; i++)
		{
			if (lamps[i] != null)
			{
				lamps[i].intensity = 2.4f + 0.7f * Mathf.Sin(time * 1.3f + phase[i]);
			}
		}
	}
}
