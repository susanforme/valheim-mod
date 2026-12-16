using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Armor;

internal static class BfGear
{
	private sealed class Item
	{
		public string Id;

		public string Vanilla;

		public string Slot;

		public string Bin;

		public string Icon;

		public string NameEn;

		public string DescEn;
	}

	private sealed class ItemMeshes
	{
		public Mesh Male;

		public Mesh Female;

		public Mesh Ground;
	}

	[HarmonyPatch(typeof(Terminal), "InitTerminal")]
	internal static class TermPatch
	{
		private static void Postfix()
		{
			new Terminal.ConsoleCommand("bf", "Black Forest set: diag | cull <0|1|2> | twosided <0|1> | flip", (Terminal.ConsoleEventArgs args) =>
			{
				Command(args);
			}, isCheat: true);
		}
	}

	[HarmonyPatch(typeof(ObjectDB), "Awake")]
	internal static class DbAwakePatch
	{
		private static void Postfix(ObjectDB __instance)
		{
			try
			{
				RegisterIn(__instance);
			}
			catch (Exception ex)
			{
				Plugin.Log.LogError("Black Forest registration: " + ex);
			}
		}
	}

	[HarmonyPatch(typeof(ObjectDB), "CopyOtherDB")]
	internal static class DbCopyPatch
	{
		private static void Postfix(ObjectDB __instance)
		{
			try
			{
				RegisterIn(__instance);
			}
			catch (Exception ex)
			{
				Plugin.Log.LogError("Black Forest registration: " + ex);
			}
		}
	}

	[HarmonyPatch(typeof(ZNetScene), "Awake")]
	internal static class SceneAwakePatch
	{
		private static void Prefix(ZNetScene __instance)
		{
			try
			{
				if (ObjectDB.instance != null)
				{
					EnsureBuilt(ObjectDB.instance);
				}
				foreach (KeyValuePair<string, GameObject> item in built)
				{
					if (!__instance.m_prefabs.Contains(item.Value))
					{
						__instance.m_prefabs.Add(item.Value);
					}
				}
			}
			catch (Exception ex)
			{
				Plugin.Log.LogError("Black Forest scene registration: " + ex);
			}
		}
	}

	private static Harmony harmony;

	private static GameObject container;

	private static readonly Dictionary<string, GameObject> built = new Dictionary<string, GameObject>();

	private static readonly Dictionary<string, Recipe> recipes = new Dictionary<string, Recipe>();

	private static Matrix4x4[] bind;

	private static Texture2D atlas;

	private static Texture2D legsTex;

	private static Texture2D chestTex;

	private static Material worn;

	private static bool failed;

	private static readonly Item[] Items = new Item[3]
	{
		new Item
		{
			Id = "IT_BlackForestHood",
			Vanilla = "HelmetLeather",
			Slot = "helmet",
			Bin = "bf_helmet.bin",
			Icon = "bf_icon_helmet.png",
			NameEn = "Black Forest Hood",
			DescEn = "A stitched leather hood with a high collar.",
		},
		new Item
		{
			Id = "IT_BlackForestJerkin",
			Vanilla = "ArmorLeatherChest",
			Slot = "chest",
			Bin = "bf_chest.bin",
			Icon = "bf_icon_chest.png",
			NameEn = "Black Forest Jerkin",
			DescEn = "A laced leather jerkin with brass buckles, a thick belt and heavy bracers.",
		},
		new Item
		{
			Id = "IT_BlackForestLegs",
			Vanilla = "ArmorLeatherLegs",
			Slot = "legs",
			Bin = "bf_legs.bin",
			Icon = "bf_icon_legs.png",
			NameEn = "Black Forest Trousers",
			DescEn = "Dyed leather trousers and tall buckled boots.",
		}
	};

	private const string BundleName = "tdl_blackforest";

	internal static void Start()
	{
	}

	internal static void Stop()
	{
		harmony?.UnpatchSelf();
	}

	private static AssetBundle Bundle()
	{
		return ExternalAssets.Bundle("tdl_blackforest");
	}

	private static byte[] Resource(string name)
	{
		return ExternalAssets.Blob(Bundle(), Path.GetFileNameWithoutExtension(name)) ?? throw new FileNotFoundException("missing " + name + " in the bundle tdl_blackforest");
	}

