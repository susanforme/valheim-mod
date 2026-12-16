using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Sea;

internal sealed class Land
{
	internal readonly LandStyle Style;

	internal readonly float Radius;

	internal readonly float FlatRadius;

	internal readonly float Top;

	internal readonly float Relief;

	internal bool Road;

	internal float DirtRadius;

	internal YardShape Yard;

	internal SeaPieces.TerrainGrid Snap;

	internal bool Frozen;

	private const float RoadHalf = 2.6f;

	private readonly float[] phase = new float[4];

	private MeshRenderer drawn;

	private static readonly List<Land> loaded = new List<Land>();

	private static string mode = "terrain";

	private readonly float ox;

	private readonly float oz;

	private static Texture2D blank;

	private Texture2D maskTexture;

	private bool lacksTerrain;

	private float nextTry;

	private static Material underMaterial;

	private static bool ShaderLogged;

	private static bool NoTerrainLogged;

	internal float MaxShore
	{
		get
		{
			if (Yard == null)
			{
				return Radius * 1.25f;
			}
			return 75f;
		}
	}

	internal Land(System.Random rng, LandStyle style, float radius, float flatRadius, float top, float relief)
	{
		Style = style;
		Radius = radius;
		FlatRadius = flatRadius;
		Top = top;
		Relief = relief;
		for (int i = 0; i < phase.Length; i++)
		{
			phase[i] = (float)rng.NextDouble() * 6.283f;
		}
		ox = (float)rng.NextDouble() * 500f;
		oz = (float)rng.NextDouble() * 500f;
	}

	internal Land(int site, YardShape yard, float top, float relief)
	{
		Style = LandStyle.Meadows;
		Radius = yard.Disc;
		FlatRadius = yard.HillFrom;
		Top = top;
		Relief = relief;
		Yard = yard;
		System.Random random = new System.Random(site * 7919 + 1301);
		for (int i = 0; i < phase.Length; i++)
		{
			phase[i] = (float)random.NextDouble() * 6.283f;
		}
		ox = (float)random.NextDouble() * 500f;
		oz = (float)random.NextDouble() * 500f;
	}

	internal float Shore(float angle)
	{
		if (Yard != null)
		{
			return YardShore(angle);
		}
		return Radius * (1f + 0.13f * Mathf.Sin(3f * angle + phase[0]) + 0.07f * Mathf.Sin(5f * angle + phase[1]) + 0.035f * Mathf.Sin(9f * angle + phase[2]));
	}

	private static float Smooth(float u)
	{
		u = Mathf.Clamp01(u);
		return u * u * (3f - 2f * u);
	}

	internal float YardDistance(float x, float z)
	{
		YardShape yard = Yard;
		float num = Mathf.Sqrt(x * x + z * z) - yard.Disc;
		if (!yard.Box)
		{
			return num;
		}
		float num2 = (yard.BoxFrom + yard.BoxTo) * 0.5f;
		float num3 = (yard.BoxTo - yard.BoxFrom) * 0.5f;
		float a = Mathf.Abs(x) - (yard.BoxHalf - yard.Corner);
		float num4 = Mathf.Abs(z - num2) - (num3 - yard.Corner);
		float num5 = Mathf.Max(a, 0f);
		float num6 = Mathf.Max(num4, 0f);
		float num7 = Mathf.Sqrt(num5 * num5 + num6 * num6) + Mathf.Min(Mathf.Max(a, num4), 0f) - yard.Corner;
		float num8 = Mathf.Max(14f - Mathf.Abs(num - num7), 0f) / 14f;
		return Mathf.Min(num, num7) - num8 * num8 * 14f * 0.25f;
	}

	private static float Noise(float a, float b)
	{
		return DUtils.PerlinNoise((double)(a + 1000f), (double)(b + 1000f));
	}

	internal float ShoreDistance(float x, float z)
	{
		return YardDistance(x, z) + (Noise(x * 0.045f + ox, z * 0.045f + oz) - 0.5f) * 4f;
	}

