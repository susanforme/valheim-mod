using System;
using System.Collections.Generic;
using HypnoCode.Dungeons;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Roots;

internal static class Mushrooms
{
	internal sealed class Variant
	{
		internal readonly string Suffix;

		internal readonly string Asset;

		internal readonly string BaseItem;

		internal readonly string BasePlant;

		internal readonly string Name;

		internal readonly Color Glow;

		internal readonly float Health;

		internal readonly float Stamina;

		internal readonly float Eitr;

		internal string ItemId => "IT_Mushroom" + Suffix;

		internal string PlantId => "IT_Pickable_Mushroom" + Suffix;

		internal string StumpId => "IT_MushroomStump" + Suffix;

		internal string PlantedId => "IT_PlantedMushroom" + Suffix;

		internal string SownId => "IT_SownMushroom" + Suffix;

		internal string WildId => "IT_WildMushroom" + Suffix;

		internal string StumpName => Name + " stump";

		internal Variant(string suffix, string baseItem, string basePlant, string name, Color glow, float health, float stamina, float eitr)
		{
			Health = health;
			Stamina = stamina;
			Eitr = eitr;
			Suffix = suffix;
			Asset = "mushroom_" + suffix.ToLowerInvariant();
			BaseItem = baseItem;
			BasePlant = basePlant;
			Name = name;
			Glow = glow;
		}
	}

	private struct Corner : IComparable<Corner>
	{
		internal int X;

		internal int Y;

		internal int Z;

		internal Corner(Vector3 p)
		{
			X = Mathf.RoundToInt(p.x * 10000f);
			Y = Mathf.RoundToInt(p.y * 10000f);
			Z = Mathf.RoundToInt(p.z * 10000f);
		}

		public int CompareTo(Corner other)
		{
			if (X == other.X)
			{
				if (Y == other.Y)
				{
					return Z.CompareTo(other.Z);
				}
				return Y.CompareTo(other.Y);
			}
			return X.CompareTo(other.X);
		}
	}

	private const float PlantScale = 0.7f;

	private const float ItemScale = 0.5f;

	private const float StumpHeight = 0.25f;

	private const float MistScale = 0.15f;

	private const float MistAlpha = 0.2f;

	private const float MistRate = 2f;

	private const int MistParticles = 12;

	private static Material mistMaterial;

	private const int StumpCost = 3;

	private const float SowGrowTime = 1f;

	internal static readonly Variant[] Variants = new Variant[2]
	{
		new Variant("Blue", "Mushroom", "Pickable_Mushroom", "Stropharia aeruginosa", new Color(0.6f, 0.25f, 1f), 20f, 23f, 18f),
		new Variant("Green", "MushroomYellow", "Pickable_Mushroom_yellow", "Gliophorus psittacinus", new Color(0.4f, 1f, 0.2f), 22f, 22f, 22f)
	};

	internal static readonly string[] Names = new string[4]
	{
		Tr.N("Stropharia aeruginosa"),
		Tr.N("Gliophorus psittacinus"),
		Tr.N("Stropharia aeruginosa stump"),
		Tr.N("Gliophorus psittacinus stump")
	};

	internal static readonly string[] Descriptions = new string[2]
	{
		Tr.N("A softly glowing mushroom."),
		Tr.N("Plant on cultivated ground. The mushroom grows back from the stump.")
	};