	private static Texture2D LoadTexture(string file, bool compress)
	{
		Texture2D texture2D = Bundle().LoadAsset<Texture2D>(Path.GetFileNameWithoutExtension(file));
		if (texture2D == null)
		{
			throw new FileNotFoundException("missing texture " + file + " in the bundle tdl_blackforest");
		}
		return texture2D;
	}

	private static Sprite LoadIcon(string file)
	{
		Texture2D texture2D = Bundle().LoadAsset<Texture2D>(Path.GetFileNameWithoutExtension(file));
		if (texture2D == null)
		{
			throw new FileNotFoundException("missing icon " + file + " in the bundle tdl_blackforest");
		}
		return Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f), 100f);
	}

	private static Matrix4x4[] LoadBind()
	{
		byte[] value = Resource("bf_bindposes.bin");
		Matrix4x4[] array = new Matrix4x4[53];
		for (int i = 0; i < 53; i++)
		{
			for (int j = 0; j < 4; j++)
			{
				for (int k = 0; k < 4; k++)
				{
					array[i][j, k] = BitConverter.ToSingle(value, (i * 16 + j * 4 + k) * 4);
				}
			}
		}
		return array;
	}

	private static ItemMeshes ReadMeshes(string bin, string name)
	{
		using BinaryReader binaryReader = new BinaryReader(new MemoryStream(Resource(bin)));
		if (new string(binaryReader.ReadChars(4)) != "BFM1")
		{
			throw new Exception("bad file " + bin);
		}
		int num = binaryReader.ReadInt32();
		int num2 = binaryReader.ReadInt32();
		Vector2[] array = new Vector2[num];
		for (int i = 0; i < num; i++)
		{
			array[i] = new Vector2(binaryReader.ReadSingle(), binaryReader.ReadSingle());
		}
		int[] array2 = new int[num2 * 3];
		for (int j = 0; j < array2.Length; j++)
		{
			array2[j] = binaryReader.ReadInt32();
		}
		ItemMeshes itemMeshes = new ItemMeshes();
		for (int k = 0; k < 2; k++)
		{
			Vector3[] array3 = new Vector3[num];
			for (int l = 0; l < num; l++)
			{
				array3[l] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
			}
			Vector3[] array4 = new Vector3[num];
			for (int m = 0; m < num; m++)
			{
				array4[m] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
			}
			byte[] array5 = binaryReader.ReadBytes(num * 4);
			float[] array6 = new float[num * 4];
			for (int n = 0; n < array6.Length; n++)
			{
				array6[n] = binaryReader.ReadSingle();
			}
			BoneWeight[] array7 = new BoneWeight[num];
			for (int num3 = 0; num3 < num; num3++)
			{
				array7[num3] = new BoneWeight
				{
					boneIndex0 = array5[num3 * 4],
					boneIndex1 = array5[num3 * 4 + 1],
					boneIndex2 = array5[num3 * 4 + 2],
					boneIndex3 = array5[num3 * 4 + 3],
					weight0 = array6[num3 * 4],
					weight1 = array6[num3 * 4 + 1],
					weight2 = array6[num3 * 4 + 2],
					weight3 = array6[num3 * 4 + 3]
				};
			}
			Mesh mesh = new Mesh
			{
				name = name + ((k == 0) ? "_male" : "_female")
			};
			mesh.vertices = array3;
			mesh.normals = array4;
			mesh.uv = array;
			mesh.triangles = array2;
			mesh.boneWeights = array7;
			mesh.bindposes = bind;
			mesh.RecalculateBounds();
			if (k == 0)
			{
				itemMeshes.Male = mesh;
			}
			else
			{
				itemMeshes.Female = mesh;
			}
		}
		Vector3[] array8 = new Vector3[num];
		for (int num4 = 0; num4 < num; num4++)
		{
			array8[num4] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
		}
		Vector3[] array9 = new Vector3[num];
		for (int num5 = 0; num5 < num; num5++)
		{
			array9[num5] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
		}
		Mesh mesh2 = new Mesh
		{
			name = name + "_ground"
		};
		mesh2.vertices = array8;
		mesh2.normals = array9;
		mesh2.uv = array;
		mesh2.triangles = array2;
		mesh2.RecalculateBounds();
		itemMeshes.Ground = mesh2;
		return itemMeshes;
	}

	private static Material MakeWorn(ObjectDB db)
	{
		GameObject itemPrefab = db.GetItemPrefab("HelmetLeather");
		Material material = null;
		if (itemPrefab != null)
		{
			Renderer[] componentsInChildren = itemPrefab.GetComponentsInChildren<Renderer>(includeInactive: true);
			foreach (Renderer renderer in componentsInChildren)
			{
				if (renderer is MeshRenderer && renderer.sharedMaterial != null && renderer.sharedMaterial.shader != null && renderer.sharedMaterial.shader.name == "Custom/Creature")
				{
					material = renderer.sharedMaterial;
					break;
				}
			}
		}
		if (material == null)
		{
			throw new Exception("no vanilla material to copy");
		}
		Material material2 = new Material(material)
		{
			name = "IT_BlackForest_mat"
		};
		material2.SetTexture("_MainTex", atlas);
		if (material2.HasProperty("_BumpMap"))
		{
			material2.SetTexture("_BumpMap", Texture2D.normalTexture);
		}
		if (material2.HasProperty("_BumpScale"))
		{
			material2.SetFloat("_BumpScale", 1f);
		}
		if (material2.HasProperty("_Color"))
		{
			material2.SetColor("_Color", Color.white);
		}
		if (material2.HasProperty("_Glossiness"))
		{
			material2.SetFloat("_Glossiness", 0.08f);
		}
		if (material2.HasProperty("_GlossMapScale"))
		{
			material2.SetFloat("_GlossMapScale", 0.08f);
		}
		if (material2.HasProperty("_SmoothnessTextureChannel"))
		{
			material2.SetFloat("_SmoothnessTextureChannel", 0f);
		}
		if (material2.HasProperty("_MetalGloss"))
		{
			material2.SetFloat("_MetalGloss", 0f);
		}
		if (material2.HasProperty("_Metallic"))
		{
			material2.SetFloat("_Metallic", 0f);
		}
		Plugin.Log.LogInfo("Black Forest material: " + material.name + " shader " + material2.shader.name + " queue " + material2.renderQueue + " cull " + (material2.HasProperty("_Cull") ? material2.GetFloat("_Cull").ToString() : "-") + " keywords [" + string.Join(",", material2.shaderKeywords) + "]");
		return material2;
	}

	private static GameObject SkinnedHolder(GameObject root, ItemMeshes meshes)
	{
		GameObject holder = new GameObject("attach_skin");
		holder.transform.SetParent(root.transform, worldPositionStays: false);
		BfGenderVariant bfGenderVariant = holder.AddComponent<BfGenderVariant>();
		bfGenderVariant.male = Make("male", meshes.Male);
		bfGenderVariant.female = Make("female", meshes.Female);
		holder.SetActive(value: false);
		return holder;
		SkinnedMeshRenderer Make(string nm, Mesh mesh)
		{
			GameObject gameObject = new GameObject(nm);
			gameObject.transform.SetParent(holder.transform, worldPositionStays: false);
			SkinnedMeshRenderer skinnedMeshRenderer = gameObject.AddComponent<SkinnedMeshRenderer>();
			skinnedMeshRenderer.sharedMesh = mesh;
			skinnedMeshRenderer.sharedMaterial = worn;
			skinnedMeshRenderer.updateWhenOffscreen = true;
			skinnedMeshRenderer.quality = SkinQuality.Bone4;
			skinnedMeshRenderer.shadowCastingMode = ShadowCastingMode.On;
			skinnedMeshRenderer.receiveShadows = true;
			return skinnedMeshRenderer;
		}
	}

	private static GameObject Build(ObjectDB db, Item it)
	{
		GameObject itemPrefab = db.GetItemPrefab(it.Vanilla);
		if (itemPrefab == null)
		{
			throw new Exception("vanilla item " + it.Vanilla + " not found");
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(itemPrefab, container.transform);
		gameObject.name = it.Id;
		ItemDrop component = gameObject.GetComponent<ItemDrop>();
		ItemDrop.ItemData.SharedData shared = component.m_itemData.m_shared;
		ArmorWords.Attach(shared, it.Id, it.NameEn, it.DescEn);
		shared.m_icons = new Sprite[1] { LoadIcon(it.Icon) };
		SetPerks.Apply(shared, it.Id);
		component.m_itemData.m_dropPrefab = gameObject;
		ItemMeshes itemMeshes = ReadMeshes(it.Bin, it.Id);
		string[] array = new string[3] { "attach", "attach_skin", "collider" };
		foreach (string n in array)
		{
			Transform transform = gameObject.transform.Find(n);
			if (transform != null)
			{
				UnityEngine.Object.DestroyImmediate(transform.gameObject);
			}
		}
		SkinnedHolder(gameObject, itemMeshes);
		Transform transform2 = null;
		MeshFilter[] componentsInChildren = gameObject.GetComponentsInChildren<MeshFilter>(includeInactive: true);
		int i = 0;
		if (i < componentsInChildren.Length)
		{
			transform2 = componentsInChildren[i].transform;
		}
		if (transform2 == null)
		{
			GameObject gameObject2 = new GameObject("log");
			gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject2.AddComponent<MeshFilter>();
			gameObject2.AddComponent<MeshRenderer>();
			transform2 = gameObject2.transform;
		}
		transform2.localPosition = Vector3.zero;
		transform2.localRotation = Quaternion.identity;
		transform2.localScale = Vector3.one;
		transform2.GetComponent<MeshFilter>().sharedMesh = itemMeshes.Ground;
		transform2.GetComponent<MeshRenderer>().sharedMaterial = worn;
		int num = gameObject.layer;
		if (num == 0)
		{
			num = LayerMask.NameToLayer("item");
		}
		Transform[] componentsInChildren2 = transform2.GetComponentsInChildren<Transform>(includeInactive: true);
		for (i = 0; i < componentsInChildren2.Length; i++)
		{
			componentsInChildren2[i].gameObject.layer = num;
		}
		gameObject.layer = num;
		if (it.Slot == "legs" && shared.m_armorMaterial != null)
		{
			Material material = new Material(shared.m_armorMaterial)
			{
				name = "IT_BlackForest_legs"
			};
			material.SetTexture("_LegsTex", legsTex);
			material.SetTexture("_LegsBumpMap", null);
			material.SetTexture("_LegsMetal", null);
			shared.m_armorMaterial = material;
		}
		else if (it.Slot == "chest" && shared.m_armorMaterial != null)
		{
			Material material2 = new Material(shared.m_armorMaterial)
			{
				name = "IT_BlackForest_chest"
			};
			material2.SetTexture("_ChestTex", chestTex);
			material2.SetTexture("_ChestBumpMap", null);
			material2.SetTexture("_ChestMetal", null);
			shared.m_armorMaterial = material2;
		}
		ArmorPresentation.Apply(gameObject, transform2, ArmorPresentation.GroundStyle.Leather);
		return gameObject;
	}

	private static void EnsureBuilt(ObjectDB db)
	{
		if (failed || built.Count == Items.Length || db == null || db.GetItemPrefab("HelmetLeather") == null)
		{
			return;
		}
		try
		{
			if (container == null)
			{
				container = new GameObject("IT_BlackForestContainer");
				container.SetActive(value: false);
				UnityEngine.Object.DontDestroyOnLoad(container);
			}
			bind = bind ?? LoadBind();
			atlas = atlas ?? LoadTexture("bf_atlas.png", compress: true);
			legsTex = legsTex ?? LoadTexture("bf_legs_tex.png", compress: true);
			chestTex = chestTex ?? LoadTexture("bf_chest_tex.png", compress: true);
			worn = worn ?? MakeWorn(db);
			Item[] items = Items;
			foreach (Item item in items)
			{
				if (!built.ContainsKey(item.Id))
				{
					GameObject value = Build(db, item);
					built[item.Id] = value;
				}
			}
			Plugin.Log.LogInfo("Black Forest: built " + built.Count + " items");
		}
		catch (Exception ex)
		{
			failed = true;
			Plugin.Log.LogError("Black Forest build failed: " + ex);
		}
	}

	private static void RegisterIn(ObjectDB db)
	{
		EnsureBuilt(db);
		if (failed || built.Count == 0)
		{
			return;
		}
		bool flag = false;
		foreach (KeyValuePair<string, GameObject> item in built)
		{
			if (!db.m_items.Contains(item.Value))
			{
				db.m_items.Add(item.Value);
				flag = true;
			}
		}
		foreach (KeyValuePair<string, Recipe> recipe in recipes)
		{
			if (!db.m_recipes.Contains(recipe.Value))
			{
				db.m_recipes.Add(recipe.Value);
				flag = true;
			}
		}
		if (flag)
		{
			Traverse.Create(db).Method("UpdateRegisters").GetValue();
		}
	}

	private static void World(SkinnedMeshRenderer smr, out Vector3[] pos, out Vector3[] nrm)
	{
		Mesh mesh = new Mesh();
		smr.BakeMesh(mesh, useScale: false);
		Vector3[] vertices = mesh.vertices;
		Vector3[] normals = mesh.normals;
		Transform transform = smr.transform;
		pos = new Vector3[vertices.Length];
		nrm = new Vector3[vertices.Length];
		for (int i = 0; i < vertices.Length; i++)
		{
			pos[i] = transform.TransformPoint(vertices[i]);
			nrm[i] = ((normals.Length == vertices.Length) ? transform.TransformDirection(normals[i]).normalized : Vector3.up);
		}
		UnityEngine.Object.Destroy(mesh);
	}

	private static string Box(Vector3[] p)
	{
		Vector3 lhs = p[0];
		Vector3 lhs2 = p[0];
		foreach (Vector3 rhs in p)
		{
			lhs = Vector3.Min(lhs, rhs);
			lhs2 = Vector3.Max(lhs2, rhs);
		}
		return string.Format(CultureInfo.InvariantCulture, "x {0:0.000}..{1:0.000} y {2:0.000}..{3:0.000} z {4:0.000}..{5:0.000}", lhs.x, lhs2.x, lhs.y, lhs2.y, lhs.z, lhs2.z);
	}

	internal static void Diag(Action<string> say)
	{
		try
		{
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer == null)
			{
				say("Black Forest diag: no local player");
				return;
			}
			VisEquipment componentInChildren = localPlayer.GetComponentInChildren<VisEquipment>(includeInactive: true);
			SkinnedMeshRenderer skinnedMeshRenderer = ((componentInChildren != null) ? componentInChildren.m_bodyModel : null);
			if (skinnedMeshRenderer == null)
			{
				say("Black Forest diag: no body model");
				return;
			}
			World(skinnedMeshRenderer, out Vector3[] pos, out Vector3[] nrm);
			say("Black Forest diag: model index " + componentInChildren.GetModelIndex() + "; body " + pos.Length + " verts, " + Box(pos) + "; player at y " + localPlayer.transform.position.y.ToString("0.000", CultureInfo.InvariantCulture) + "; body transform scale " + skinnedMeshRenderer.transform.lossyScale.ToString("0.000"));
			int num = 0;
			BfGenderVariant[] componentsInChildren = localPlayer.GetComponentsInChildren<BfGenderVariant>(includeInactive: true);
			foreach (BfGenderVariant bfGenderVariant in componentsInChildren)
			{
				SkinnedMeshRenderer[] array = new SkinnedMeshRenderer[2] { bfGenderVariant.male, bfGenderVariant.female };
				foreach (SkinnedMeshRenderer skinnedMeshRenderer2 in array)
				{
					if (skinnedMeshRenderer2 == null)
					{
						continue;
					}
					Material sharedMaterial = skinnedMeshRenderer2.sharedMaterial;
					string text = skinnedMeshRenderer2.name + " enabled=" + skinnedMeshRenderer2.enabled + " visible=" + skinnedMeshRenderer2.isVisible + " bones=" + ((skinnedMeshRenderer2.bones != null) ? skinnedMeshRenderer2.bones.Length : (-1)) + " root=" + ((skinnedMeshRenderer2.rootBone != null) ? skinnedMeshRenderer2.rootBone.name : "null") + " shader=" + ((sharedMaterial != null) ? sharedMaterial.shader.name : "null") + " cull=" + ((sharedMaterial != null && sharedMaterial.HasProperty("_Cull")) ? sharedMaterial.GetFloat("_Cull").ToString() : "-") + " tris=" + ((skinnedMeshRenderer2.sharedMesh != null) ? (skinnedMeshRenderer2.sharedMesh.triangles.Length / 3) : 0);
					if (!skinnedMeshRenderer2.enabled)
					{
						say("  [off] " + bfGenderVariant.transform.parent.name + "/" + text);
						continue;
					}
					World(skinnedMeshRenderer2, out Vector3[] pos2, out Vector3[] _);
					List<float> sd = new List<float>();
					int num2 = 0;
					int num3 = 0;
					for (int k = 0; k < pos2.Length; k += 2)
					{
						int num4 = 0;
						float num5 = float.MaxValue;
						for (int l = 0; l < pos.Length; l++)
						{
							float sqrMagnitude = (pos2[k] - pos[l]).sqrMagnitude;
							if (sqrMagnitude < num5)
							{
								num5 = sqrMagnitude;
								num4 = l;
							}
						}
						if (num5 > 0.0225f)
						{
							num3++;
							continue;
						}
						float num6 = Vector3.Dot(pos2[k] - pos[num4], nrm[num4]);
						sd.Add(num6);
						if (num6 < 0f)
						{
							num2++;
						}
					}
					sd.Sort();
					Func<float, string> func = (float q) => (sd.Count != 0) ? (sd[Mathf.Clamp((int)(q * (float)(sd.Count - 1)), 0, sd.Count - 1)] * 100f).ToString("0.0", CultureInfo.InvariantCulture) : "-";
					say("  " + bfGenderVariant.transform.parent.name + "/" + text + "; " + Box(pos2) + "; near-body verts " + sd.Count + " (far " + num3 + "): inside the body " + ((sd.Count > 0) ? (100 * num2 / sd.Count) : 0) + " %, signed distance cm p10/p50/p90 = " + func(0.1f) + " / " + func(0.5f) + " / " + func(0.9f));
					num++;
				}
			}
			if (num == 0)
			{
				say("  no Black Forest piece is worn (or all variants are off)");
			}
		}
		catch (Exception ex)
		{
			say("Black Forest diag failed: " + ex);
		}
	}

	internal static void Command(Terminal.ConsoleEventArgs args)
	{
		Action<string> action = (string s) =>
		{
			if (args.Context != null)
			{
				args.Context.AddString(s);
			}
			Plugin.Log.LogInfo(s);
		};
		string text = ((args.Length > 1) ? args[1].ToLowerInvariant() : "help");
		Player localPlayer = Player.m_localPlayer;
		BfGenderVariant[] array = ((localPlayer != null) ? localPlayer.GetComponentsInChildren<BfGenderVariant>(includeInactive: true) : new BfGenderVariant[0]);
		float result = 0f;
		bool flag = args.Length > 2 && float.TryParse(args[2], NumberStyles.Float, CultureInfo.InvariantCulture, out result);
		switch (text)
		{
		case "diag":
			Diag(action);
			break;
		case "cull":
		case "twosided":
		{
			if (!flag)
			{
				action("bf " + text + " <number>");
				break;
			}
			string text2 = ((text == "cull") ? "_Cull" : "_TwoSidedNormals");
			int num5 = 0;
			BfGenderVariant[] array2 = array;
			foreach (BfGenderVariant bfGenderVariant2 in array2)
			{
				SkinnedMeshRenderer[] array3 = new SkinnedMeshRenderer[2] { bfGenderVariant2.male, bfGenderVariant2.female };
				foreach (SkinnedMeshRenderer skinnedMeshRenderer2 in array3)
				{
					if (skinnedMeshRenderer2 != null && skinnedMeshRenderer2.sharedMaterial != null && skinnedMeshRenderer2.sharedMaterial.HasProperty(text2))
					{
						skinnedMeshRenderer2.sharedMaterial.SetFloat(text2, result);
						num5++;
					}
				}
			}
			if (worn != null && worn.HasProperty(text2))
			{
				worn.SetFloat(text2, result);
			}
			action("Black Forest: " + text2 + " = " + result + " on " + num5 + " renderers");
			break;
		}
		case "flip":
		{
			HashSet<Mesh> hashSet = new HashSet<Mesh>();
			BfGenderVariant[] array2 = array;
			foreach (BfGenderVariant bfGenderVariant in array2)
			{
				SkinnedMeshRenderer[] array3 = new SkinnedMeshRenderer[2] { bfGenderVariant.male, bfGenderVariant.female };
				foreach (SkinnedMeshRenderer skinnedMeshRenderer in array3)
				{
					if (skinnedMeshRenderer != null && skinnedMeshRenderer.sharedMesh != null && hashSet.Add(skinnedMeshRenderer.sharedMesh))
					{
						int[] triangles = skinnedMeshRenderer.sharedMesh.triangles;
						for (int num3 = 0; num3 + 2 < triangles.Length; num3 += 3)
						{
							int num4 = triangles[num3 + 1];
							triangles[num3 + 1] = triangles[num3 + 2];
							triangles[num3 + 2] = num4;
						}
						skinnedMeshRenderer.sharedMesh.triangles = triangles;
					}
				}
			}
			action("Black Forest: triangle order reversed on " + hashSet.Count + " meshes (flip again to undo)");
			break;
		}
		default:
			action("bf diag | bf cull <0 off|1 front|2 back> | bf twosided <0|1> | bf flip");
			break;
		}
	}
}