	internal float PavedWeight(float x, float z)
	{
		if (Yard == null || !Yard.PavedRoad)
		{
			return 0f;
		}
		return Mathf.Max(YardRoadWeight(x, z), YardPlazaWeight(x, z));
	}

	internal bool NoPlants(float x, float z)
	{
		YardShape yard = Yard;
		if (Frozen)
		{
			return true;
		}
		float num = ((yard.PlantFree >= 0f) ? yard.PlantFree : (yard.HillFrom + 10f));
		if (x * x + z * z < num * num)
		{
			return true;
		}
		if (yard.PavedRoad && z > yard.RoadFrom - 3f && z < yard.PlazaZ + yard.PlazaHalfZ + 3f && Mathf.Abs(x - yard.RoadX(z)) < 7f)
		{
			return true;
		}
		if (yard.PavedRoad && Mathf.Abs(x) < yard.PlazaHalfX + 3f && Mathf.Abs(z - yard.PlazaZ) < yard.PlazaHalfZ + 3f)
		{
			return true;
		}
		foreach (YardShape.Plot plot in yard.Plots)
		{
			float num2 = x - plot.X;
			float num3 = z - plot.Z;
			if (num2 * num2 + num3 * num3 < (plot.R + 3f) * (plot.R + 3f))
			{
				return true;
			}
		}
		if (yard.UsePad && Mathf.Abs(x) < yard.PadHalfX + 4f)
		{
			return Mathf.Abs(z - yard.PadZ) < yard.PadHalfZ + 3f;
		}
		return false;
	}

	private float YardShore(float angle)
	{
		float num = Mathf.Cos(angle);
		float num2 = Mathf.Sin(angle);
		float num3 = 0f;
		for (float num4 = 2f; num4 <= 160f; num4 += 2f)
		{
			if (YardDistance(num * num4, num2 * num4) > 0f)
			{
				float num5 = num3;
				float num6 = num4;
				for (int i = 0; i < 6; i++)
				{
					float num7 = (num5 + num6) * 0.5f;
					if (YardDistance(num * num7, num2 * num7) > 0f)
					{
						num6 = num7;
					}
					else
					{
						num5 = num7;
					}
				}
				return num5;
			}
			num3 = num4;
		}
		return 160f;
	}

	internal float YardRoadWeight(float x, float z)
	{
		YardShape yard = Yard;
		float num = Smooth((z - (yard.RoadFrom - 1f)) / 2f) * (1f - Smooth((z - (yard.PlazaZ - yard.PlazaHalfZ + 1f)) / 2f));
		if (num <= 0f)
		{
			return 0f;
		}
		return num * (1f - Smooth((Mathf.Abs(x - yard.RoadX(z)) - yard.RoadHalf) / 3.5f));
	}

	internal float YardPlazaWeight(float x, float z)
	{
		YardShape yard = Yard;
		return (1f - Smooth((Mathf.Abs(x) - yard.PlazaHalfX) / 1.5f)) * (1f - Smooth((Mathf.Abs(z - yard.PlazaZ) - yard.PlazaHalfZ) / 1.5f));
	}

