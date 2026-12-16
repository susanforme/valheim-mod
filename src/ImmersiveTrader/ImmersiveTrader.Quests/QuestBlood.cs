using System;
using System.Collections.Generic;
using SoftReferenceableAssets;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Quests;

internal static class QuestBlood
{
	internal const string StainName = "paw";

	internal const string GlowName = "blood glow";

	private const string Source = "b91998cc76519e446900c031cbc88144";

	private const int Core = 256;

	private const int Pad = 40;

	private const int Full = 336;

	private const int Grid = 8;

	private static readonly Vector3[] Spots = new Vector3[7]
	{
		new Vector3(0f, 0f, 1.25f),
		new Vector3(-0.75f, 0.35f, 0.6f),
		new Vector3(0.7f, -0.45f, 0.7f),
		new Vector3(0.55f, 0.65f, 0.45f),
		new Vector3(-0.55f, -0.7f, 0.5f),
		new Vector3(1.15f, 0.25f, 0.3f),
		new Vector3(-1.2f, -0.1f, 0.28f)
	};

	internal static readonly Color RimColour = new Color(1f, 0.19f, 0.14f);

	private static Material? material;

	private static Material? solidMaterial;

	internal static void Lay(GameObject root, bool solid = false, float lightStrength = 0.8f)
	{
		Material material = Material(solid);
		if ((bool)material)
		{
			Vector3 position = root.transform.position;
			System.Random random = new System.Random((Mathf.RoundToInt(position.x) * 73856093) ^ (Mathf.RoundToInt(position.z) * 19349663));
			Quaternion quaternion = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
			Vector3[] spots = Spots;
			for (int i = 0; i < spots.Length; i++)
			{
				Vector3 vector = spots[i];
				Vector3 vector2 = position + quaternion * new Vector3(vector.x, 0f, vector.y);
				vector2.y = Height(vector2, position.y) + 0.03f;
				GameObject gameObject = new GameObject("paw");
				gameObject.transform.SetParent(root.transform, worldPositionStays: false);
				gameObject.transform.position = vector2;
				gameObject.AddComponent<MeshFilter>().sharedMesh = Mesh(vector2, vector.z * 336f / 256f, (float)random.NextDouble() * 360f, position.y);
				MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
				meshRenderer.sharedMaterial = material;
				meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
				meshRenderer.receiveShadows = false;
			}
			GameObject gameObject2 = new GameObject("blood glow");
			gameObject2.transform.SetParent(root.transform, worldPositionStays: false);
			gameObject2.transform.position = new Vector3(position.x, Height(position, position.y) + 0.4f, position.z);
			Light light = gameObject2.AddComponent<Light>();
			light.type = LightType.Point;
			light.color = new Color(1f, 0.1f, 0.07f);
			light.range = 3.5f;
			light.intensity = lightStrength;
			light.shadows = LightShadows.None;
		}
	}

	internal static void Remove(GameObject root)
	{
		if (!root)
		{
			return;
		}
		List<GameObject> list = new List<GameObject>();
		foreach (Transform item in root.transform)
		{
			if (item.name == "paw" || item.name == "blood glow")
			{
				list.Add(item.gameObject);
			}
		}
		foreach (GameObject item2 in list)
		{
			UnityEngine.Object.Destroy(item2);
		}
	}

	private static float Height(Vector3 p, float fallback)
	{
		if (!(ZoneSystem.instance != null))
		{
			return fallback;
		}
		return Mathf.Max(QuestGroundRing.OnSnow(p.x, p.z), fallback - 3f);
	}

