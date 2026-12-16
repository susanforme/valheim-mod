using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HypnoCode.Dungeons;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Roots;

internal static class Rowan
{
	internal const string ItemPrefab = "IT_RowanBunch";

	internal const string SaplingPrefab = "IT_RowanSapling";

	internal static readonly string[] BushPrefabs = new string[2] { "IT_RowanBush1", "IT_RowanBush2" };

	internal const string ItemName = "Rowan Bunch";

	internal const string BushName = "Rowan Bush";

	internal const string SaplingName = "Rowan Sapling";

	internal static readonly string[] Names = new string[3]
	{
		Tr.N("Rowan Bunch"),
		Tr.N("Rowan Bush"),
		Tr.N("Rowan Sapling")
	};

	internal static readonly string[] Descriptions = new string[2]
	{
		Tr.N("A tight bunch of orange rowan berries."),
		Tr.N("Plant on cultivated ground. Grows into a rowan bush.")
	};

	private const float BunchWidth = 0.48f;

	private static readonly string[] BeechPrefabs = new string[2] { "Beech_small1", "Beech_small2" };

	private static readonly string[] FruitMeshes = new string[2] { "rowan_bush1", "rowan_bush2" };

	internal static void Register(Action<string> error)
	{
		try
		{
			GameObject gameObject = Vanilla("RaspberryBush");
			GameObject template = Vanilla("Raspberry");
			GameObject[] array = BeechPrefabs.Select(Vanilla).ToArray();
			Material material = FruitMaterial(gameObject.GetComponent<Pickable>().m_hideWhenPicked.GetComponentInChildren<MeshRenderer>(includeInactive: true).sharedMaterial);
			string[] array2 = new string[2] { "_SwayDistance", "_RippleDistance" };
			foreach (string name in array2)
			{
				if (material.HasProperty(name))
				{
					material.SetFloat(name, 0f);
				}
			}
			GameObject item = MakeItem(template, material);
			GameObject[] array3 = new GameObject[BushPrefabs.Length];
			for (int j = 0; j < BushPrefabs.Length; j++)
			{
				array3[j] = MakeBush(gameObject, array[j], item, j);
			}
			MakeSapling(array3);
			RootsModule.Log("Rowan registered: IT_RowanBunch, " + string.Join(", ", BushPrefabs) + " and IT_RowanSapling.");
		}
		catch (Exception ex)
		{
			error("Rowan registration failed: " + ex);
		}
	}

	private static GameObject Vanilla(string name)
	{
		return PrefabManager.Instance.GetPrefab(name) ?? throw new InvalidOperationException("Missing prefab " + name);
	}

	private static Material FruitMaterial(Material template)
	{
		Texture2D texture2D = WildKit.Texture("rowan_palette.png");
		if (!texture2D)
		{
			throw new InvalidOperationException("Missing rowan palette");
		}
		Material material = new Material(template)
		{
			name = "IT Rowan"
		};
		material.mainTexture = texture2D;
		material.mainTextureScale = Vector2.one;
		material.mainTextureOffset = Vector2.zero;
		string[] array = new string[2] { "_Color", "_BaseColor" };
		foreach (string name in array)
		{
			if (material.HasProperty(name))
			{
				material.SetColor(name, Color.white);
			}
		}
		array = new string[3] { "_BumpMap", "_MetallicGlossMap", "_EmissionMap" };
		foreach (string name2 in array)
		{
			if (material.HasProperty(name2))
			{
				material.SetTexture(name2, null);
			}
		}
		if (material.HasProperty("_EmissionColor"))
		{
			material.SetColor("_EmissionColor", Color.black);
		}
		array = new string[3] { "_NORMALMAP", "_METALLICGLOSSMAP", "_EMISSION" };
		foreach (string keyword in array)
		{
			material.DisableKeyword(keyword);
		}
		array = new string[2] { "_Glossiness", "_Metallic" };
		foreach (string name3 in array)
		{
			if (material.HasProperty(name3))
			{
				material.SetFloat(name3, 0f);
			}
		}
		return material;
	}