	private float YardHeight(float x, float z)
	{
		YardShape yard = Yard;
		float num = Mathf.Sqrt(x * x + z * z);
		if (num <= yard.HillFrom)
		{
			return Top;
		}
		float num2 = ShoreDistance(x, z);
		if (num2 > 0f)
		{
			return yard.ShelfBase - Mathf.Min(num2 * 0.6f, 12f);
		}
		float num3 = 0f - num2;
		float num4 = yard.Inland * Smooth(num3 / yard.BeachWidth);
		if (Relief > 0f)
		{
			float num5 = Smooth((num3 - 3f) / 6f);
			num4 += (Noise(x * 0.085f + ox, z * 0.085f + oz) - 0.5f) * 2f * Relief * num5;
			if (Relief >= 1.5f)
			{
				num4 += (Noise(x * 0.03f + ox + 77f, z * 0.03f + oz + 77f) - 0.5f) * 2f * Relief * 0.9f * num5;
			}
			if (num3 > 2f)
			{
				num4 = Mathf.Max(num4, (num3 > 8f && Relief >= 1.5f) ? 2.2f : 0.35f);
			}
		}
		num4 = Mathf.Lerp(num4, Top, 1f - Smooth((num - yard.HillFrom) / yard.HillSlope));
		if (yard.UsePad)
		{
			float num6 = (1f - Smooth((Mathf.Abs(x) - yard.PadHalfX) / 6f)) * (1f - Smooth((Mathf.Abs(z - yard.PadZ) - yard.PadHalfZ) / 6f));
			if (num6 > 0f)
			{
				num4 = Mathf.Lerp(num4, yard.PadHeight * Smooth(num3 / yard.BeachWidth), num6);
			}
		}
		foreach (YardShape.Plot plot in yard.Plots)
		{
			float num7 = x - plot.X;
			float num8 = z - plot.Z;
			float num9 = 1f - Smooth((Mathf.Sqrt(num7 * num7 + num8 * num8) - plot.R) / 5f);
			if (num9 > 0f)
			{
				num4 = Mathf.Lerp(num4, plot.H, num9 * Smooth(num3 / 3f));
			}
		}
		float num10 = (yard.PavedRoad ? YardRoadWeight(x, z) : 0f);
		if (num10 > 0f)
		{
			float b = Mathf.Lerp(Top, yard.PadHeight, Smooth((z - yard.HillFrom) / 6f));
			num4 = Mathf.Lerp(num4, b, num10);
		}
		return num4;
	}

	internal float Height(float x, float z)
	{
		if (Yard != null)
		{
			if (Snap != null && Snap.TryGet(x, z, out var value))
			{
				return value;
			}
			return YardHeight(x, z);
		}
		float num = Mathf.Sqrt(x * x + z * z);
		float num2 = Shore(Mathf.Atan2(z, x));
		float num3 = num / num2;
		float num4 = FlatRadius / num2;
		if (num3 <= num4)
		{
			return Top;
		}
		float num5 = (Road ? RoadWeight(x, z) : 0f);
		if (num5 > 0f)
		{
			float num6 = Shore(MathF.PI / 2f);
			float t = Mathf.Clamp01((num6 - z) / Mathf.Max(1f, num6 - FlatRadius));
			float b = Mathf.Lerp(0.3f, Top, t);
			return Mathf.Lerp(Terrain(x, z, num3, num4), b, num5);
		}
		return Terrain(x, z, num3, num4);
	}

	private float RoadX(float z)
	{
		return 5f * Mathf.Sin((z - FlatRadius) / 11f);
	}

	private float RoadWeight(float x, float z)
	{
		float num = Shore(MathF.PI / 2f);
		if (z < FlatRadius - 1f || z > num + 3f)
		{
			return 0f;
		}
		return 1f - Smooth((Mathf.Abs(x - RoadX(z)) - 2.6f) / 3.5f);
	}

	private float Terrain(float x, float z, float t, float flat)
	{
		if (t <= 1f)
		{
			float u = (t - flat) / (1f - flat);
			float num = Mathf.Lerp(Top, 0f, Smooth(u));
			if (Relief > 0f)
			{
				float num2 = Smooth((t - flat) / 0.18f) * Smooth((0.96f - t) / 0.18f);
				num += (Mathf.PerlinNoise(x * 0.085f + ox, z * 0.085f + oz) - 0.5f) * 2f * Relief * num2;
				if (t < 0.97f)
				{
					num = Mathf.Max(num, 0.35f);
				}
			}
			return num;
		}
		return Mathf.Max((0f - (t - 1f)) * 24f, -12f);
	}

	internal float Slope(float x, float z)
	{
		float num = Height(x + 1f, z) - Height(x - 1f, z);
		float num2 = Height(x, z + 1f) - Height(x, z - 1f);
		return Mathf.Sqrt(num * num + num2 * num2) * 0.5f;
	}

	private static Heightmap.Biome BiomeOf(LandStyle style)
	{
		return style switch
		{
			LandStyle.BlackForest => Heightmap.Biome.BlackForest,
			LandStyle.Swamp => Heightmap.Biome.Swamp,
			LandStyle.Mountain => Heightmap.Biome.Mountain,
			LandStyle.Plains => Heightmap.Biome.Plains,
			LandStyle.Mistlands => Heightmap.Biome.Mistlands,
			_ => Heightmap.Biome.Meadows,
		};
	}

