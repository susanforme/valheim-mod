using System;
using System.Collections.Generic;
using System.Linq;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader;

internal static class ShipLooks
{
	internal struct Hull
	{
		internal Vector3 Min;

		internal Vector3 Max;

		internal float Rail;

		internal float Stem;
	}

	internal sealed class Handle
	{
		internal GameObject? Root;

		internal readonly List<(Material Material, Texture? Texture, Color Color)> Sails = new List<(Material, Texture, Color)>();

		internal void Remove()
		{
			foreach (var (material, mainTexture, color) in Sails)
			{
				if (material != null)
				{
					material.mainTexture = mainTexture;
					if (material.HasProperty("_Color"))
					{
						material.color = color;
					}
				}
			}
			Sails.Clear();
			if (Root != null)
			{
				ShipBowLooks[] componentsInChildren = Root.GetComponentsInChildren<ShipBowLooks>(includeInactive: true);
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					componentsInChildren[i].RestoreHull();
				}
				UnityEngine.Object.Destroy(Root);
			}
			Root = null;
		}
	}

	private sealed class HullSurface
	{
		private readonly Vector3[] _a;

		private readonly Vector3[] _b;

		private readonly Vector3[] _c;

		private readonly Vector3[] _n;

		private readonly float[] _area;

		private HullSurface(Vector3[] a, Vector3[] b, Vector3[] c, Vector3[] n, float[] area)
		{
			_a = a;
			_b = b;
			_c = c;
			_n = n;
			_area = area;
		}

		internal static HullSurface? Of(Ship ship, Transform looks)
		{
			MeshFilter meshFilter = ship.GetComponentsInChildren<MeshFilter>(includeInactive: false).FirstOrDefault((MeshFilter f) => f.name == "hull" && f.gameObject.activeInHierarchy && f.sharedMesh != null && f.sharedMesh.isReadable && !f.transform.IsChildOf(looks));
			if (meshFilter == null)
			{
				return null;
			}
			Mesh sharedMesh = meshFilter.sharedMesh;
			Matrix4x4 matrix4x = ship.transform.worldToLocalMatrix * meshFilter.transform.localToWorldMatrix;
			Vector3[] vertices = sharedMesh.vertices;
			Vector3[] normals = sharedMesh.normals;
			int[] triangles = sharedMesh.triangles;
			int num = triangles.Length / 3;
			Vector3[] array = new Vector3[num];
			Vector3[] array2 = new Vector3[num];
			Vector3[] array3 = new Vector3[num];
			Vector3[] array4 = new Vector3[num];
			float[] array5 = new float[num];
			int num2 = 0;
			for (int num3 = 0; num3 < num; num3++)
			{
				int num4 = triangles[num3 * 3];
				int num5 = triangles[num3 * 3 + 1];
				int num6 = triangles[num3 * 3 + 2];
				Vector3 vector = matrix4x.MultiplyPoint3x4(vertices[num4]);
				Vector3 vector2 = matrix4x.MultiplyPoint3x4(vertices[num5]);
				Vector3 vector3 = matrix4x.MultiplyPoint3x4(vertices[num6]);
				Vector3 vector4 = Vector3.Cross(vector2 - vector, vector3 - vector);
				float magnitude = vector4.magnitude;
				if (magnitude < 1E-06f)
				{
					continue;
				}
				if (normals.Length == vertices.Length)
				{
					Vector3 rhs = matrix4x.MultiplyVector(normals[num4] + normals[num5] + normals[num6]);
					if (Vector3.Dot(vector4, rhs) < 0f)
					{
						vector4 = -vector4;
					}
				}
				array[num2] = vector;
				array2[num2] = vector2;
				array3[num2] = vector3;
				array4[num2] = vector4 / magnitude;
				array5[num2] = magnitude * 0.5f;
				num2++;
			}
			if (num2 == 0)
			{
				return null;
			}
			Array.Resize(ref array, num2);
			Array.Resize(ref array2, num2);
			Array.Resize(ref array3, num2);
			Array.Resize(ref array4, num2);
			Array.Resize(ref array5, num2);
			return new HullSurface(array, array2, array3, array4, array5);
		}

		internal bool Fit(float side, float outside, float y, float z, float radius, out Vector3 point, out Vector3 normal, out float back)
		{
			point = Vector3.zero;
			normal = new Vector3(side, 0f, 0f);
			back = 0f;
			Vector3 vector = new Vector3(side * outside, y, z);
			Vector3 vector2 = new Vector3(0f - side, 0f, 0f);
			float num = float.MaxValue;
			for (int i = 0; i < _a.Length; i++)
			{
				if (Vector3.Dot(_n[i], new Vector3(side, 0f, 0f)) < 0.05f)
				{
					continue;
				}
				Vector3 vector3 = _b[i] - _a[i];
				Vector3 vector4 = _c[i] - _a[i];
				Vector3 rhs = Vector3.Cross(vector2, vector4);
				float num2 = Vector3.Dot(vector3, rhs);
				if (Mathf.Abs(num2) < 1E-08f)
				{
					continue;
				}
				float num3 = 1f / num2;
				Vector3 lhs = vector - _a[i];
				float num4 = Vector3.Dot(lhs, rhs) * num3;
				if (num4 < 0f || num4 > 1f)
				{
					continue;
				}
				Vector3 rhs2 = Vector3.Cross(lhs, vector3);
				float num5 = Vector3.Dot(vector2, rhs2) * num3;
				if (!(num5 < 0f) && !(num4 + num5 > 1f))
				{
					float num6 = Vector3.Dot(vector4, rhs2) * num3;
					if (num6 > 0f && num6 < num)
					{
						num = num6;
					}
				}
			}
			if (num == float.MaxValue)
			{
				return false;
			}
			point = vector + vector2 * num;
			Vector3 zero = Vector3.zero;
			List<int> list = new List<int>();
			for (int j = 0; j < _a.Length; j++)
			{
				if (!(((_a[j] + _b[j] + _c[j]) / 3f - point).magnitude > radius) && !(Vector3.Dot(_n[j], new Vector3(side, 0f, 0f)) < 0.2f))
				{
					zero += _n[j] * _area[j];
					list.Add(j);
				}
			}
			if (list.Count == 0 || zero.magnitude < 1E-05f)
			{
				return true;
			}
			normal = zero.normalized;
			if (Vector3.Dot(normal, new Vector3(side, 0f, 0f)) < 0.2f)
			{
				normal = new Vector3(side, 0f, 0f);
			}
			Vector3 at = point;
			Vector3 along = normal;
			List<(float, float)> list2 = (from t in list
				select (Vector3.Dot((_a[t] + _b[t] + _c[t]) / 3f - at, along), _area[t]) into h
				orderby h.Item1
				select h).ToList();
			float num7 = list2.Sum(((float, float) h) => h.Item2);
			float num8 = 0f;
			foreach (var item in list2)
			{
				num8 += item.Item2;
				if (num8 >= num7 * 0.85f)
				{
					back = Mathf.Max(0f, item.Item1);
					break;
				}
			}
			return true;
		}
	}

	internal static float OarPoleX = -0.27f;

	internal static float OarWidth = 1f;

	internal static float OarLength = 1.5f;

	internal static float ShieldDiameter = 0.8f;

	internal static float ShieldStandoffLongboat = 0.07f;

	internal static float ShieldSpacing = 1.1f;

	internal static float SilverNormalSign = 1f;

	internal static float LanternStemFraction = 0.2f;

	private static readonly string[] ShieldItems = new string[3] { "ShieldBronzeBuckler", "ShieldIronBuckler", "ShieldSilver" };

	private static Texture2D? _wood;

	private static readonly Dictionary<string, Texture2D> SailTextures = new Dictionary<string, Texture2D>();

	private static readonly Dictionary<string, Color32[]?> TrimMasks = new Dictionary<string, Color32[]>();

	private static Material? _flametal;

	internal static Handle Build(Ship ship, List<ShipUpgrade> upgrades)
	{
		Handle handle = new Handle();
		if (upgrades.Count == 0)
		{
			return handle;
		}
		GameObject root = new GameObject("IT_ShipUpgradeLooks");
		root.transform.SetParent(ship.transform, worldPositionStays: false);
		handle.Root = root;
		HullBox(ship, out var hull);
		Material material = (from r in ship.GetComponentsInChildren<MeshRenderer>(includeInactive: false)
			where r.enabled && r.gameObject.activeInHierarchy && r.sharedMaterial != null && !r.transform.IsChildOf(root.transform) && r.sharedMaterial.HasProperty("_Color")
			select r.sharedMaterial).FirstOrDefault();
		foreach (ShipUpgrade upgrade in upgrades)
		{
			try
			{
				switch (upgrade.Part)
				{
				case ShipPart.Sail:
					Sail(ship, handle, upgrade);
					break;
				case ShipPart.Oars:
					Oar(ship, root.transform, material, upgrade);
					break;
				case ShipPart.Hull:
					Shields(ship, root.transform, hull, upgrade.Level);
					break;
				case ShipPart.Bow:
					ShipBowLooks.Build(ship, root.transform, upgrade.Level, material);
					break;
				case ShipPart.Lantern:
					Lantern(ship, root.transform, hull, material, upgrade);
					break;
				}
			}
			catch (Exception arg)
			{
				Plugin.Log.LogWarning($"Ship looks ({upgrade.Part}): {arg}");
			}
		}
		ShipShieldClearance.Apply(root);
		return handle;
	}

	internal static void HullBox(Ship ship, out Hull hull)
	{
		Vector3 vector = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
		Vector3 vector2 = new Vector3(float.MinValue, float.MinValue, float.MinValue);
		bool flag = false;
		float num = float.MinValue;
		Collider[] componentsInChildren = ship.GetComponentsInChildren<Collider>();
		foreach (Collider collider in componentsInChildren)
		{
			if (ShipRamHitbox.IgnoreHullCollider(collider) || collider == ship.m_floatCollider)
			{
				continue;
			}
			string text = collider.name.ToLowerInvariant() + "/" + ((collider.transform.parent != null) ? collider.transform.parent.name.ToLowerInvariant() : "");
			if (text.Contains("mast") || text.Contains("sail") || text.Contains("rudder") || text.Contains("rope") || text.Contains("onboard") || text.Contains("chest"))
			{
				continue;
			}
			Vector3 center;
			Vector3 size;
			if (collider is BoxCollider boxCollider)
			{
				center = boxCollider.center;
				size = boxCollider.size;
			}
			else
			{
				if (!(collider is MeshCollider meshCollider) || !(meshCollider.sharedMesh != null))
				{
					continue;
				}
				center = meshCollider.sharedMesh.bounds.center;
				size = meshCollider.sharedMesh.bounds.size;
			}
			float num2 = float.MinValue;
			float num3 = float.MaxValue;
			float num4 = float.MinValue;
			for (int j = 0; j < 8; j++)
			{
				Vector3 position = center + Vector3.Scale(size * 0.5f, new Vector3(((j & 1) != 0) ? 1 : (-1), ((j & 2) != 0) ? 1 : (-1), ((j & 4) != 0) ? 1 : (-1)));
				Vector3 rhs = ship.transform.InverseTransformPoint(collider.transform.TransformPoint(position));
				num2 = Mathf.Max(num2, rhs.y);
				num3 = Mathf.Min(num3, rhs.z);
				num4 = Mathf.Max(num4, rhs.z);
				vector = Vector3.Min(vector, rhs);
				vector2 = Vector3.Max(vector2, rhs);
				flag = true;
			}
			if (num3 <= 0f && num4 >= 0f)
			{
				num = Mathf.Max(num, num2);
			}
		}
		if (!flag)
		{
			vector = new Vector3(-1.2f, -0.5f, -4f);
			vector2 = new Vector3(1.2f, 0.8f, 4f);
		}
		hull = new Hull
		{
			Min = vector,
			Max = vector2,
			Stem = vector2.y,
			Rail = ((num > float.MinValue) ? num : vector2.y)
		};
	}

	private static Material Paint(Material? baseMaterial, Color color)
	{
		Material material = ((baseMaterial != null) ? new Material(baseMaterial) : new Material(Shader.Find("Standard")));
		material.mainTexture = null;
		material.color = color;
		if (material.HasProperty("_Glossiness"))
		{
			material.SetFloat("_Glossiness", 0.12f);
		}
		if (material.HasProperty("_Metallic"))
		{
			material.SetFloat("_Metallic", 0f);
		}
		return material;
	}

	private static Texture2D WoodTexture()
	{
		if (_wood != null)
		{
			return _wood;
		}
		Color32[] array = new Color32[24576];
		for (int i = 0; i < 256; i++)
		{
			for (int j = 0; j < 96; j++)
			{
				float num = (float)j * 3f / 96f % 1f;
				float num2 = ((num < 0.04f || num > 0.96f) ? 0.55f : 1f);
				float num3 = 0.82f + 0.18f * Mathf.PerlinNoise((float)j * 0.35f + (float)(int)((float)j * 3f / 96f) * 7f, (float)i * 0.025f) + 0.06f * Mathf.PerlinNoise((float)j * 1.7f, (float)i * 0.2f);
				byte b = (byte)Mathf.Clamp(255f * num3 * num2 * 0.95f, 0f, 255f);
				array[i * 96 + j] = new Color32(b, b, b, byte.MaxValue);
			}
		}
		_wood = new Texture2D(96, 256, TextureFormat.RGBA32, mipChain: true)
		{
			name = "IT_ShipWood",
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Bilinear
		};
		_wood.SetPixels32(array);
		_wood.Apply(updateMipmaps: true);
		_wood.hideFlags |= HideFlags.DontUnloadUnusedAsset;
		return _wood;
	}

	private static GameObject Shape(Transform parent, PrimitiveType type, Material material, Vector3 position, Quaternion rotation, Vector3 scale, string name)
	{
		GameObject gameObject = GameObject.CreatePrimitive(type);
		gameObject.name = name;
		UnityEngine.Object.Destroy(gameObject.GetComponent<Collider>());
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = position;
		gameObject.transform.localRotation = rotation;
		gameObject.transform.localScale = scale;
		gameObject.GetComponent<Renderer>().sharedMaterial = material;
		return gameObject;
	}

	private static bool HitShip(Ship ship, Vector3 origin, Vector3 direction, float distance, out RaycastHit hit)
	{
		hit = default;
		float num = float.MaxValue;
		RaycastHit[] array = Physics.RaycastAll(origin, direction, distance, -1, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < array.Length; i++)
		{
			RaycastHit raycastHit = array[i];
			if (raycastHit.collider.transform.IsChildOf(ship.transform) && !(raycastHit.collider == ship.m_floatCollider))
			{
				string text = raycastHit.collider.name.ToLowerInvariant();
				if (!text.Contains("mast") && !text.Contains("rope") && !text.Contains("rudder") && raycastHit.distance < num)
				{
					num = raycastHit.distance;
					hit = raycastHit;
				}
			}
		}
		return num < float.MaxValue;
	}

	private static void Sail(Ship ship, Handle handle, ShipUpgrade u)
	{
		Texture2D mainTexture = SailTexture(u.Biome, u.Level, u.Variant);
		SkinnedMeshRenderer[] componentsInChildren = ship.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
		foreach (SkinnedMeshRenderer skinnedMeshRenderer in componentsInChildren)
		{
			if (skinnedMeshRenderer.name.Contains("Sail"))
			{
				Material material = skinnedMeshRenderer.material;
				handle.Sails.Add((material, material.mainTexture, material.HasProperty("_Color") ? material.color : Color.white));
				material.mainTexture = mainTexture;
				if (material.HasProperty("_Color"))
				{
					material.color = Color.white;
				}
			}
		}
	}

	private static Texture2D SailTexture(string biome, int level, string variant)
	{
		string text = biome + level + variant;
		if (SailTextures.TryGetValue(text, out Texture2D value) && value != null)
		{
			return value;
		}
		int num = Math.Max(0, Array.IndexOf(ShipUpgrades.Biomes, biome));
		Color32 color = ShipUpgrades.BiomeColors[num];
		Color32 colour = Color.Lerp(ShipUpgrades.BiomeColors[num], Color.white, 0.7f);
		Color32 color2 = Color.Lerp(ShipUpgrades.BiomeColors[num], Color.black, 0.35f);
		Color32[] px = new Color32[262144];
		for (int i = 0; i < px.Length; i++)
		{
			px[i] = color;
		}
		if (level == 2)
		{
			Trim(px, 512, TrimStyleOf(biome), 0, colour);
		}
		if (level >= 3)
		{
			for (int j = 0; j < 56; j++)
			{
				for (int k = 0; k < 512; k++)
				{
					px[j * 512 + k] = color2;
				}
			}
			Trim(px, 512, TrimStyleOf(biome), 1, colour);
			Trim(px, 512, TrimInnerStyleOf(biome), 2, colour);
		}
		for (int l = 0; l < level; l++)
		{
			int num2 = 8 + l * 22;
			for (int m = num2; m < num2 + 18; m++)
			{
				for (int n = 52; n < 460; n++)
				{
					float num3 = m - num2;
					float num4;
					float num5;
					if (variant == "maneuver" || (variant == "balanced" && n >= 256))
					{
						num4 = 9f + 5f * Mathf.Sin((float)n * 2f * MathF.PI / 40f);
						num5 = 3.4f;
					}
					else
					{
						float num6 = Mathf.Abs(Mathf.Repeat(n, 48f) - 24f);
						num4 = 15f - num6 * 0.58f;
						num5 = 3.6f;
					}
					float num7 = Mathf.Clamp01(num5 * 0.5f - Mathf.Abs(num3 - num4) + 0.5f) * 0.96f;
					if (!(num7 <= 0f))
					{
						Color32 color3 = px[m * 512 + n];
						px[m * 512 + n] = new Color32((byte)((float)(int)color3.r + (float)(255 - color3.r) * num7), (byte)((float)(int)color3.g + (float)(255 - color3.g) * num7), (byte)((float)(int)color3.b + (float)(255 - color3.b) * num7), byte.MaxValue);
					}
				}
			}
		}
		if (level >= 2)
		{
			float num8 = 256f;
			float num9 = 256f + ((level >= 3) ? 14f : 0f);
			int num10 = ((level >= 3) ? 214 : 176);
			for (int num11 = Math.Max(0, (int)num9 - num10); num11 < Math.Min(512, (int)num9 + num10); num11++)
			{
				for (int num12 = Math.Max(0, (int)num8 - num10); num12 < Math.Min(512, (int)num8 + num10); num12++)
				{
					float num13 = (float)num12 - num8;
					float num14 = (float)num11 - num9;
					float r = Mathf.Sqrt(num13 * num13 + num14 * num14);
					float theta = Mathf.Atan2(num14, num13);
					float num15 = ((level >= 3) ? SailMotif(biome, r, theta) : Band(r, 162f, 170f));
					if (!(num15 <= 0f))
					{
						Color32 color4 = px[num11 * 512 + num12];
						px[num11 * 512 + num12] = new Color32((byte)((float)(int)color4.r + (float)(255 - color4.r) * num15), (byte)((float)(int)color4.g + (float)(255 - color4.g) * num15), (byte)((float)(int)color4.b + (float)(255 - color4.b) * num15), byte.MaxValue);
					}
				}
			}
		}
		Texture2D texture2D = EmbeddedAssets.LoadSprite("ImmersiveTrader.Assets.ShipEmblems." + biome + ".png", "IT_ShipEmblem_" + biome, TextureWrapMode.Clamp, "Ship emblem missing: " + biome, missingIsError: true, mipmaps: false, FilterMode.Bilinear)?.texture;
		if (texture2D != null)
		{
			try
			{
				Color32[] pixels = texture2D.GetPixels32();
				int num16 = (int)(512f * ((level >= 3) ? 0.5f : 0.58f));
				int num17 = (512 - num16) / 2;
				int num18 = (512 - num16) / 2 + ((level >= 3) ? 14 : 0);
				for (int num19 = 0; num19 < num16; num19++)
				{
					for (int num20 = 0; num20 < num16; num20++)
					{
						Color32 color5 = pixels[num19 * texture2D.height / num16 * texture2D.width + num20 * texture2D.width / num16];
						if (color5.a != 0)
						{
							Color32 color6 = px[(num18 + num19) * 512 + num17 + num20];
							float num21 = (float)(int)color5.a / 255f;
							px[(num18 + num19) * 512 + num17 + num20] = new Color32((byte)((float)(int)color6.r + (float)(255 - color6.r) * num21), (byte)((float)(int)color6.g + (float)(255 - color6.g) * num21), (byte)((float)(int)color6.b + (float)(255 - color6.b) * num21), byte.MaxValue);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("Ship emblem " + biome + " could not be drawn: " + ex.Message);
			}
		}
		Texture2D texture2D2 = new Texture2D(512, 512, TextureFormat.RGBA32, mipChain: true)
		{
			name = "IT_ShipSail_" + text,
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Bilinear
		};
		texture2D2.SetPixels32(px);
		texture2D2.Apply(updateMipmaps: true);
		texture2D2.hideFlags |= HideFlags.DontUnloadUnusedAsset;
		SailTextures[text] = texture2D2;
		return texture2D2;
	}

	private static string TrimStyleOf(string biome)
	{
		return biome switch
		{
			"blackforest" => "09",
			"swamp" => "02",
			"plains" => "02",
			"mistlands" => "09",
			_ => "01",
		};
	}

	private static string TrimInnerStyleOf(string biome)
	{
		return biome switch
		{
			"blackforest" => "02",
			"mountains" => "02",
			"mistlands" => "02",
			_ => "09",
		};
	}

	private static void Trim(Color32[] px, int size, string style, int channel, Color32 colour)
	{
		if (!TrimMasks.TryGetValue(style, out Color32[] value))
		{
			try
			{
				Texture2D texture2D = EmbeddedAssets.LoadSprite("ImmersiveTrader.Assets.ShipTrims.trim_banner" + style + ".png", "IT_ShipTrim" + style, TextureWrapMode.Clamp, "Ship trim missing: " + style, missingIsError: true, mipmaps: false, FilterMode.Bilinear)?.texture;
				value = ((texture2D != null && texture2D.width == size && texture2D.height == size) ? texture2D.GetPixels32() : null);
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("Ship trim " + style + " could not be read: " + ex.Message);
				value = null;
			}
			TrimMasks[style] = value;
		}
		if (value == null)
		{
			return;
		}
		for (int i = 0; i < px.Length; i++)
		{
			float num = (float)(channel switch
			{
				1 => (int)value[i].g,
				0 => value[i].r,
				_ => value[i].b,
			}) / 255f;
			if (!(num <= 0f))
			{
				Color32 color = px[i];
				px[i] = new Color32((byte)((float)(int)color.r + (float)(colour.r - color.r) * num), (byte)((float)(int)color.g + (float)(colour.g - color.g) * num), (byte)((float)(int)color.b + (float)(colour.b - color.b) * num), byte.MaxValue);
			}
		}
	}

	private static float Peak(float theta, int n, float sharp, float turn = 0f)
	{
		float num = Mathf.Repeat((theta + turn) * (float)n / (MathF.PI * 2f), 1f);
		return Mathf.Pow(1f - 2f * Mathf.Min(num, 1f - num), sharp);
	}

	private static float Band(float r, float lo, float hi)
	{
		return Mathf.Clamp01(r - lo + 0.5f) * Mathf.Clamp01(hi - r + 0.5f);
	}

	private static float SailMotif(string biome, float r, float theta)
	{
		switch (biome)
		{
		case "meadows":
			return Band(r, 140f, 150f + 54f * Peak(theta, 8, 1.6f));
		case "blackforest":
			return Band(r, 146f, 154f + 50f * Peak(theta, 18, 4f));
		case "swamp":
		{
			float num = 9f * Mathf.Sin(theta * 10f);
			return Mathf.Max(Band(r, 150f + num, 158f + num), Band(r, 180f - num, 188f - num));
		}
		case "mountains":
			return Band(r, 142f, 150f + 58f * Peak(theta, 6, 1.2f) + 26f * Peak(theta, 6, 1.4f, MathF.PI / 6f));
		case "plains":
			return Mathf.Max(Band(r, 146f, 156f), (Peak(theta, 16, 5f) > 0.55f) ? Band(r, 166f, 208f) : 0f);
		case "mistlands":
			return Mathf.Max(Band(r, 162f, 172f), (Peak(theta, 8, 14f) > 0.5f) ? Band(r, 150f, 196f) : 0f);
		default:
			return Band(r, 142f, 152f + 50f * Peak(theta, 10, 1.8f));
		}
	}

	private static Material? FlametalMaterial()
	{
		if (_flametal != null)
		{
			return _flametal;
		}
		GameObject gameObject = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab("FlametalNew") : null);
		MeshRenderer meshRenderer = ((gameObject != null) ? gameObject.GetComponentInChildren<MeshRenderer>(includeInactive: true) : null);
		if (meshRenderer == null || meshRenderer.sharedMaterial == null)
		{
			Plugin.Log.LogWarning("Ship oar: the Flametal material was not found; the gold is painted.");
			return null;
		}
		_flametal = meshRenderer.sharedMaterial;
		return _flametal;
	}

	private static void Oar(Ship ship, Transform root, Material? baseMaterial, ShipUpgrade u)
	{
		Transform transform = ((ship.m_rudderObject != null) ? ship.m_rudderObject.transform : null);
		if (transform == null || transform.childCount == 0)
		{
			return;
		}
		Transform child = transform.GetChild(0);
		Transform transform2 = new GameObject("IT_OarLooks").transform;
		transform2.SetParent(child, worldPositionStays: false);
		transform2.SetParent(root, worldPositionStays: true);
		transform2.SetParent(child, worldPositionStays: true);
		transform2.localPosition = Vector3.zero;
		transform2.localRotation = Quaternion.identity;
		transform2.localScale = Vector3.one;
		Color color = ShipUpgrades.VariantColor(u.Variant, new Color(0.78f, 0.36f, 0.24f), new Color(0.36f, 0.58f, 0.62f), new Color(0.8f, 0.62f, 0.3f));
		Material material = Paint(baseMaterial, color);
		material.mainTexture = WoodTexture();
		Material material2 = Paint(baseMaterial, Color.Lerp(color, new Color(0.12f, 0.07f, 0.04f), 0.55f));
		Material material3 = Paint(baseMaterial, new Color(0.42f, 0.44f, 0.5f));
		Material material4 = FlametalMaterial() ?? Paint(baseMaterial, new Color(0.95f, 0.74f, 0.25f));
		Material material5 = ((u.Level >= 3) ? material4 : material3);
		Vector3 axis = new Vector3(0f, Mathf.Cos(0.61086524f), 0f - Mathf.Sin(0.61086524f));
		Vector3 vector = new Vector3(0f, Mathf.Sin(0.61086524f), Mathf.Cos(0.61086524f));
		Vector3 tip = new Vector3(OarPoleX, -1.66f, 0.98f);
		Quaternion quaternion = Quaternion.LookRotation(vector, axis);
		Quaternion rotation = quaternion * Quaternion.Euler(0f, 0f, 90f);
		float num = OarWidth + 0.1f * (float)(u.Level - 1);
		float num2 = OarLength + 0.15f * (float)(u.Level - 1);
		float num3 = 0.09f;
		float num4 = num2 - num * 0.5f;
		Shape(transform2, PrimitiveType.Cube, material, At(num * 0.5f + num4 * 0.5f), quaternion, new Vector3(num3, num4, num), "blade");
		Shape(transform2, PrimitiveType.Cylinder, material, At(num * 0.5f), rotation, new Vector3(num, num3 * 0.5f, num), "round");
		Shape(transform2, PrimitiveType.Cube, material2, At(num * 0.5f + num4 * 0.5f + 0.05f), quaternion, new Vector3(num3 * 1.35f, num4 + 0.1f, 0.09f), "spine");
		if (u.Level >= 2)
		{
			Shape(transform2, PrimitiveType.Cylinder, material5, At(num * 0.5f), rotation, new Vector3(num + 0.09f, num3 * 0.36f, num + 0.09f), "rim");
			float[] array = new float[2] { -1f, 1f };
			foreach (float num5 in array)
			{
				Shape(transform2, PrimitiveType.Cube, material5, At(num * 0.5f + num4 * 0.5f) + vector * (num5 * num * 0.5f), quaternion, new Vector3(num3 * 1.25f, num4, 0.06f), "edge");
			}
			Shape(transform2, PrimitiveType.Cube, material5, At(num2), quaternion, new Vector3(num3 * 1.25f, 0.06f, num + 0.06f), "head");
			array = new float[2]
			{
				num2 + 0.5f,
				num2 + 1.1f
			};
			foreach (float s in array)
			{
				Shape(transform2, PrimitiveType.Cylinder, material5, At(s), Quaternion.LookRotation(vector, axis), new Vector3(0.24f, 0.05f, 0.24f), "band");
			}
		}
		if (u.Level >= 3)
		{
			float[] array = new float[2] { -1f, 1f };
			foreach (float num6 in array)
			{
				Shape(transform2, PrimitiveType.Sphere, material4, At(num * 0.5f) + new Vector3(num6 * num3 * 0.62f, 0f, 0f), Quaternion.identity, new Vector3(0.09f, 0.2f, 0.2f), "boss");
			}
			Shape(transform2, PrimitiveType.Cylinder, material4, At(num2 + 1.7f), Quaternion.LookRotation(vector, axis), new Vector3(0.24f, 0.05f, 0.24f), "band");
			Shape(transform2, PrimitiveType.Sphere, material4, At(3.62f), Quaternion.identity, new Vector3(0.23f, 0.23f, 0.23f), "pommel");
		}
		Vector3 At(float num7)
		{
			return tip + axis * num7;
		}
	}

	private static void Shields(Ship ship, Transform root, Hull hull, int level)
	{
		string text = ShieldItems[Math.Max(0, Math.Min(2, level - 1))];
		GameObject gameObject = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(text) : null);
		MeshFilter meshFilter = ((gameObject != null) ? gameObject.GetComponentInChildren<MeshFilter>(includeInactive: true) : null);
		Renderer renderer = ((meshFilter != null) ? meshFilter.GetComponent<Renderer>() : null);
		if (meshFilter == null || renderer == null || meshFilter.sharedMesh == null)
		{
			Plugin.Log.LogWarning("Ship shields: the model of " + text + " was not found.");
			return;
		}
		Mesh sharedMesh = meshFilter.sharedMesh;
		bool flag = level >= 3;
		Vector3 size = sharedMesh.bounds.size;
		Vector3 center = sharedMesh.bounds.center;
		float x = meshFilter.transform.lossyScale.x;
		float num = (flag ? Mathf.Max(size.x, size.y) : Mathf.Max(size.x, size.z));
		float num2 = x * ShieldDiameter / (num * x);
		float num3 = (flag ? size.z : size.y) * num2;
		Material material = new Material(renderer.sharedMaterial);
		if (flag)
		{
			if (material.HasProperty("_Saturation"))
			{
				material.SetFloat("_Saturation", -1f);
			}
			if (material.HasProperty("_Value"))
			{
				material.SetFloat("_Value", 0.45f);
			}
		}
		float num4 = (hull.Max.z - hull.Min.z) * 0.5f;
		float num5 = (hull.Max.z + hull.Min.z) * 0.5f - (hull.Max.z - hull.Min.z) * 0.04f;
		int num6 = Math.Max(1, Math.Min(3, level)) + 2;
		float y = hull.Rail - ShieldDiameter * 0.38f;
		HullSurface hullSurface = HullSurface.Of(ship, root);
		if (hullSurface == null)
		{
			Plugin.Log.LogWarning("Ship shields: the hull's model could not be read; the colliders are used.");
		}
		for (int i = 0; i < num6; i++)
		{
			float z = num5 - num4 * 0.5f + num4 * (float)i / (float)(num6 - 1);
			float[] array = new float[2] { -1f, 1f };
			foreach (float num7 in array)
			{
				float num8 = Mathf.Max(hull.Max.x, 0f - hull.Min.x);
				float num9 = 0f;
				Vector3 vector;
				Vector3 vector2;
				if (hullSurface != null && hullSurface.Fit(num7, num8 + 2f, y, z, ShieldDiameter * 0.5f, out var point, out var normal, out var back))
				{
					vector = ship.transform.TransformDirection(normal).normalized;
					vector2 = ship.transform.TransformPoint(point) + vector * back;
				}
				else
				{
					Vector3 origin = ship.transform.TransformPoint(new Vector3(num7 * (num8 + 2f), y, z));
					Vector3 direction = ship.transform.right * (0f - num7);
					if (HitShip(ship, origin, direction, 6f, out var hit))
					{
						vector2 = hit.point;
						vector = hit.normal;
					}
					else
					{
						vector2 = ship.transform.TransformPoint(new Vector3(num7 * num8, y, z));
						vector = ship.transform.right * num7;
					}
					if (Vector3.Dot(vector, ship.transform.right * num7) < 0.2f)
					{
						vector = ship.transform.right * num7;
					}
					num9 = ((Utils.GetPrefabName(ship.gameObject) == "VikingShip") ? ShieldStandoffLongboat : 0f);
				}
				Transform transform = new GameObject("IT_Shield").transform;
				transform.SetParent(root, worldPositionStays: false);
				transform.position = vector2 + vector.normalized * (num3 * 0.5f + 0.01f + num9);
				Quaternion quaternion = Quaternion.LookRotation(vector, ship.transform.up);
				transform.rotation = (flag ? (quaternion * ((SilverNormalSign > 0f) ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f))) : (quaternion * Quaternion.Euler(90f, 0f, 0f)));
				GameObject gameObject2 = new GameObject("model");
				gameObject2.transform.SetParent(transform, worldPositionStays: false);
				gameObject2.transform.localScale = Vector3.one * num2;
				gameObject2.transform.localPosition = -Vector3.Scale(center, Vector3.one * num2);
				gameObject2.AddComponent<MeshFilter>().sharedMesh = sharedMesh;
				gameObject2.AddComponent<MeshRenderer>().sharedMaterial = material;
			}
		}
	}

	private static void Lantern(Ship ship, Transform root, Hull hull, Material? baseMaterial, ShipUpgrade upgrade)
	{
		float y = hull.Rail + Mathf.Clamp((hull.Stem - hull.Rail) * LanternStemFraction, 0.35f, 0.9f);
		float z = hull.Max.z - 0.3f;
		float x = 0f;
		List<Vector3> list = new List<Vector3>();
		for (float num = -0.8f; num <= 0.8f; num += 0.02f)
		{
			if (HitShip(ship, ship.transform.TransformPoint(new Vector3(num, y, hull.Max.z + 3f)), -ship.transform.forward, 8f, out var hit))
			{
				list.Add(ship.transform.InverseTransformPoint(hit.point));
			}
		}
		RaycastHit hit2;
		if (list.Count > 0)
		{
			float frontZ = list.Max((Vector3 h) => h.z);
			List<Vector3> source = list.Where((Vector3 h) => h.z >= frontZ - 0.3f).ToList();
			x = (source.Min((Vector3 h) => h.x) + source.Max((Vector3 h) => h.x)) * 0.5f;
			if (Mathf.Abs(x) < 0.2f)
			{
				x = 0f;
			}
			z = source.OrderBy((Vector3 h) => Mathf.Abs(h.x - x)).First().z;
		}
		else if (HitShip(ship, ship.transform.TransformPoint(new Vector3(0f, y, hull.Max.z + 3f)), -ship.transform.forward, 6f, out hit2))
		{
			z = ship.transform.InverseTransformPoint(hit2.point).z;
		}
		Transform transform = new GameObject("IT_Lantern").transform;
		transform.SetParent(root, worldPositionStays: false);
		transform.localPosition = new Vector3(x, y, z);
		Material material = Paint(baseMaterial, new Color(0.35f, 0.24f, 0.15f));
		Shape(transform, PrimitiveType.Cube, material, new Vector3(0f, 0.17f, 0.01f), Quaternion.identity, new Vector3(0.2f, 0.4f, 0.04f), "plate");
		Transform transform2 = new GameObject("top").transform;
		transform2.SetParent(transform, worldPositionStays: false);
		GameObject gameObject = ((PrefabManager.Instance != null) ? PrefabManager.Instance.GetPrefab(ShipUpgrades.VanillaLantern(upgrade.Variant)) : null);
		Transform transform3 = ((gameObject != null) ? gameObject.transform.Find("attach/equiped/default") : null);
		bool flag = upgrade.Variant == "hooded";
		Color color = new Color(1f, 0.85f, 0.6f);
		if (transform3 != null)
		{
			GameObject gameObject2 = UnityEngine.Object.Instantiate(transform3.gameObject, transform2, worldPositionStays: false);
			gameObject2.name = "model";
			gameObject2.transform.localPosition = Vector3.zero;
			gameObject2.transform.localRotation = Quaternion.identity;
			foreach (MonoBehaviour item in gameObject2.GetComponentsInChildren<MonoBehaviour>(includeInactive: true).ToList())
			{
				UnityEngine.Object.DestroyImmediate(item);
			}
			foreach (Collider item2 in gameObject2.GetComponentsInChildren<Collider>(includeInactive: true).ToList())
			{
				UnityEngine.Object.DestroyImmediate(item2);
			}
			foreach (AudioSource item3 in gameObject2.GetComponentsInChildren<AudioSource>(includeInactive: true).ToList())
			{
				UnityEngine.Object.DestroyImmediate(item3);
			}
			Light[] componentsInChildren = gameObject2.GetComponentsInChildren<Light>(includeInactive: true);
			foreach (Light light in componentsInChildren)
			{
				if (!flag)
				{
					color = light.color;
					light.range = ShipUpgrades.LanternRadius(upgrade.Variant);
					light.intensity = ShipUpgrades.LanternIntensity(upgrade.Variant, light.intensity);
					light.shadows = LightShadows.None;
				}
				else
				{
					color = light.color;
					light.enabled = false;
				}
			}
			List<Renderer> list2 = (from r in gameObject2.GetComponentsInChildren<Renderer>(includeInactive: true)
				where !(r is ParticleSystemRenderer)
				select r).ToList();
			if (list2.Count > 0)
			{
				List<Vector3> list3 = new List<Vector3>();
				foreach (Renderer item4 in list2)
				{
					MeshFilter component = item4.GetComponent<MeshFilter>();
					if (component == null || component.sharedMesh == null)
					{
						continue;
					}
					Bounds bounds = component.sharedMesh.bounds;
					for (int num3 = -1; num3 <= 1; num3 += 2)
					{
						for (int num4 = -1; num4 <= 1; num4 += 2)
						{
							for (int num5 = -1; num5 <= 1; num5 += 2)
							{
								list3.Add(transform.InverseTransformPoint(item4.transform.TransformPoint(bounds.center + Vector3.Scale(bounds.extents, new Vector3(num3, num4, num5)))));
							}
						}
					}
				}
				if (list3.Count > 0)
				{
					float num6 = list3.Min((Vector3 p) => p.x);
					float num7 = list3.Max((Vector3 p) => p.x);
					float num8 = list3.Min((Vector3 p) => p.y);
					float num9 = list3.Min((Vector3 p) => p.z);
					transform2.localPosition += new Vector3((0f - (num6 + num7)) * 0.5f, 0f - num8, 0.03f - num9);
				}
			}
		}
		if (flag)
		{
			GameObject gameObject3 = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab("HelmetDverger") : null);
			Light light2 = ((gameObject3 != null) ? gameObject3.GetComponentInChildren<Light>(includeInactive: true) : null);
			GameObject gameObject4 = new GameObject("IT_ShipBeam");
			gameObject4.transform.SetParent(transform2, worldPositionStays: false);
			gameObject4.transform.localPosition = new Vector3(0f, 0.25f, 0.25f);
			gameObject4.transform.localRotation = Quaternion.Euler(4f, 0f, 0f);
			Light light3 = gameObject4.AddComponent<Light>();
			light3.type = LightType.Spot;
			light3.color = color;
			light3.shadows = LightShadows.None;
			light3.spotAngle = ((light2 != null) ? Mathf.Min(120f, light2.spotAngle * 1.6f) : 75f);
			light3.range = ShipUpgrades.LanternRadius("hooded");
			light3.intensity = ((light2 != null) ? light2.intensity : 1.5f) * 1.3f * ShipUpgrades.LightFactor("hooded");
			if (light2 != null && light2.cookie != null)
			{
				light3.cookie = light2.cookie;
			}
		}
		if (upgrade.Level >= 2)
		{
			ShipLanternWisps.Attach(transform2, ShipUpgrades.LanternWisps(upgrade.Variant), ShipUpgrades.LanternMistRadius(upgrade.Variant));
		}
	}
}
