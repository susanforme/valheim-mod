using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Armor;

internal static class AsGear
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
				Plugin.Log.LogError("Ashlands Ember registration: " + ex);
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
				Plugin.Log.LogError("Ashlands Ember registration: " + ex);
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
				Plugin.Log.LogError("Ashlands Ember scene registration: " + ex);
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

	private static Texture2D pantsTex;

	private static Material worn;

	private static Material pants;

	private static bool failed;

	private static readonly Item[] Items = new Item[3]
	{
		new Item
		{
			Id = "IT_AshlandsDrakeHelm",
			Vanilla = "HelmetLeather",
			Slot = "helmet",
			Bin = "as_helmet.bin",
			Icon = "as_icon_helmet.png",
			NameEn = "Ashlands Drake Helm",
			DescEn = "A drake skull mask crowned with ember-lit feathers.",
		},
		new Item
		{
			Id = "IT_AshlandsEmberJerkin",
			Vanilla = "ArmorLeatherChest",
			Slot = "chest",
			Bin = "as_chest.bin",
			Icon = "as_icon_chest.png",
			NameEn = "Ashlands Ember Jerkin",
			DescEn = "A jerkin of layered scorched scales with a red scarf, a spiked belt and scaled bracers.",
		},
		new Item
		{
			Id = "IT_AshlandsEmberLegs",
			Vanilla = "ArmorLeatherLegs",
			Slot = "legs",
			Bin = "as_legs.bin",
			Icon = "as_icon_legs.png",
			NameEn = "Ashlands Ember Boots",
			DescEn = "Knee-high wrapped boots with spiked knee guards, over charcoal trousers.",
		}
	};

	private const string BundleName = "tdl_ashlands";

	private const string PantsBundleName = "tdl_ashlands_pants";

	internal static void Start()
	{
	}

	internal static void Stop()
	{
		harmony?.UnpatchSelf();
	}

	private static AssetBundle Bundle()
	{
		return ExternalAssets.Bundle("tdl_ashlands");
	}

	private static byte[] Resource(string name)
	{
		return ExternalAssets.Blob(Bundle(), Path.GetFileNameWithoutExtension(name)) ?? throw new FileNotFoundException("missing " + name + " in the bundle tdl_ashlands");
	}

	private static Texture2D LoadTexture(string file, bool compress)
	{
		Texture2D texture2D = Bundle().LoadAsset<Texture2D>(Path.GetFileNameWithoutExtension(file));
		if (texture2D == null)
		{
			throw new FileNotFoundException("missing texture " + file + " in the bundle tdl_ashlands");
		}
		return texture2D;
	}

	private static Sprite LoadIcon(string file)
	{
		Texture2D texture2D = Bundle().LoadAsset<Texture2D>(Path.GetFileNameWithoutExtension(file));
		if (texture2D == null)
		{
			throw new FileNotFoundException("missing icon " + file + " in the bundle tdl_ashlands");
		}
		return Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f), 100f);
	}

	private static Matrix4x4[] LoadBind()
	{
		byte[] value = Resource("as_bindposes.bin");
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
			name = "IT_AshlandsEmber_mat"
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
		if (material2.HasProperty("_Cull"))
		{
			material2.SetFloat("_Cull", 0f);
		}
		if (material2.HasProperty("_TwoSidedNormals"))
		{
			material2.SetFloat("_TwoSidedNormals", 1f);
		}
		Plugin.Log.LogInfo("Ashlands Ember material: " + material.name + " shader " + material2.shader.name + " queue " + material2.renderQueue + " cull " + (material2.HasProperty("_Cull") ? material2.GetFloat("_Cull").ToString() : "-") + " keywords [" + string.Join(",", material2.shaderKeywords) + "]");
		return material2;
	}

	private static Texture2D LoadPants()
	{
		Texture2D texture2D = ExternalAssets.Bundle("tdl_ashlands_pants").LoadAsset<Texture2D>("as_pants");
		if (texture2D == null)
		{
			throw new FileNotFoundException("missing texture as_pants in the bundle tdl_ashlands_pants");
		}
		return texture2D;
	}

	private static GameObject SkinnedHolder(GameObject root, ItemMeshes meshes, Material material)
	{
		GameObject holder = new GameObject("attach_skin");
		holder.transform.SetParent(root.transform, worldPositionStays: false);
		AsGenderVariant asGenderVariant = holder.AddComponent<AsGenderVariant>();
		asGenderVariant.male = Make("male", meshes.Male);
		asGenderVariant.female = Make("female", meshes.Female);
		holder.SetActive(value: false);
		return holder;
		SkinnedMeshRenderer Make(string nm, Mesh mesh)
		{
			GameObject gameObject = new GameObject(nm);
			gameObject.transform.SetParent(holder.transform, worldPositionStays: false);
			SkinnedMeshRenderer skinnedMeshRenderer = gameObject.AddComponent<SkinnedMeshRenderer>();
			skinnedMeshRenderer.sharedMesh = mesh;
			skinnedMeshRenderer.sharedMaterial = material;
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
		Material material = ((it.Slot == "legs") ? pants : worn);
		SkinnedHolder(gameObject, itemMeshes, material);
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
		transform2.GetComponent<MeshRenderer>().sharedMaterial = material;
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
			Material material2 = new Material(shared.m_armorMaterial)
			{
				name = "IT_AshlandsEmber_legs"
			};
			material2.SetTexture("_LegsTex", legsTex);
			material2.SetTexture("_LegsBumpMap", null);
			material2.SetTexture("_LegsMetal", null);
			shared.m_armorMaterial = material2;
		}
		else if (it.Slot == "chest" && shared.m_armorMaterial != null)
		{
			Material material3 = new Material(shared.m_armorMaterial)
			{
				name = "IT_AshlandsEmber_chest"
			};
			material3.SetTexture("_ChestTex", chestTex);
			material3.SetTexture("_ChestBumpMap", null);
			material3.SetTexture("_ChestMetal", null);
			shared.m_armorMaterial = material3;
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
				container = new GameObject("IT_AshlandsEmberContainer");
				container.SetActive(value: false);
				UnityEngine.Object.DontDestroyOnLoad(container);
			}
			bind = bind ?? LoadBind();
			atlas = atlas ?? LoadTexture("as_atlas.png", compress: true);
			legsTex = legsTex ?? LoadTexture("as_legs_tex.png", compress: true);
			chestTex = chestTex ?? LoadTexture("as_chest_tex.png", compress: true);
			worn = worn ?? MakeWorn(db);
			pantsTex = pantsTex ?? LoadPants();
			if (pants == null)
			{
				pants = new Material(worn)
				{
					name = "IT_AshlandsEmber_pants_mat"
				};
				pants.SetTexture("_MainTex", pantsTex);
			}
			Item[] items = Items;
			foreach (Item item in items)
			{
				if (!built.ContainsKey(item.Id))
				{
					GameObject value = Build(db, item);
					built[item.Id] = value;
				}
			}
			Plugin.Log.LogInfo("Ashlands Ember: built " + built.Count + " items");
		}
		catch (Exception ex)
		{
			failed = true;
			Plugin.Log.LogError("Ashlands Ember build failed: " + ex);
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
}