	private static FootStep.GroundMaterial StepsOf(LandStyle style)
	{
		return style switch
		{
			LandStyle.Mountain => FootStep.GroundMaterial.Snow,
			LandStyle.Swamp => FootStep.GroundMaterial.Mud,
			_ => FootStep.GroundMaterial.Grass,
		};
	}

	private static Material TerrainMaterial()
	{
		foreach (Heightmap allHeightmap in Heightmap.GetAllHeightmaps())
		{
			if (allHeightmap != null && allHeightmap.m_material != null)
			{
				return allHeightmap.m_material;
			}
		}
		return null;
	}

	internal GameObject Build(Transform root)
	{
		float num = MaxShore * 1.3f;
		float num2 = Mathf.Max(1.5f, num * 2f / 140f);
		int num3 = Mathf.CeilToInt(num * 2f / num2) + 1;
		Vector3[] array = new Vector3[num3 * num3];
		Color32[] array2 = new Color32[num3 * num3];
		Vector2[] array3 = new Vector2[num3 * num3];
		Color32 biomeColor = Heightmap.GetBiomeColor(BiomeOf(Style));
		for (int i = 0; i < num3; i++)
		{
			for (int j = 0; j < num3; j++)
			{
				float x = 0f - num + (float)j * num2;
				float z = 0f - num + (float)i * num2;
				array[i * num3 + j] = new Vector3(x, Height(x, z), z);
				array2[i * num3 + j] = biomeColor;
				array3[i * num3 + j] = new Vector2((float)j / (float)(num3 - 1), (float)i / (float)(num3 - 1));
			}
		}
		int[] array4 = new int[(num3 - 1) * (num3 - 1) * 6];
		int num4 = 0;
		for (int k = 0; k < num3 - 1; k++)
		{
			for (int l = 0; l < num3 - 1; l++)
			{
				int num5 = k * num3 + l;
				int num6 = k * num3 + l + 1;
				int num7 = (k + 1) * num3 + l + 1;
				int num8 = (k + 1) * num3 + l;
				array4[num4++] = num5;
				array4[num4++] = num8;
				array4[num4++] = num6;
				array4[num4++] = num6;
				array4[num4++] = num8;
				array4[num4++] = num7;
			}
		}
		Mesh mesh = new Mesh
		{
			name = "SeaIsland " + Style
		};
		mesh.indexFormat = ((array.Length > 60000) ? IndexFormat.UInt32 : IndexFormat.UInt16);
		mesh.vertices = array;
		mesh.colors32 = array2;
		mesh.uv = array3;
		mesh.triangles = array4;
		mesh.RecalculateNormals();
		mesh.RecalculateTangents();
		mesh.RecalculateBounds();
		GameObject gameObject = new GameObject("Ground");
		gameObject.transform.SetParent(root, worldPositionStays: false);
		int num9 = LayerMask.NameToLayer("static_solid");
		if (num9 >= 0)
		{
			gameObject.layer = num9;
		}
		gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
		MeshRenderer meshRenderer = (drawn = gameObject.AddComponent<MeshRenderer>());
		meshRenderer.shadowCastingMode = ShadowCastingMode.On;
		meshRenderer.receiveShadows = true;
		meshRenderer.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
		maskTexture = PaintMask(num);
		Draw();
		loaded.Add(this);
		gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
		gameObject.AddComponent<FootStepCollider>().m_material = StepsOf(Style);
		return gameObject;
	}

	internal void Tick()
	{
		if (lacksTerrain && !(drawn == null) && !(Time.time < nextTry))
		{
			nextTry = Time.time + 3f;
			if (TerrainMaterial() != null)
			{
				Draw();
			}
		}
	}