	private static Mesh Mesh(Vector3 at, float size, float yaw, float fallback)
	{
		Quaternion quaternion = Quaternion.Euler(0f, yaw, 0f);
		Vector3[] array = new Vector3[81];
		Vector2[] array2 = new Vector2[array.Length];
		for (int i = 0; i <= 8; i++)
		{
			for (int j = 0; j <= 8; j++)
			{
				int num = i * 9 + j;
				float num2 = (float)j / 8f;
				float num3 = (float)i / 8f;
				Vector3 vector = at + quaternion * new Vector3((num2 - 0.5f) * size, 0f, (num3 - 0.5f) * size);
				vector.y = Height(vector, fallback) + 0.03f;
				array[num] = vector - at;
				array2[num] = new Vector2(num2, num3);
			}
		}
		int[] array3 = new int[384];
		int num4 = 0;
		for (int k = 0; k < 8; k++)
		{
			for (int l = 0; l < 8; l++)
			{
				int num5 = k * 9 + l;
				array3[num4++] = num5;
				array3[num4++] = num5 + 8 + 1;
				array3[num4++] = num5 + 1;
				array3[num4++] = num5 + 1;
				array3[num4++] = num5 + 8 + 1;
				array3[num4++] = num5 + 8 + 2;
			}
		}
		Mesh mesh = new Mesh
		{
			vertices = array,
			uv = array2,
			triangles = array3
		};
		Color[] array4 = new Color[array.Length];
		for (int m = 0; m < array4.Length; m++)
		{
			array4[m] = Color.white;
		}
		mesh.colors = array4;
		mesh.RecalculateNormals();
		mesh.RecalculateBounds();
		return mesh;
	}

	private static Material? Material(bool solid = false)
	{
		if ((bool)(solid ? solidMaterial : QuestBlood.material))
		{
			if (!solid)
			{
				return QuestBlood.material;
			}
			return solidMaterial;
		}
		try
		{
			Shader shader = Shader.Find("Sprites/Default");
			if (!shader)
			{
				return null;
			}
			Material material = new Material(shader)
			{
				mainTexture = Picture(GameStain(), solid)
			};
			if (solid)
			{
				solidMaterial = material;
			}
			else
			{
				QuestBlood.material = material;
			}
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Quest blood: " + ex.Message);
		}
		if (!solid)
		{
			return QuestBlood.material;
		}
		return solidMaterial;
	}

	private static Color[] GameStain()
	{
		try
		{
			if (AssetID.TryParse("b91998cc76519e446900c031cbc88144", out AssetID result))
			{
				SoftReference<GameObject> softReference = new SoftReference<GameObject>(result);
				softReference.Load();
				GameObject asset = softReference.Asset;
				MeshRenderer meshRenderer = (asset ? asset.GetComponentInChildren<MeshRenderer>(includeInactive: true) : null);
				Texture texture = ((meshRenderer != null && (bool)meshRenderer.sharedMaterial) ? meshRenderer.sharedMaterial.mainTexture : null);
				if ((bool)texture)
				{
					return Read(texture);
				}
			}
			Plugin.Instance.LoggerGarden("Quest blood: the game's blood stain was not found; a plain blot is drawn instead.");
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Quest blood: the game's blood stain could not be read (" + ex.Message + "); a plain blot is drawn instead.");
		}
		Color[] array = new Color[65536];
		for (int i = 0; i < 256; i++)
		{
			for (int j = 0; j < 256; j++)
			{
				float num = Vector2.Distance(new Vector2(j, i), new Vector2(128f, 128f)) / 107.52f;
				float num2 = Mathf.PerlinNoise((float)j * 0.05f, (float)i * 0.05f) - 0.5f;
				array[i * 256 + j] = new Color(0.4f, 0.02f, 0.02f, Mathf.Clamp01((1f - num) * 3f + num2 * 1.6f));
			}
		}
		return array;
	}

