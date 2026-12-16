using System;
using System.Collections.Generic;
using System.IO;
using HypnoCode.Dungeons;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Pack;

public sealed class PackLook : MonoBehaviour
{
	public string Variant;

	private static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

	private static readonly Dictionary<string, GameObject> sources = new Dictionary<string, GameObject>();

	private static readonly Dictionary<string, Material[]> materials = new Dictionary<string, Material[]>();

	private static readonly Dictionary<string, Mesh> propMeshes = new Dictionary<string, Mesh>();

	internal static void Release()
	{
		meshes.Clear();
		sources.Clear();
		materials.Clear();
		propMeshes.Clear();
		PackLantern.Release();
		PackReins.Release();
	}

	private void Start()
	{
		if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
		{
			return;
		}
		try
		{
			Build();
		}
		catch (Exception ex)
		{
			Host.Log.LogError("[juki] the gear of " + name + " failed: " + ex);
		}
	}

	private static SkinnedMeshRenderer Body(GameObject root, string rendererName)
	{
		SkinnedMeshRenderer[] componentsInChildren = root.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
		foreach (SkinnedMeshRenderer skinnedMeshRenderer in componentsInChildren)
		{
			if (skinnedMeshRenderer.name != rendererName)
			{
				continue;
			}
			Transform parent = skinnedMeshRenderer.transform;
			while (parent != null && parent != root.transform)
			{
				if (parent.name == "Visual")
				{
					return skinnedMeshRenderer;
				}
				parent = parent.parent;
			}
		}
		return null;
	}

	private static Dictionary<string, Transform> Skeleton(SkinnedMeshRenderer body)
	{
		Dictionary<string, Transform> dictionary = new Dictionary<string, Transform>();
		Transform[] bones = body.bones;
		foreach (Transform transform in bones)
		{
			if (transform != null && !dictionary.ContainsKey(transform.name))
			{
				dictionary[transform.name] = transform;
			}
		}
		return dictionary;
	}