	private Texture2D PaintMask(float half)
	{
		int num = Mathf.Clamp(Mathf.CeilToInt(half * 2f / 1.1f), 64, 256);
		Texture2D texture2D = new Texture2D(num, num, TextureFormat.RGBA32, mipChain: false)
		{
			name = "SeaIslandPaint",
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Bilinear
		};
		Color[] array = new Color[num * num];
		Color color = new Color(0f, 0f, 0f, 1f);
		for (int i = 0; i < num; i++)
		{
			for (int j = 0; j < num; j++)
			{
				float num2 = 0f - half + (float)j / (float)(num - 1) * half * 2f;
				float num3 = 0f - half + (float)i / (float)(num - 1) * half * 2f;
				Color color2 = color;
				if (DirtRadius > 0f)
				{
					float num4 = Mathf.Sqrt(num2 * num2 + num3 * num3);
					color2 = Color.Lerp(color2, new Color(1f, 0f, 0f, 1f), 1f - Smooth((num4 - DirtRadius * 0.55f) / (DirtRadius * 0.5f)));
				}
				if (Yard != null)
				{
					float num5 = Mathf.Max(YardRoadWeight(num2, num3), YardPlazaWeight(num2, num3));
					if (num5 > 0f)
					{
						color2 = Color.Lerp(color2, new Color(0f, 0f, 1f, 1f), Smooth(num5 * 1.4f));
					}
				}
				else if (Road)
				{
					float num6 = RoadWeight(num2, num3);
					if (num6 > 0f)
					{
						color2 = Color.Lerp(color2, new Color(0f, 0f, 1f, 1f), Smooth(num6 * 1.4f));
					}
				}
				array[i * num + j] = color2;
			}
		}
		texture2D.SetPixels(array);
		texture2D.Apply();
		return texture2D;
	}

	private static float LodHideDistance()
	{
		try
		{
			MethodInfo method = typeof(Heightmap).GetMethod("GetLodHideDistance", BindingFlags.Static | BindingFlags.NonPublic);
			if (method != null && ZNet.instance != null && ZoneSystem.instance != null)
			{
				return (float)method.Invoke(null, null);
			}
		}
		catch (Exception)
		{
		}
		return 128f;
	}

	private void Draw()
	{
		if (drawn == null)
		{
			return;
		}
		bool flag = mode == "plain";
		Material material = (flag ? null : GroundMaterial(maskTexture));
		lacksTerrain = !flag && material == null;
		if (flag)
		{
			Material material2 = UnderMaterial();
			drawn.sharedMaterial = material2;
			drawn.enabled = material2 != null;
			return;
		}
		drawn.enabled = material != null;
		if (material != null)
		{
			drawn.sharedMaterial = material;
			MaterialPropertyBlock materialPropertyBlock = new MaterialPropertyBlock();
			drawn.GetPropertyBlock(materialPropertyBlock);
			materialPropertyBlock.SetFloat("_LodHideDistance", LodHideDistance());
			drawn.SetPropertyBlock(materialPropertyBlock);
		}
	}

	private static Material UnderMaterial()
	{
		if (underMaterial != null)
		{
			return underMaterial;
		}
		try
		{
			Material material = null;
			ZNetScene instance = ZNetScene.instance;
			GameObject gameObject = ((instance != null) ? instance.GetPrefab("wood_floor") : null);
			MeshRenderer meshRenderer = ((gameObject != null) ? gameObject.GetComponentInChildren<MeshRenderer>(includeInactive: true) : null);
			if (meshRenderer != null && meshRenderer.sharedMaterial != null)
			{
				material = meshRenderer.sharedMaterial;
			}
			Texture texture = null;
			Material material2 = TerrainMaterial();
			if (material2 != null && material2.HasProperty("_MainTex"))
			{
				texture = material2.GetTexture("_MainTex");
			}
			Material material3 = null;
			if (material != null)
			{
				material3 = new Material(material)
				{
					name = "SeaIslandUnder"
				};
			}
			else
			{
				Shader shader = null;
				Shader[] array = Resources.FindObjectsOfTypeAll<Shader>();
				foreach (Shader shader2 in array)
				{
					if (shader2.name == "Legacy Shaders/Diffuse" || shader2.name == "Standard")
					{
						shader = shader2;
						if (shader2.name == "Standard")
						{
							break;
						}
					}
				}
				if (shader == null)
				{
					shader = Shader.Find("Sprites/Default");
				}
				if (shader != null)
				{
					material3 = new Material(shader)
					{
						name = "SeaIslandUnder"
					};
				}
			}
			if (material3 == null)
			{
				return null;
			}
			if (material3.HasProperty("_Color"))
			{
				material3.SetColor("_Color", new Color(0.55f, 0.72f, 0.36f, 1f));
			}
			if (material3.HasProperty("_BumpMap"))
			{
				material3.SetTexture("_BumpMap", null);
			}
			if (texture != null && material3.HasProperty("_MainTex"))
			{
				material3.SetTexture("_MainTex", texture);
				material3.SetTextureScale("_MainTex", new Vector2(40f, 40f));
			}
			if (material2 != null || underMaterial == null)
			{
				underMaterial = material3;
			}
			return material3;
		}
		catch (Exception ex)
		{
			SeaLog.Warn("island ground: the second skin could not be made: " + ex.Message);
			return null;
		}
	}