	private static GameObject MakeItem(GameObject template, Material material)
	{
		GameObject gameObject = RootsModule.Clone("IT_RowanBunch", template);
		ItemDrop component = gameObject.GetComponent<ItemDrop>();
		ItemDrop.ItemData.SharedData sharedData = WildKit.Copy(component.m_itemData.m_shared);
		Sprite sprite = WildKit.Icon("rowan_icon.png");
		if (!sprite)
		{
			throw new InvalidOperationException("Missing rowan icon");
		}
		sharedData.m_name = "Rowan Bunch";
		sharedData.m_description = Tr.T(Descriptions[0]);
		sharedData.m_itemType = ItemDrop.ItemData.ItemType.Consumable;
		sharedData.m_food = 20f;
		sharedData.m_foodStamina = 20f;
		sharedData.m_foodEitr = 15f;
		sharedData.m_consumeStatusEffect = null;
		sharedData.m_icons = new Sprite[1] { sprite };
		ItemKit.Apply(sharedData, "IT_RowanBunch", ItemRole.Loot);
		component.m_itemData = new ItemDrop.ItemData
		{
			m_shared = sharedData,
			m_dropPrefab = gameObject
		};
		ClearRenderers(gameObject);
		Transform transform = gameObject.transform.Find("attach");
		if ((bool)transform)
		{
			transform.localPosition = Vector3.zero;
			transform.localScale = Vector3.one;
		}
		MeshRenderer meshRenderer = AddMesh(transform ? transform : gameObject.transform, "rowan_bunch", material);
		Bounds bounds = meshRenderer.GetComponent<MeshFilter>().sharedMesh.bounds;
		float num = 0.48f / Mathf.Max(bounds.size.x, bounds.size.z);
		meshRenderer.transform.localScale = Vector3.one * num;
		meshRenderer.transform.localPosition = new Vector3(0f - bounds.center.x, 0f - bounds.min.y, 0f - bounds.center.z) * num;
		BoxCollider componentInChildren = gameObject.GetComponentInChildren<BoxCollider>(includeInactive: true);
		if ((bool)componentInChildren)
		{
			componentInChildren.center = componentInChildren.transform.InverseTransformPoint(meshRenderer.transform.TransformPoint(bounds.center));
			componentInChildren.size = componentInChildren.transform.InverseTransformVector(meshRenderer.transform.TransformVector(bounds.size));
		}
		if (!ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false)))
		{
			throw new InvalidOperationException("Item registration rejected: IT_RowanBunch");
		}
		return gameObject;
	}

	private static void MakeSapling(GameObject[] bushes)
	{
		GameObject gameObject = RootsModule.Clone("IT_RowanSapling", Vanilla("Beech_Sapling"));
		Plant component = gameObject.GetComponent<Plant>();
		component.m_name = "Rowan Sapling";
		component.m_growTime = (component.m_growTimeMax = 4500f);
		component.m_grownPrefabs = bushes;
		component.m_minScale = (component.m_maxScale = 1f);
		component.m_growRadius = 0.75f;
		component.m_needCultivatedGround = true;
		component.m_biome = Heightmap.Biome.Meadows | Heightmap.Biome.BlackForest | Heightmap.Biome.Plains;
		component.m_destroyIfCantGrow = false;
		Piece component2 = gameObject.GetComponent<Piece>();
		component2.m_name = "Rowan Sapling";
		component2.m_cultivatedGroundOnly = true;
		component2.m_spaceRequirement = 0.75f;
		PieceConfig pieceConfig = new PieceConfig();
		pieceConfig.Name = "Rowan Sapling";
		pieceConfig.Description = Tr.T(Descriptions[1]);
		pieceConfig.PieceTable = "Cultivator";
		pieceConfig.Category = "Misc";
		pieceConfig.Requirements = new RequirementConfig[2]
		{
			new RequirementConfig("IT_RowanBunch", 3),
			new RequirementConfig("BeechSeeds", 1)
		};
		PieceConfig pieceConfig2 = pieceConfig;
		if (!PieceManager.Instance.AddPiece(new CustomPiece(gameObject, fixReference: true, pieceConfig2)))
		{
			throw new InvalidOperationException("Piece registration rejected: IT_RowanSapling");
		}
		Unlocks.Saplings.Add(gameObject.name);
	}

	private static GameObject MakeBush(GameObject template, GameObject beech, GameObject item, int variant)
	{
		GameObject gameObject = RootsModule.Clone(BushPrefabs[variant], template);
		Pickable component = gameObject.GetComponent<Pickable>();
		UnityEngine.Object.DestroyImmediate(component.m_hideWhenPicked);
		ClearRenderers(gameObject);
		DropOnDestroyed[] componentsInChildren = gameObject.GetComponentsInChildren<DropOnDestroyed>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
		}
		GameObject gameObject2 = new GameObject("Rowan fruit");
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		LODGroup lODGroup = gameObject.AddComponent<LODGroup>();
		LODGroup component2 = beech.GetComponent<LODGroup>();
		lODGroup.fadeMode = component2.fadeMode;
		lODGroup.animateCrossFading = component2.animateCrossFading;
		lODGroup.size = component2.size;
		lODGroup.localReferencePoint = component2.localReferencePoint;
		LOD[] lODs = component2.GetLODs();
		for (int j = 0; j < lODs.Length; j++)
		{
			LOD lOD = lODs[j];
			MeshRenderer meshRenderer = lOD.renderers.OfType<MeshRenderer>().Single();
			Renderer renderer = CopyBeechRenderer(meshRenderer, gameObject.transform);
			string text = FruitMeshes[variant] + "_lod" + j;
			Material material = FruitMaterial(meshRenderer.sharedMaterials[0]);
			material.SetFloat("_AddSnow", 0f);
			MeshRenderer meshRenderer2 = AddMesh(gameObject2.transform, text, material);
			CopyLocalTransform(meshRenderer.transform, meshRenderer2.transform);
			MeshFilter component3 = renderer.GetComponent<MeshFilter>();
			component3.sharedMesh = MountFruit(fruit: meshRenderer2.GetComponent<MeshFilter>().sharedMesh, source: component3.sharedMesh, meshName: text);
			lOD.renderers = new Renderer[2] { renderer, meshRenderer2 };
			lODs[j] = lOD;
		}
		lODGroup.SetLODs(lODs);
		AddReach(gameObject, lODs[0].renderers[0]);
		component.m_itemPrefab = item;
		component.m_hideWhenPicked = gameObject2;
		component.m_overrideName = "Rowan Bush";
		component.m_amount = (component.m_minAmountScaled = 1);
		component.m_dontScale = true;
		component.m_harvestable = false;
		component.m_pickRaiseSkill = Skills.SkillType.None;
		component.m_maxLevelBonusChance = 0f;
		component.m_extraDrops = new DropTable();
		component.m_defaultPicked = false;
		component.m_defaultEnabled = true;
		PrefabManager.Instance.AddPrefab(new CustomPrefab(gameObject, fixReference: false));
		return gameObject;
	}

	private static void AddReach(GameObject bush, Renderer tree)
	{
		Bounds bounds = tree.GetComponent<MeshFilter>().sharedMesh.bounds;
		Transform transform = tree.transform;
		Vector3 center = transform.localPosition + transform.localRotation * Vector3.Scale(bounds.center, transform.localScale);
		Vector3 vector = Vector3.Scale(bounds.size, transform.localScale);
		GameObject gameObject = new GameObject("Rowan reach");
		gameObject.layer = LayerMask.NameToLayer("item");
		gameObject.transform.SetParent(bush.transform, worldPositionStays: false);
		CapsuleCollider capsuleCollider = gameObject.AddComponent<CapsuleCollider>();
		capsuleCollider.center = center;
		capsuleCollider.height = Mathf.Abs(vector.y);
		capsuleCollider.radius = Mathf.Max(Mathf.Abs(vector.x), Mathf.Abs(vector.z)) * 0.5f;
		capsuleCollider.isTrigger = true;
	}

	private static void ClearRenderers(GameObject obj)
	{
		LODGroup[] componentsInChildren = obj.GetComponentsInChildren<LODGroup>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
		}
		MeshRenderer[] componentsInChildren2 = obj.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren2[i]);
		}
		MeshFilter[] componentsInChildren3 = obj.GetComponentsInChildren<MeshFilter>(includeInactive: true);
		for (int i = 0; i < componentsInChildren3.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren3[i]);
		}
	}

	private static MeshRenderer AddMesh(Transform parent, string name, Material material)
	{
		Mesh mesh = HypnoCode.Dungeons.Models.Mesh(name);
		if (!mesh)
		{
			throw new InvalidOperationException("Missing mesh " + name);
		}
		GameObject gameObject = new GameObject(name);
		gameObject.layer = parent.gameObject.layer;
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
		MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
		meshRenderer.sharedMaterial = material;
		return meshRenderer;
	}

	private static Renderer CopyBeechRenderer(MeshRenderer source, Transform parent)
	{
		GameObject gameObject = new GameObject(source.name)
		{
			layer = source.gameObject.layer
		};
		Transform transform = gameObject.transform;
		transform.SetParent(parent, worldPositionStays: false);
		CopyLocalTransform(source.transform, transform);
		gameObject.AddComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
		MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
		meshRenderer.sharedMaterials = source.sharedMaterials;
		meshRenderer.shadowCastingMode = source.shadowCastingMode;
		meshRenderer.receiveShadows = source.receiveShadows;
		return meshRenderer;
	}

	private static void CopyLocalTransform(Transform source, Transform target)
	{
		target.localPosition = source.localPosition;
		target.localRotation = source.localRotation;
		target.localScale = source.localScale;
	}

	private static Mesh MountFruit(Mesh source, Mesh fruit, string meshName)
	{
		int[] triangles = source.GetTriangles(0);
		List<Vector3> list = new List<Vector3>(source.vertices);
		List<Vector3> list2 = new List<Vector3>(source.normals);
		List<Vector4> list3 = new List<Vector4>(source.tangents);
		List<Vector2> list4 = new List<Vector2>(source.uv);
		Vector3[] vertices = fruit.vertices;
		Vector3[] normals = fruit.normals;
		Vector4[] array = Enumerable.Repeat(new Vector4(1f, 0f, 0f, 1f), fruit.vertexCount).ToArray();
		byte[] buffer = HypnoCode.Dungeons.Models.Raw(meshName + ".mounts") ?? throw new InvalidOperationException("Missing branch attachment data " + meshName);
		Dictionary<int, int> dictionary = new Dictionary<int, int>();
		using (BinaryReader binaryReader = new BinaryReader(new MemoryStream(buffer)))
		{
			int num = binaryReader.ReadInt32();
			for (int i = 0; i < num; i++)
			{
				int num2 = 3 * binaryReader.ReadInt32();
				int index = triangles[num2];
				int index2 = triangles[num2 + 1];
				int index3 = triangles[num2 + 2];
				float num3 = binaryReader.ReadSingle();
				float num4 = binaryReader.ReadSingle();
				float num5 = binaryReader.ReadSingle();
				int num6 = binaryReader.ReadInt32();
				Vector3 vector = list[index] * num3 + list[index2] * num4 + list[index3] * num5;
				if ((vector - vertices[num6]).sqrMagnitude > 1E-06f)
				{
					throw new InvalidOperationException("Beech branch geometry does not match " + meshName);
				}
				Vector3 normalized = (list2[index] * num3 + list2[index2] * num4 + list2[index3] * num5).normalized;
				Vector4 vector2 = list3[index] * num3 + list3[index2] * num4 + list3[index3] * num5;
				dictionary.Add(num2, list.Count);
				list.Add(vector);
				list2.Add(normalized);
				list3.Add(vector2);
				list4.Add(list4[index] * num3 + list4[index2] * num4 + list4[index3] * num5);
				vertices[num6] = vector;
				normals[num6] = normalized;
				array[num6] = vector2;
			}
		}
		List<int> list5 = new List<int>(triangles.Length + dictionary.Count * 6);
		for (int j = 0; j < triangles.Length; j += 3)
		{
			int num7 = triangles[j];
			int num8 = triangles[j + 1];
			int num9 = triangles[j + 2];
			if (dictionary.TryGetValue(j, out var value))
			{
				list5.AddRange(new int[9] { num7, num8, value, num8, num9, value, num9, num7, value });
			}
			else
			{
				list5.AddRange(new int[3] { num7, num8, num9 });
			}
		}
		Mesh mesh = new Mesh
		{
			name = meshName + " beech",
			subMeshCount = source.subMeshCount
		};
		mesh.SetVertices(list);
		mesh.SetNormals(list2);
		mesh.SetTangents(list3);
		mesh.SetUVs(0, list4);
		mesh.SetTriangles(list5, 0);
		for (int k = 1; k < source.subMeshCount; k++)
		{
			mesh.SetTriangles(source.GetTriangles(k), k);
		}
		mesh.bounds = source.bounds;
		fruit.vertices = vertices;
		fruit.normals = normals;
		fruit.tangents = array;
		return mesh;
	}
}