	private void Build()
	{
		PackData data = PackData.Load(Variant);
		PackKind packKind = PackKind.Find(Variant);
		GameObject prefab = ZNetScene.instance.GetPrefab(packKind.Prefab);
		SkinnedMeshRenderer skinnedMeshRenderer = Body(base.gameObject, data.Renderer);
		SkinnedMeshRenderer skinnedMeshRenderer2 = Body(prefab, data.Renderer);
		if (skinnedMeshRenderer == null || skinnedMeshRenderer2 == null)
		{
			Host.Log.LogError("[juki] " + packKind.Prefab + ": no body renderer '" + data.Renderer + "'");
			return;
		}
		Dictionary<string, Transform> dictionary = Skeleton(skinnedMeshRenderer);
		Dictionary<string, Transform> dictionary2 = Skeleton(skinnedMeshRenderer2);
		Transform[] array = new Transform[data.Bones.Length];
		Matrix4x4[] array2 = new Matrix4x4[data.Bones.Length];
		Matrix4x4 worldToLocalMatrix = prefab.transform.worldToLocalMatrix;
		Dictionary<string, PackSway.Stack> dictionary3 = new Dictionary<string, PackSway.Stack>();
		int i;
		for (i = 0; i < array.Length; i++)
		{
			PackData.SwayFit swayFit = data.Sway.Find((PackData.SwayFit w) => w.Bone == data.Bones[i]);
			Transform value;
			Transform value2;
			if (swayFit != null)
			{
				Transform transform = new GameObject("juki_" + swayFit.Bone.Substring(1)).transform;
				transform.SetParent(base.transform, worldPositionStays: false);
				transform.localPosition = swayFit.Pivot;
				transform.gameObject.layer = base.gameObject.layer;
				Rigidbody rigidbody = transform.gameObject.AddComponent<Rigidbody>();
				rigidbody.isKinematic = true;
				rigidbody.useGravity = false;
				array2[i] = Matrix4x4.Translate(swayFit.Pivot);
				array[i] = transform;
				dictionary3[swayFit.Bone] = new PackSway.Stack
				{
					Node = transform,
					Pivot = swayFit.Pivot
				};
			}
			else if (data.Bones[i].Length > 0 && dictionary.TryGetValue(data.Bones[i], out value) && dictionary2.TryGetValue(data.Bones[i], out value2))
			{
				array[i] = value;
				array2[i] = worldToLocalMatrix * value2.localToWorldMatrix;
			}
			else
			{
				if (data.Bones[i].Length > 0)
				{
					Host.Log.LogWarning("[juki] " + packKind.Prefab + ": no bone '" + data.Bones[i] + "'");
				}
				array[i] = base.transform;
				array2[i] = Matrix4x4.identity;
			}
		}
		List<PackSway.Stack> list = new List<PackSway.Stack>();
		foreach (PackData.SwayFit item in data.Sway)
		{
			if (dictionary3.TryGetValue(item.Bone, out var value3))
			{
				value3.Anchors = new PackAnchor[5];
				for (int num = 0; num < 5; num++)
				{
					value3.Anchors[num] = new PackAnchor(item.Anchors[num], array, array2);
				}
				value3.Under = new PackAnchor[item.Under.Length];
				for (int num2 = 0; num2 < item.Under.Length; num2++)
				{
					value3.Under[num2] = new PackAnchor(item.Under[num2], array, array2);
				}
				list.Add(value3);
			}
		}
		List<Collider> list2 = new List<Collider>();
		GameObject gameObject = new GameObject("juki_gear");
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		int layer = skinnedMeshRenderer.gameObject.layer;
		HashSet<string> hashSet = new HashSet<string>();
		int num3 = 0;
		int num4 = 0;
		foreach (PackData.Prop prop in data.Props)
		{
			if (hashSet.Add(prop.Asset + "|" + prop.Mesh + "|" + prop.Bone + "|" + prop.Place.GetColumn(3).ToString("F4")))
			{
				if (Put(prop, array[prop.Bone], array2[prop.Bone], layer, dictionary3.ContainsKey(data.Bones[prop.Bone]) ? list2 : null))
				{
					num3++;
				}
				else
				{
					num4++;
				}
			}
		}
		foreach (PackData.Bag bag in data.Bags)
		{
			if (!dictionary3.TryGetValue(bag.Bone, out var value4))
			{
				continue;
			}
			Transform transform2 = new GameObject("juki_bag").transform;
			transform2.SetParent(value4.Node, worldPositionStays: false);
			transform2.localPosition = bag.Tied - value4.Pivot;
			Matrix4x4 matrix4x = Matrix4x4.Translate(bag.Tied);
			foreach (PackData.Prop prop2 in bag.Props)
			{
				if (hashSet.Add(prop2.Asset + "|" + prop2.Mesh + "|bag|" + prop2.Place.GetColumn(3).ToString("F4")))
				{
					if (Put(prop2, transform2, matrix4x, layer, list2))
					{
						num3++;
					}
					else
					{
						num4++;
					}
				}
			}
			Material material = Texture(bag.Strap.Texture);
			Vector3 vector = bag.Held - bag.Tied;
			if (material != null && vector.sqrMagnitude > 0.0001f)
			{
				Transform transform3 = PackReins.Box("juki_bag_strap", transform2, bag.Strap, material, layer);
				transform3.localPosition = vector * 0.5f;
				transform3.localRotation = Quaternion.LookRotation(vector.normalized, Vector3.up);
				transform3.localScale = new Vector3(bag.Strap.Thick, bag.Strap.Width, vector.magnitude);
			}
			transform2.gameObject.AddComponent<PackBag>().Init(base.transform, vector);
		}
		foreach (PackData.Geo part in data.Parts)
		{
			Material material2 = Texture(part.Texture);
			if (material2 == null)
			{
				num4++;
				continue;
			}
			GameObject gameObject2 = new GameObject("juki_" + part.Texture);
			gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject2.layer = layer;
			SkinnedMeshRenderer skinnedMeshRenderer3 = gameObject2.AddComponent<SkinnedMeshRenderer>();
			skinnedMeshRenderer3.bones = array;
			skinnedMeshRenderer3.rootBone = base.transform;
			skinnedMeshRenderer3.sharedMesh = Skinned(Variant + "/" + part.Texture, part, array2);
			skinnedMeshRenderer3.sharedMaterial = material2;
			skinnedMeshRenderer3.updateWhenOffscreen = true;
		}
		foreach (PackData.Solid box in data.Boxes)
		{
			if (dictionary3.TryGetValue(box.Bone, out var value5))
			{
				GameObject gameObject3 = new GameObject("juki_box");
				gameObject3.transform.SetParent(value5.Node, worldPositionStays: false);
				gameObject3.transform.localPosition = box.Centre - value5.Pivot;
				gameObject3.transform.localRotation = Quaternion.Euler(box.Tilt, 0f, 0f);
				gameObject3.layer = base.gameObject.layer;
				BoxCollider boxCollider = gameObject3.AddComponent<BoxCollider>();
				boxCollider.size = box.Half * 2f;
				list2.Add(boxCollider);
			}
		}
		foreach (PackData.Lamp lamp in data.Lamps)
		{
			if (dictionary3.TryGetValue(lamp.Bone, out var value6))
			{
				Transform transform4 = new GameObject("juki_hook").transform;
				transform4.SetParent(value6.Node, worldPositionStays: false);
				transform4.localPosition = lamp.Point - value6.Pivot;
				try
				{
					PackLantern.Hang(base.transform, transform4);
				}
				catch (Exception ex)
				{
					Host.Log.LogError("[juki] a lantern could not be hung: " + ex);
				}
			}
		}
		if (list.Count > 0)
		{
			base.gameObject.AddComponent<PackSway>().Init(list, packKind.Stride);
		}
		if (list2.Count > 0)
		{
			base.gameObject.AddComponent<PackSolid>().Init(list2);
		}
		if (data.Reins.Count > 0 && data.Trace != null)
		{
			base.gameObject.AddComponent<PackReins>().Init(data, array, array2, Texture(data.Trace.Texture));
		}
		Host.Log.LogInfo("[juki] " + packKind.Prefab + " dressed: " + num3 + " props, " + data.Parts.Count + " own meshes, " + list.Count + " stacks, " + data.Bags.Count + " loose bags, " + list2.Count + " solid boxes, " + data.Lamps.Count + " lanterns, " + data.Reins.Count + " traces, " + num4 + " missing.");
	}