	internal static void Register(Action<string> error)
	{
		Variant[] variants = Variants;
		foreach (Variant variant in variants)
		{
			try
			{
				PrefabManager instance = PrefabManager.Instance;
				GameObject prefab = instance.GetPrefab(variant.BasePlant);
				GameObject prefab2 = instance.GetPrefab(variant.BaseItem);
				if (!prefab || !prefab2)
				{
					throw new InvalidOperationException("Missing game mushroom prefab");
				}
				Mesh mesh = HypnoCode.Dungeons.Models.Mesh(variant.Asset);
				Sprite sprite = WildKit.Icon(variant.Asset + "_icon.png");
				if (!mesh || !sprite)
				{
					throw new InvalidOperationException("Missing mushroom model or icon");
				}
				Material material = MaterialFor(prefab2.transform.Find("attach").GetComponentInChildren<MeshRenderer>(includeInactive: true).sharedMaterial, variant);
				Split(mesh, out var stump, out var cap);
				GameObject item = RegisterItem(variant, prefab2, mesh, material, sprite);
				GameObject gameObject = RegisterPlant(variant, prefab, item, mesh, stump, cap, material);
				RegisterStump(variant, gameObject, item, stump, material);
				RegisterPlanting(variant, gameObject, sprite);
				RegisterSowing(variant, gameObject, mesh, material, sprite);
				RegisterWild(variant, gameObject);
				RootsModule.Log("Registered " + variant.PlantId + ", " + variant.SownId + ", " + variant.PlantedId + ", " + variant.StumpId + ", " + variant.WildId + " and " + variant.ItemId + ".");
			}
			catch (Exception ex)
			{
				error("Failed to register " + variant.ItemId + ": " + ex);
			}
		}
	}

	private static Material MaterialFor(Material template, Variant def)
	{
		Texture2D texture2D = WildKit.Texture(def.Asset + "_color.png");
		Texture2D texture2D2 = WildKit.Texture(def.Asset + "_emission.png", linear: true);
		if (!texture2D || !texture2D2)
		{
			throw new InvalidOperationException("Missing mushroom textures");
		}
		Material material = new Material(template);
		material.name = def.Name;
		material.color = Color.white;
		material.mainTexture = texture2D;
		material.mainTextureScale = Vector2.one;
		material.mainTextureOffset = Vector2.zero;
		material.SetTexture("_BumpMap", null);
		material.DisableKeyword("_NORMALMAP");
		material.SetFloat("_Glossiness", 0.12f);
		material.SetTexture("_EmissionMap", texture2D2);
		material.SetColor("_EmissionColor", def.Glow * 0.65f);
		material.EnableKeyword("_EMISSION");
		material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
		return material;
	}