	internal static string Report(string word, Vector3 from)
	{
		if (word == "terrain" || word == "plain")
		{
			mode = word;
			foreach (Land item in loaded)
			{
				item?.Draw();
			}
			return "grounds drawn with the " + word + " material (" + loaded.Count + " loaded).";
		}
		Land land = null;
		float num = float.MaxValue;
		foreach (Land item2 in loaded)
		{
			if (item2 != null && !(item2.drawn == null))
			{
				float sqrMagnitude = (item2.drawn.bounds.center - from).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					land = item2;
				}
			}
		}
		if (land == null)
		{
			return "no island ground is loaded (mode " + mode + ").";
		}
		MeshRenderer meshRenderer = land.drawn;
		MaterialPropertyBlock materialPropertyBlock = new MaterialPropertyBlock();
		meshRenderer.GetPropertyBlock(materialPropertyBlock);
		Material sharedMaterial = meshRenderer.sharedMaterial;
		return "nearest ground (" + land.Style.ToString() + ", " + Mathf.Sqrt(num).ToString("0") + " m): enabled " + meshRenderer.enabled + ", visible " + meshRenderer.isVisible + ", layer " + LayerMask.LayerToName(meshRenderer.gameObject.layer) + ", material " + ((sharedMaterial != null) ? (sharedMaterial.name + "/" + ((sharedMaterial.shader != null) ? sharedMaterial.shader.name : "?")) : "none") + ", bounds " + meshRenderer.bounds.size.ToString("0") + ", mode " + mode + ", _LodHideDistance " + materialPropertyBlock.GetFloat("_LodHideDistance").ToString("0") + ", y " + meshRenderer.transform.position.y.ToString("0.0") + (land.lacksTerrain ? "; the game's terrain material is still missing" : "");
	}

	private static Material GroundMaterial(Texture2D paint)
	{
		Material material = TerrainMaterial();
		if (material == null)
		{
			if (!NoTerrainLogged)
			{
				NoTerrainLogged = true;
				SeaLog.Warn("island ground: no piece of the game's terrain is loaded yet to take its material from: the ordinary green ground shows until one is.");
			}
			return null;
		}
		Material material2 = new Material(material)
		{
			name = "SeaIslandGround"
		};
		material2.SetTexture("_ClearedMaskTex", paint);
		material2.SetFloatArray("_depth", new float[4]);
		if (!ShaderLogged)
		{
			ShaderLogged = true;
			StringBuilder stringBuilder = new StringBuilder();
			Shader shader = material.shader;
			if (shader != null)
			{
				for (int i = 0; i < shader.GetPropertyCount() && i < 40; i++)
				{
					stringBuilder.Append(shader.GetPropertyName(i)).Append(' ');
				}
			}
			SeaLog.Info("island ground: material of the game's terrain (" + material.name + ", shader " + ((shader != null) ? shader.name : "?") + "; properties: " + stringBuilder.ToString().Trim() + ").");
		}
		return material2;
	}
}