	private static Color[] Read(Texture source)
	{
		RenderTexture temporary = RenderTexture.GetTemporary(256, 256, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
		RenderTexture active = RenderTexture.active;
		try
		{
			Graphics.Blit(source, temporary);
			RenderTexture.active = temporary;
			Texture2D texture2D = new Texture2D(256, 256, TextureFormat.RGBA32, mipChain: false);
			texture2D.ReadPixels(new Rect(0f, 0f, 256f, 256f), 0, 0);
			texture2D.Apply();
			Color[] pixels = texture2D.GetPixels();
			UnityEngine.Object.Destroy(texture2D);
			return pixels;
		}
		finally
		{
			RenderTexture.active = active;
			RenderTexture.ReleaseTemporary(temporary);
		}
	}

	private static Texture2D Picture(Color[] stain, bool solid = false)
	{
		float[] array = new float[112896];
		Color[] array2 = new Color[112896];
		for (int i = 0; i < 256; i++)
		{
			for (int j = 0; j < 256; j++)
			{
				int num = (i + 40) * 336 + j + 40;
				Color color = stain[i * 256 + j];
				array[num] = color.a;
				array2[num] = new Color(color.r * 0.95f, color.g * 0.95f, color.b * 0.95f, 1f);
			}
		}
		float[] array3 = new float[array.Length];
		for (int k = 0; k < array.Length; k++)
		{
			array3[k] = ((array[k] > 0.28f) ? 1f : 0f);
		}
		array3 = Blur(array3, 3);
		for (int l = 0; l < array3.Length; l++)
		{
			array3[l] = ((array3[l] > 0.27f) ? 1f : 0f);
		}
		if (solid)
		{
			Color a = new Color(0.38f, 0.02f, 0.02f);
			for (int m = 0; m < array.Length; m++)
			{
				if (!(array3[m] < 1f))
				{
					array2[m] = Color.Lerp(a, array2[m], Mathf.Clamp01(array[m]));
					array2[m].a = 1f;
					array[m] = 1f;
				}
			}
		}
		float[] array4 = Grow(array3, 3);
		float[] array5 = new float[array.Length];
		for (int n = 0; n < array5.Length; n++)
		{
			array5[n] = Mathf.Clamp01(array4[n] - array3[n]);
		}
		array5 = Blur(array5, 1);
		float[] array6 = Blur(array4, 16);
		float[] array7 = Blur(array5, 5);
		Color[] array8 = new Color[array.Length];
		Color rimColour = RimColour;
		Color color2 = new Color(0.82f, 0.06f, 0.03f);
		for (int num2 = 0; num2 < array8.Length; num2++)
		{
			Color under = color2;
			float underAlpha = Mathf.Clamp01(array6[num2] * 0.45f + array7[num2] * 0.6f);
			Over(ref under, ref underAlpha, array2[num2], array[num2]);
			Over(ref under, ref underAlpha, rimColour, Mathf.Clamp01(array5[num2] * 1.4f));
			array8[num2] = new Color(under.r, under.g, under.b, underAlpha);
		}
		Texture2D texture2D = new Texture2D(336, 336, TextureFormat.RGBA32, mipChain: true);
		texture2D.wrapMode = TextureWrapMode.Clamp;
		texture2D.SetPixels(array8);
		texture2D.Apply(updateMipmaps: true);
		return texture2D;
	}

	private static void Over(ref Color under, ref float underAlpha, Color top, float topAlpha)
	{
		float num = topAlpha + underAlpha * (1f - topAlpha);
		if (num > 0.0001f)
		{
			float t = topAlpha / num;
			under = new Color(Mathf.Lerp(under.r, top.r, t), Mathf.Lerp(under.g, top.g, t), Mathf.Lerp(under.b, top.b, t));
		}
		underAlpha = num;
	}

	private static float[] Blur(float[] from, int radius)
	{
		float[] array = (float[])from.Clone();
		float[] array2 = new float[array.Length];
		for (int i = 0; i < 3; i++)
		{
			for (int j = 0; j < 336; j++)
			{
				for (int k = 0; k < 336; k++)
				{
					float num = 0f;
					for (int l = -radius; l <= radius; l++)
					{
						num += array[j * 336 + Mathf.Clamp(k + l, 0, 335)];
					}
					array2[j * 336 + k] = num / (float)(radius * 2 + 1);
				}
			}
			for (int m = 0; m < 336; m++)
			{
				for (int n = 0; n < 336; n++)
				{
					float num2 = 0f;
					for (int num3 = -radius; num3 <= radius; num3++)
					{
						num2 += array2[Mathf.Clamp(m + num3, 0, 335) * 336 + n];
					}
					array[m * 336 + n] = num2 / (float)(radius * 2 + 1);
				}
			}
		}
		return array;
	}

	private static float[] Grow(float[] from, int radius)
	{
		float[] array = new float[from.Length];
		for (int i = 0; i < 336; i++)
		{
			for (int j = 0; j < 336; j++)
			{
				float num = 0f;
				for (int k = -radius; k <= radius; k++)
				{
					if (!(num < 1f))
					{
						break;
					}
					for (int l = -radius; l <= radius; l++)
					{
						if (l * l + k * k <= radius * radius + 1)
						{
							float num2 = from[Mathf.Clamp(i + k, 0, 335) * 336 + Mathf.Clamp(j + l, 0, 335)];
							if (num2 > num)
							{
								num = num2;
							}
						}
					}
				}
				array[i * 336 + j] = num;
			}
		}
		return array;
	}
}