	private bool Put(PackData.Prop prop, Transform parent, Matrix4x4 from, int layer, List<Collider> solid)
	{
		if (!Source(prop, out var mesh, out var skin))
		{
			return false;
		}
		GameObject gameObject = new GameObject("juki_prop");
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		Set(gameObject.transform, from.inverse * prop.Place);
		GameObject gameObject2 = new GameObject(prop.Mesh);
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		Set(gameObject2.transform, prop.MeshSpace);
		int layer2 = (gameObject.layer = layer);
		gameObject2.layer = layer2;
		gameObject2.AddComponent<MeshFilter>().sharedMesh = mesh;
		gameObject2.AddComponent<MeshRenderer>().sharedMaterials = skin;
		Vector3 vector = Vector3.Scale(mesh.bounds.size, gameObject2.transform.lossyScale);
		if (solid != null && Mathf.Max(Mathf.Abs(vector.x), Mathf.Abs(vector.y), Mathf.Abs(vector.z)) >= 0.18f)
		{
			BoxCollider boxCollider = gameObject2.AddComponent<BoxCollider>();
			boxCollider.center = mesh.bounds.center;
			boxCollider.size = mesh.bounds.size;
			gameObject2.layer = base.gameObject.layer;
			solid.Add(boxCollider);
		}
		return true;
	}

	private static void Set(Transform t, Matrix4x4 m)
	{
		Vector3 vector = m.GetColumn(0);
		Vector3 vector2 = m.GetColumn(1);
		Vector3 vector3 = m.GetColumn(2);
		t.localPosition = m.GetColumn(3);
		t.localRotation = Quaternion.LookRotation(vector3.normalized, vector2.normalized);
		t.localScale = new Vector3(vector.magnitude, vector2.magnitude, vector3.magnitude);
	}

	private static Mesh Skinned(string key, PackData.Geo geo, Matrix4x4[] rest)
	{
		if (meshes.TryGetValue(key, out var value) && value != null)
		{
			return value;
		}
		int num = geo.Vertices.Length;
		Mesh mesh = new Mesh();
		mesh.vertices = geo.Vertices;
		mesh.triangles = geo.Triangles;
		mesh.RecalculateNormals();
		Vector3[] normals = mesh.normals;
		UnityEngine.Object.Destroy(mesh);
		Vector3[] array = new Vector3[2 * num];
		Vector3[] array2 = new Vector3[2 * num];
		Vector2[] array3 = new Vector2[2 * num];
		BoneWeight[] array4 = new BoneWeight[2 * num];
		for (int i = 0; i < num; i++)
		{
			BoneWeight boneWeight = new BoneWeight
			{
				boneIndex0 = geo.BoneIndex[4 * i],
				boneIndex1 = geo.BoneIndex[4 * i + 1],
				boneIndex2 = geo.BoneIndex[4 * i + 2],
				boneIndex3 = geo.BoneIndex[4 * i + 3],
				weight0 = geo.Weight[4 * i],
				weight1 = geo.Weight[4 * i + 1],
				weight2 = geo.Weight[4 * i + 2],
				weight3 = geo.Weight[4 * i + 3]
			};
			array[i] = (array[i + num] = geo.Vertices[i]);
			array3[i] = (array3[i + num] = geo.Uv[i]);
			array4[i] = (array4[i + num] = boneWeight);
			array2[i] = normals[i];
			array2[i + num] = -normals[i];
		}
		int num2 = geo.Triangles.Length;
		int[] array5 = new int[2 * num2];
		for (int j = 0; j < num2; j += 3)
		{
			array5[j] = geo.Triangles[j];
			array5[j + 1] = geo.Triangles[j + 1];
			array5[j + 2] = geo.Triangles[j + 2];
			array5[num2 + j] = geo.Triangles[j + 2] + num;
			array5[num2 + j + 1] = geo.Triangles[j + 1] + num;
			array5[num2 + j + 2] = geo.Triangles[j] + num;
		}
		Matrix4x4[] array6 = new Matrix4x4[rest.Length];
		for (int k = 0; k < rest.Length; k++)
		{
			array6[k] = rest[k].inverse;
		}
		value = new Mesh
		{
			name = "juki_" + key,
			indexFormat = IndexFormat.UInt32
		};
		value.vertices = array;
		value.normals = array2;
		value.uv = array3;
		value.triangles = array5;
		value.boneWeights = array4;
		value.bindposes = array6;
		value.RecalculateBounds();
		meshes[key] = value;
		return value;
	}