	private static GameObject RegisterItem(Variant def, GameObject template, Mesh mesh, Material material, Sprite icon)
	{
		GameObject gameObject = RootsModule.Clone(def.ItemId, template);
		ItemDrop component = gameObject.GetComponent<ItemDrop>();
		ItemDrop.ItemData.SharedData sharedData = WildKit.Copy(component.m_itemData.m_shared);
		sharedData.m_name = def.Name;
		sharedData.m_description = Tr.T(Descriptions[0]);
		sharedData.m_itemType = ItemDrop.ItemData.ItemType.Consumable;
		sharedData.m_food = def.Health;
		sharedData.m_foodStamina = def.Stamina;
		sharedData.m_foodEitr = def.Eitr;
		sharedData.m_consumeStatusEffect = null;
		sharedData.m_icons = new Sprite[1] { icon };
		ItemKit.Apply(sharedData, def.ItemId, ItemRole.Loot);
		component.m_itemData = new ItemDrop.ItemData
		{
			m_shared = sharedData,
			m_dropPrefab = gameObject
		};
		Transform transform = gameObject.transform.Find("attach");
		transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
		transform.localScale = Vector3.one;
		MeshFilter[] componentsInChildren = gameObject.GetComponentsInChildren<MeshFilter>(includeInactive: true);
		foreach (MeshFilter obj in componentsInChildren)
		{
			ReplaceMesh(obj, mesh, material);
			if (obj.TryGetComponent<BoxCollider>(out var component2))
			{
				component2.center = mesh.bounds.center;
				component2.size = mesh.bounds.size;
			}
		}
		transform.localScale = Vector3.one * 0.5f;
		Light[] componentsInChildren2 = gameObject.GetComponentsInChildren<Light>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			componentsInChildren2[i].enabled = false;
		}
		if (!ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false)))
		{
			throw new InvalidOperationException("Jotunn rejected " + def.ItemId);
		}
		return gameObject;
	}

	private static GameObject RegisterPlant(Variant def, GameObject template, GameObject item, Mesh mesh, Mesh stump, Mesh cap, Material material)
	{
		GameObject gameObject = RootsModule.Clone(def.PlantId, template);
		Pickable component = gameObject.GetComponent<Pickable>();
		GameObject hideWhenPicked = component.m_hideWhenPicked;
		MeshFilter componentInChildren = hideWhenPicked.GetComponentInChildren<MeshFilter>(includeInactive: true);
		ReplaceMesh(componentInChildren, cap, material);
		if (componentInChildren.TryGetComponent<SphereCollider>(out var component2))
		{
			component2.center = mesh.bounds.center;
			component2.radius = Mathf.Max(mesh.bounds.extents.x, mesh.bounds.extents.z);
		}
		GameObject gameObject2 = new GameObject("Stump");
		gameObject2.layer = hideWhenPicked.layer;
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		gameObject2.AddComponent<MeshFilter>().sharedMesh = stump;
		gameObject2.AddComponent<MeshRenderer>().sharedMaterial = material;
		gameObject2.transform.localScale = Vector3.one * 0.7f;
		hideWhenPicked.transform.localScale = Vector3.one * 0.7f;
		component.m_itemPrefab = item;
		component.m_overrideName = def.Name;
		component.m_amount = (component.m_minAmountScaled = 1);
		component.m_dontScale = true;
		component.m_extraDrops = new DropTable();
		Light[] componentsInChildren = gameObject.GetComponentsInChildren<Light>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
		}
		GameObject gameObject3 = new GameObject("Mushroom glow");
		gameObject3.layer = hideWhenPicked.layer;
		gameObject3.transform.SetParent(hideWhenPicked.transform, worldPositionStays: false);
		Light light = gameObject3.AddComponent<Light>();
		light.transform.localPosition = new Vector3(0f, mesh.bounds.max.y * 0.73f, 0f);
		light.type = LightType.Point;
		light.color = def.Glow;
		light.intensity = 2.5f;
		light.range = 1.5f;
		light.shadows = LightShadows.None;
		AddMist(hideWhenPicked.transform, def.Glow);
		PrefabManager.Instance.AddPrefab(new CustomPrefab(gameObject, fixReference: false));
		return gameObject;
	}

	private static void RegisterWild(Variant def, GameObject plant)
	{
		GameObject gameObject = RootsModule.Clone(def.WildId, plant);
		Pickable component = gameObject.GetComponent<Pickable>();
		component.m_respawnTimeMinutes = 0f;
		component.m_hideWhenPicked = null;
		PrefabManager.Instance.AddPrefab(new CustomPrefab(gameObject, fixReference: false));
	}

	private static void AddMist(Transform parent, Color color)
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab("vfx_swamp_mist");
		if (!prefab)
		{
			RootsModule.Log("Mushroom mist: the game's vfx_swamp_mist is missing.");
			return;
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, parent);
		gameObject.name = "Mushroom mist";
		ZNetView component = gameObject.GetComponent<ZNetView>();
		if ((bool)component)
		{
			UnityEngine.Object.DestroyImmediate(component);
		}
		gameObject.transform.localPosition = Vector3.zero;
		gameObject.transform.localRotation = Quaternion.identity;
		gameObject.transform.localScale = Vector3.one * 0.105000004f;
		ParticleSystem[] componentsInChildren = gameObject.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		foreach (ParticleSystem particleSystem in componentsInChildren)
		{
			ParticleSystemRenderer component2 = particleSystem.GetComponent<ParticleSystemRenderer>();
			if ((bool)component2 && component2.renderMode == ParticleSystemRenderMode.HorizontalBillboard && particleSystem.gameObject != gameObject)
			{
				UnityEngine.Object.DestroyImmediate(particleSystem.gameObject);
				continue;
			}
			ParticleSystem.MainModule main = particleSystem.main;
			main.startColor = new Color(color.r, color.g, color.b, 0.2f);
			main.maxParticles = 12;
			main.scalingMode = ParticleSystemScalingMode.Local;
			ParticleSystem.EmissionModule emission = particleSystem.emission;
			emission.rateOverTime = 2f;
			if ((bool)component2 && (bool)component2.sharedMaterial)
			{
				component2.sharedMaterial = MistMaterial(component2.sharedMaterial);
			}
		}
	}

	private static Material MistMaterial(Material game)
	{
		if ((bool)mistMaterial)
		{
			return mistMaterial;
		}
		Texture mainTexture = game.mainTexture;
		if (!mainTexture || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
		{
			return game;
		}
		RenderTexture temporary = RenderTexture.GetTemporary(mainTexture.width, mainTexture.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
		RenderTexture active = RenderTexture.active;
		Texture2D texture2D;
		try
		{
			Graphics.Blit(mainTexture, temporary);
			RenderTexture.active = temporary;
			texture2D = new Texture2D(mainTexture.width, mainTexture.height, TextureFormat.RGBA32, mipChain: true)
			{
				name = "IT_MushroomMist",
				wrapMode = mainTexture.wrapMode
			};
			texture2D.ReadPixels(new Rect(0f, 0f, mainTexture.width, mainTexture.height), 0, 0);
		}
		finally
		{
			RenderTexture.active = active;
			RenderTexture.ReleaseTemporary(temporary);
		}
		Color32[] pixels = texture2D.GetPixels32();
		for (int i = 0; i < pixels.Length; i++)
		{
			Color32 color = pixels[i];
			byte b = (byte)Mathf.RoundToInt((float)(int)color.r * 0.299f + (float)(int)color.g * 0.587f + (float)(int)color.b * 0.114f);
			pixels[i] = new Color32(b, b, b, color.a);
		}
		texture2D.SetPixels32(pixels);
		texture2D.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		mistMaterial = new Material(game)
		{
			name = "IT_MushroomMist",
			mainTexture = texture2D
		};
		return mistMaterial;
	}

	private static void RegisterPlanting(Variant def, GameObject plantPrefab, Sprite icon)
	{
		Piece component = PrefabManager.Instance.GetPrefab("sapling_carrot").GetComponent<Piece>();
		GameObject gameObject = RootsModule.Clone(def.PlantedId, plantPrefab);
		Piece piece = gameObject.AddComponent<Piece>();
		piece.m_name = def.Name;
		piece.m_description = Tr.T(Descriptions[1]);
		piece.m_icon = icon;
		piece.m_placeEffect = component.m_placeEffect;
		piece.m_groundOnly = component.m_groundOnly;
		piece.m_cultivatedGroundOnly = true;
		piece.m_canBeRemoved = false;
		piece.m_primaryTarget = false;
		piece.m_randomTarget = false;
		PrefabManager.Instance.AddPrefab(new CustomPrefab(gameObject, fixReference: false));
	}

	private static void RegisterSowing(Variant def, GameObject plantPrefab, Mesh mesh, Material material, Sprite icon)
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab("sapling_carrot");
		if (!prefab)
		{
			throw new InvalidOperationException("Missing game prefab sapling_carrot");
		}
		GameObject gameObject = RootsModule.Clone(def.SownId, prefab);
		Plant component = gameObject.GetComponent<Plant>();
		component.m_name = def.Name;
		component.m_growTime = (component.m_growTimeMax = 1f);
		component.m_grownPrefabs = new GameObject[1] { plantPrefab };
		component.m_minScale = (component.m_maxScale = 1f);
		component.m_biome = (Heightmap.Biome)(-1);
		component.m_tolerateHeat = (component.m_tolerateCold = true);
		component.m_destroyIfCantGrow = false;
		Material material2 = new Material(material)
		{
			name = material.name + " unhealthy"
		};
		material2.color = new Color(0.6f, 0.6f, 0.6f, 1f);
		string[] array = new string[4] { "healthy", "unhealthy", "healthy_grown", "unhealthy_grown" };
		foreach (string text in array)
		{
			Transform transform = gameObject.transform.Find(text);
			List<GameObject> list = new List<GameObject>();
			foreach (Transform item in transform)
			{
				list.Add(item.gameObject);
			}
			foreach (GameObject item2 in list)
			{
				UnityEngine.Object.DestroyImmediate(item2);
			}
			transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
			transform.localScale = Vector3.one * 0.7f;
			transform.GetComponent<MeshFilter>().sharedMesh = mesh;
			transform.GetComponent<MeshRenderer>().sharedMaterial = (text.StartsWith("unhealthy") ? material2 : material);
		}
		CapsuleCollider component2 = gameObject.GetComponent<CapsuleCollider>();
		if ((bool)component2)
		{
			component2.radius = Mathf.Max(mesh.bounds.extents.x, mesh.bounds.extents.z) * 0.7f;
			component2.height = mesh.bounds.size.y * 0.7f;
			component2.center = new Vector3(0f, component2.height * 0.5f, 0f);
			component.m_growRadius = component2.radius;
		}
		Piece component3 = gameObject.GetComponent<Piece>();
		component3.m_name = def.Name;
		component3.m_description = Tr.T(Descriptions[1]);
		component3.m_icon = icon;
		component3.m_canBeRemoved = false;
		PieceConfig pieceConfig = new PieceConfig();
		pieceConfig.Name = def.Name;
		pieceConfig.Description = Tr.T(Descriptions[1]);
		pieceConfig.PieceTable = "Cultivator";
		pieceConfig.Category = "Misc";
		pieceConfig.Icon = icon;
		pieceConfig.Requirements = new RequirementConfig[1]
		{
			new RequirementConfig(def.ItemId, 3, 0, recover: false)
		};
		PieceConfig pieceConfig2 = pieceConfig;
		if (!PieceManager.Instance.AddPiece(new CustomPiece(gameObject, fixReference: true, pieceConfig2)))
		{
			throw new InvalidOperationException("Jotunn rejected " + def.SownId);
		}
		Unlocks.Saplings.Add(gameObject.name);
	}

	private static void RegisterStump(Variant def, GameObject plantPrefab, GameObject item, Mesh stump, Material material)
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab("sapling_carrot");
		if (!prefab)
		{
			throw new InvalidOperationException("Missing game prefab sapling_carrot");
		}
		GameObject gameObject = RootsModule.Clone(def.StumpId, prefab);
		Plant component = gameObject.GetComponent<Plant>();
		component.m_name = def.StumpName;
		component.m_growTime = (component.m_growTimeMax = plantPrefab.GetComponent<Pickable>().m_respawnTimeMinutes * 60f);
		component.m_grownPrefabs = new GameObject[1] { plantPrefab };
		component.m_minScale = (component.m_maxScale = 1f);
		Material material2 = new Material(material)
		{
			name = material.name + " unhealthy"
		};
		material2.color = new Color(0.6f, 0.6f, 0.6f, 1f);
		string[] array = new string[4] { "healthy", "unhealthy", "healthy_grown", "unhealthy_grown" };
		foreach (string text in array)
		{
			Transform transform = gameObject.transform.Find(text);
			List<GameObject> list = new List<GameObject>();
			foreach (Transform item2 in transform)
			{
				list.Add(item2.gameObject);
			}
			foreach (GameObject item3 in list)
			{
				UnityEngine.Object.DestroyImmediate(item3);
			}
			transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
			transform.localScale = Vector3.one * 0.7f;
			transform.GetComponent<MeshFilter>().sharedMesh = stump;
			transform.GetComponent<MeshRenderer>().sharedMaterial = (text.StartsWith("unhealthy") ? material2 : material);
		}
		CapsuleCollider component2 = gameObject.GetComponent<CapsuleCollider>();
		if ((bool)component2)
		{
			component2.radius = Mathf.Max(stump.bounds.extents.x, stump.bounds.extents.z) * 0.7f;
			component2.height = stump.bounds.size.y * 0.7f;
			component2.center = new Vector3(0f, component2.height * 0.5f, 0f);
		}
		Piece component3 = gameObject.GetComponent<Piece>();
		component3.m_name = def.StumpName;
		component3.m_resources = new Piece.Requirement[1]
		{
			new Piece.Requirement
			{
				m_resItem = item.GetComponent<ItemDrop>(),
				m_amount = 3,
				m_recover = true
			}
		};
		PrefabManager.Instance.AddPrefab(new CustomPrefab(gameObject, fixReference: false));
	}

	private static void Split(Mesh whole, out Mesh stump, out Mesh cap)
	{
		Vector3[] vertices = whole.vertices;
		Vector3[] normals = whole.normals;
		Vector2[] uv = whole.uv;
		int[] triangles = whole.GetTriangles(0);
		float y = whole.bounds.min.y;
		float num = y + whole.bounds.size.y * 0.25f;
		List<int> list = new List<int>();
		List<int> list2 = new List<int>();
		for (int i = 0; i < triangles.Length; i += 3)
		{
			int num2 = triangles[i];
			int num3 = triangles[i + 1];
			int num4 = triangles[i + 2];
			List<int> list3 = (((vertices[num2].y + vertices[num3].y + vertices[num4].y) / 3f < num) ? list : list2);
			list3.Add(num2);
			list3.Add(num3);
			list3.Add(num4);
		}
		Dictionary<(Corner, Corner), int> dictionary = new Dictionary<(Corner, Corner), int>();
		for (int j = 0; j < list.Count; j += 3)
		{
			for (int k = 0; k < 3; k++)
			{
				(Corner, Corner) key = Edge(vertices[list[j + k]], vertices[list[j + (k + 1) % 3]]);
				dictionary[key] = ((!dictionary.TryGetValue(key, out var value)) ? 1 : (value + 1));
			}
		}
		List<Vector3> list4 = new List<Vector3>(vertices);
		List<Vector3> list5 = new List<Vector3>(normals);
		List<Vector2> list6 = new List<Vector2>(uv);
		List<int> list7 = new List<int>(list);
		List<(int, int)> list8 = new List<(int, int)>();
		float num5 = y + (num - y) * 0.5f;
		Vector3 zero = Vector3.zero;
		for (int l = 0; l < list.Count; l += 3)
		{
			for (int m = 0; m < 3; m++)
			{
				int num6 = list[l + m];
				int num7 = list[l + (m + 1) % 3];
				if (dictionary[Edge(vertices[num6], vertices[num7])] == 1 && !((vertices[num6].y + vertices[num7].y) * 0.5f < num5))
				{
					list8.Add((num6, num7));
					zero += vertices[num6] + vertices[num7];
				}
			}
		}
		if (list8.Count > 0)
		{
			zero /= (float)list8.Count * 2f;
			int count = list4.Count;
			list4.Add(zero);
			list5.Add(Vector3.up);
			list6.Add(uv[list8[0].Item1]);
			foreach (var item3 in list8)
			{
				int item = item3.Item1;
				int item2 = item3.Item2;
				bool flag = Vector3.Cross(vertices[item2] - vertices[item], zero - vertices[item]).y > 0f;
				int count2 = list4.Count;
				list4.Add(vertices[item]);
				list5.Add(Vector3.up);
				list6.Add(uv[item]);
				list4.Add(vertices[item2]);
				list5.Add(Vector3.up);
				list6.Add(uv[item2]);
				list7.Add(count2);
				list7.Add(flag ? (count2 + 1) : count);
				list7.Add(flag ? count : (count2 + 1));
			}
		}
		stump = Build(whole.name + " stump", list4, list5, list6, list7);
		cap = Build(whole.name + " cap", new List<Vector3>(vertices), new List<Vector3>(normals), new List<Vector2>(uv), list2);
	}

	private static (Corner, Corner) Edge(Vector3 a, Vector3 b)
	{
		Corner corner = new Corner(a);
		Corner corner2 = new Corner(b);
		if (corner.CompareTo(corner2) > 0)
		{
			return (corner2, corner);
		}
		return (corner, corner2);
	}

	private static Mesh Build(string name, List<Vector3> vertices, List<Vector3> normals, List<Vector2> uv, List<int> triangles)
	{
		Mesh mesh = new Mesh();
		mesh.name = name;
		mesh.SetVertices(vertices);
		mesh.SetNormals(normals);
		mesh.SetUVs(0, uv);
		mesh.SetTriangles(triangles, 0);
		mesh.RecalculateBounds();
		return mesh;
	}

	private static void ReplaceMesh(MeshFilter filter, Mesh mesh, Material material)
	{
		filter.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
		filter.transform.localScale = Vector3.one;
		filter.sharedMesh = mesh;
		filter.GetComponent<MeshRenderer>().sharedMaterial = material;
		if (filter.TryGetComponent<LODGroup>(out var component))
		{
			component.RecalculateBounds();
		}
	}
}