	private static GameObject Asset(string asset)
	{
		if (sources.TryGetValue(asset, out var value) && value != null)
		{
			return value;
		}
		int num = asset.IndexOf(':');
		string text = asset.Substring(0, num);
		string text2 = asset.Substring(num + 1);
		if (text == "scene")
		{
			value = ZNetScene.instance.GetPrefab(text2);
		}
		else if (text == "path")
		{
			value = WaterSource.LoadByPath(text2);
		}
		else
		{
			GameObject gameObject = WaterSource.LoadByPath("/Vendor_BlackForest.prefab");
			Transform transform = ((gameObject != null) ? gameObject.transform.Find(text2) : null);
			value = ((transform != null) ? transform.gameObject : null);
		}
		if (value != null)
		{
			sources[asset] = value;
		}
		return value;
	}

	private static GameObject InCamp(string asset)
	{
		if (!asset.StartsWith("path:/", StringComparison.Ordinal))
		{
			return null;
		}
		string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(asset.Substring(6));
		GameObject gameObject = WaterSource.LoadByPath("/Vendor_BlackForest.prefab");
		if (gameObject != null)
		{
			Transform[] componentsInChildren = gameObject.GetComponentsInChildren<Transform>(includeInactive: true);
			foreach (Transform transform in componentsInChildren)
			{
				if (transform.name == fileNameWithoutExtension || transform.name.StartsWith(fileNameWithoutExtension + " (", StringComparison.Ordinal))
				{
					return transform.gameObject;
				}
			}
		}
		return null;
	}

	private static bool Source(PackData.Prop prop, out Mesh mesh, out Material[] skin)
	{
		string key = prop.Asset + "|" + prop.Mesh;
		if (propMeshes.TryGetValue(key, out mesh) && mesh != null && materials.TryGetValue(key, out skin))
		{
			return true;
		}
		mesh = null;
		skin = null;
		GameObject gameObject = Asset(prop.Asset) ?? InCamp(prop.Asset);
		if (gameObject != null)
		{
			MeshFilter[] componentsInChildren = gameObject.GetComponentsInChildren<MeshFilter>(includeInactive: true);
			foreach (MeshFilter meshFilter in componentsInChildren)
			{
				if (!(meshFilter.sharedMesh == null) && !(meshFilter.sharedMesh.name != prop.Mesh))
				{
					MeshRenderer component = meshFilter.GetComponent<MeshRenderer>();
					if (!(component == null))
					{
						mesh = meshFilter.sharedMesh;
						skin = component.sharedMaterials;
						propMeshes[key] = mesh;
						materials[key] = skin;
						return true;
					}
				}
			}
		}
		Host.Log.LogWarning("[juki] the game has no mesh '" + prop.Mesh + "' in " + prop.Asset);
		return false;
	}

	private static Material Texture(string key)
	{
		if (materials.TryGetValue("texture:" + key, out var value) && value[0] != null)
		{
			return value[0];
		}
		GameObject gameObject;
		if (key == "lox")
		{
			gameObject = ZNetScene.instance.GetPrefab("Lox");
		}
		else
		{
			gameObject = ((key == "svin") ? ZNetScene.instance.GetPrefab("Asksvin") : WaterSource.LoadByPath("/trader_wagon.prefab"));
		}
		string text;
		if (key == "lox")
		{
			text = "testloxsaddle_m";
		}
		else
		{
			text = ((key == "svin") ? "asksvinsaddle_mat" : "vagon");
		}
		if (gameObject != null)
		{
			Renderer[] componentsInChildren = gameObject.GetComponentsInChildren<Renderer>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				Material[] sharedMaterials = componentsInChildren[i].sharedMaterials;
				foreach (Material material in sharedMaterials)
				{
					if (material != null && string.Equals(material.name, text, StringComparison.OrdinalIgnoreCase))
					{
						materials["texture:" + key] = new Material[1] { material };
						return material;
					}
				}
			}
		}
		Host.Log.LogWarning("[juki] the game has no material '" + text + "'");
		return null;
	}
}
