using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx.Logging;
using HarmonyLib;
using HypnoCode;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Quests.StoneBeasts;

internal static class StoneKit
{
	internal sealed class MeshData
	{
		public string[] BoneNames;

		public Vector3[] Positions;

		public Vector3[] Normals;

		public Vector2[] Uvs;

		public BoneWeight[] Weights;

		public Vector4[] Tangents;

		public int[] Indices;

		public Matrix4x4[] BindAdjust;

		public static MeshData Read(string resource)
		{
			using Stream stream = Resource(resource);
			_ = new byte[2];
			MemoryStream memoryStream = new MemoryStream();
			stream.CopyTo(memoryStream);
			memoryStream.Position = 0L;
			bool num = memoryStream.Length > 2 && memoryStream.ReadByte() == 31 && memoryStream.ReadByte() == 139;
			memoryStream.Position = 0L;
			using BinaryReader binaryReader = new BinaryReader(num ? ((Stream)new GZipStream(memoryStream, CompressionMode.Decompress)) : ((Stream)memoryStream));
			string text = Encoding.ASCII.GetString(binaryReader.ReadBytes(8));
			if (text != "COAHM100" && text != "COAHM200" && text != "COAHM300")
			{
				throw new InvalidDataException(Tr.F("{0}: bad header", resource));
			}
			MeshData meshData = new MeshData
			{
				BoneNames = new string[binaryReader.ReadInt32()]
			};
			for (int i = 0; i < meshData.BoneNames.Length; i++)
			{
				meshData.BoneNames[i] = Encoding.UTF8.GetString(binaryReader.ReadBytes(binaryReader.ReadInt32()));
			}
			if (text == "COAHM300")
			{
				meshData.BindAdjust = new Matrix4x4[meshData.BoneNames.Length];
				for (int j = 0; j < meshData.BindAdjust.Length; j++)
				{
					Matrix4x4 identity = Matrix4x4.identity;
					for (int k = 0; k < 3; k++)
					{
						for (int l = 0; l < 4; l++)
						{
							identity[k, l] = binaryReader.ReadSingle();
						}
					}
					meshData.BindAdjust[j] = identity;
				}
			}
			int num2 = binaryReader.ReadInt32();
			bool flag = meshData.BoneNames.Length != 0;
			meshData.Positions = new Vector3[num2];
			meshData.Normals = new Vector3[num2];
			meshData.Uvs = new Vector2[num2];
			meshData.Weights = (flag ? new BoneWeight[num2] : null);
			if (text == "COAHM100")
			{
				for (int m = 0; m < num2; m++)
				{
					meshData.Positions[m] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
					meshData.Normals[m] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
					meshData.Uvs[m] = new Vector2(binaryReader.ReadSingle(), binaryReader.ReadSingle());
					if (flag)
					{
						int boneIndex = binaryReader.ReadByte();
						int boneIndex2 = binaryReader.ReadByte();
						int boneIndex3 = binaryReader.ReadByte();
						int boneIndex4 = binaryReader.ReadByte();
						float weight = binaryReader.ReadSingle();
						float weight2 = binaryReader.ReadSingle();
						float weight3 = binaryReader.ReadSingle();
						float weight4 = binaryReader.ReadSingle();
						meshData.Weights[m] = new BoneWeight
						{
							boneIndex0 = boneIndex,
							boneIndex1 = boneIndex2,
							boneIndex2 = boneIndex3,
							boneIndex3 = boneIndex4,
							weight0 = weight,
							weight1 = weight2,
							weight2 = weight3,
							weight3 = weight4
						};
					}
				}
				return meshData;
			}
			float[] array = new float[num2 * 3];
			Buffer.BlockCopy(binaryReader.ReadBytes(num2 * 12), 0, array, 0, num2 * 12);
			for (int n = 0; n < num2; n++)
			{
				meshData.Positions[n] = new Vector3(array[n * 3], array[n * 3 + 1], array[n * 3 + 2]);
			}
			Buffer.BlockCopy(binaryReader.ReadBytes(num2 * 12), 0, array, 0, num2 * 12);
			for (int num3 = 0; num3 < num2; num3++)
			{
				meshData.Normals[num3] = new Vector3(array[num3 * 3], array[num3 * 3 + 1], array[num3 * 3 + 2]);
			}
			if (text == "COAHM300")
			{
				float[] array2 = new float[num2 * 4];
				Buffer.BlockCopy(binaryReader.ReadBytes(num2 * 16), 0, array2, 0, num2 * 16);
				meshData.Tangents = new Vector4[num2];
				for (int num4 = 0; num4 < num2; num4++)
				{
					meshData.Tangents[num4] = new Vector4(array2[num4 * 4], array2[num4 * 4 + 1], array2[num4 * 4 + 2], array2[num4 * 4 + 3]);
				}
			}
			float[] array3 = new float[num2 * 2];
			Buffer.BlockCopy(binaryReader.ReadBytes(num2 * 8), 0, array3, 0, num2 * 8);
			for (int num5 = 0; num5 < num2; num5++)
			{
				meshData.Uvs[num5] = new Vector2(array3[num5 * 2], array3[num5 * 2 + 1]);
			}
			if (flag)
			{
				byte[] array4 = binaryReader.ReadBytes(num2 * 4);
				float[] array5 = new float[num2 * 4];
				Buffer.BlockCopy(binaryReader.ReadBytes(num2 * 16), 0, array5, 0, num2 * 16);
				for (int num6 = 0; num6 < num2; num6++)
				{
					meshData.Weights[num6] = new BoneWeight
					{
						boneIndex0 = array4[num6 * 4],
						boneIndex1 = array4[num6 * 4 + 1],
						boneIndex2 = array4[num6 * 4 + 2],
						boneIndex3 = array4[num6 * 4 + 3],
						weight0 = array5[num6 * 4],
						weight1 = array5[num6 * 4 + 1],
						weight2 = array5[num6 * 4 + 2],
						weight3 = array5[num6 * 4 + 3]
					};
				}
			}
			if (text == "COAHM300")
			{
				int num7 = binaryReader.ReadInt32();
				meshData.Indices = new int[num7];
				Buffer.BlockCopy(binaryReader.ReadBytes(num7 * 4), 0, meshData.Indices, 0, num7 * 4);
			}
			return meshData;
		}

		public Mesh ToMesh(string name, List<UnityEngine.Object> owner)
		{
			int[] array = Indices;
			if (array == null)
			{
				array = new int[Positions.Length];
				for (int i = 0; i < array.Length; i++)
				{
					array[i] = i;
				}
			}
			Mesh mesh = new Mesh
			{
				name = name,
				indexFormat = IndexFormat.UInt32
			};
			mesh.vertices = Positions;
			mesh.normals = Normals;
			mesh.uv = Uvs;
			mesh.triangles = array;
			if (Weights != null)
			{
				mesh.boneWeights = Weights;
			}
			mesh.RecalculateBounds();
			if (Tangents != null)
			{
				mesh.tangents = Tangents;
			}
			else
			{
				mesh.RecalculateTangents();
			}
			owner.Add(mesh);
			return mesh;
		}
	}

	internal static readonly ManualLogSource Log = BepInEx.Logging.Logger.CreateLogSource("ITStone");

	internal static GameObject storage;

	internal static readonly List<GameObject> itemPrefabs = new List<GameObject>();

	internal static readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();

	internal const string WeaponBoneName = "IT_Axe";

	internal static void Unregister()
	{
		if (itemPrefabs.Count > 0 && ObjectDB.instance != null && ObjectDB.instance.m_items != null)
		{
			ObjectDB.instance.m_items.RemoveAll((GameObject i) => i == null || itemPrefabs.Contains(i));
		}
		itemPrefabs.Clear();
		foreach (UnityEngine.Object item in owned)
		{
			if (item != null)
			{
				UnityEngine.Object.Destroy(item);
			}
		}
		owned.Clear();
		if (storage != null)
		{
			UnityEngine.Object.Destroy(storage);
		}
		storage = null;
	}

	internal static void RegisterItems(ObjectDB db)
	{
		if (db == null || db.m_items == null || itemPrefabs.Count == 0)
		{
			return;
		}
		bool flag = false;
		foreach (GameObject itemPrefab in itemPrefabs)
		{
			if (itemPrefab != null && !db.m_items.Contains(itemPrefab))
			{
				db.m_items.Add(itemPrefab);
				flag = true;
			}
		}
		if (flag)
		{
			UpdateRegisters(db);
		}
	}

	private static void UpdateRegisters(ObjectDB db)
	{
		try
		{
			AccessTools.Method(typeof(ObjectDB), "UpdateRegisters").Invoke(db, null);
		}
		catch (Exception ex)
		{
			Log.LogError("ObjectDB.UpdateRegisters failed: " + ex);
		}
	}

	internal static void RegisterScene(ZNetScene scene, GameObject prefab)
	{
		Prefabs.RegisterScene(scene, prefab);
	}

	internal static Character.Faction CultistFaction(ZNetScene scene)
	{
		GameObject prefab = scene.GetPrefab("Fenring_Cultist");
		Character character = ((prefab != null) ? prefab.GetComponent<Character>() : null);
		if (character == null)
		{
			Log.LogWarning("Fenring_Cultist prefab missing; using MountainMonsters as the cultist faction.");
		}
		if (!(character != null))
		{
			return Character.Faction.MountainMonsters;
		}
		return character.m_faction;
	}

	internal static GameObject Need(ZNetScene scene, string name)
	{
		return scene.GetPrefab(name) ?? throw new InvalidOperationException("Prefab missing: " + name);
	}

	internal static float CharacterDamage(HitData.DamageTypes d)
	{
		return d.m_damage + d.m_blunt + d.m_slash + d.m_pierce + d.m_fire + d.m_frost + d.m_lightning + d.m_poison + d.m_spirit;
	}

	internal static EffectList BuildDeathEffects(EffectList golemDeath, GameObject ragdoll)
	{
		List<EffectList.EffectData> list = new List<EffectList.EffectData>();
		if (ragdoll != null)
		{
			list.Add(new EffectList.EffectData
			{
				m_prefab = ragdoll,
				m_enabled = true,
				m_variant = -1
			});
		}
		if (golemDeath != null)
		{
			EffectList.EffectData[] effectPrefabs = golemDeath.m_effectPrefabs;
			foreach (EffectList.EffectData effectData in effectPrefabs)
			{
				if (effectData.m_prefab != null && effectData.m_prefab.GetComponent<Ragdoll>() == null)
				{
					list.Add(effectData);
				}
			}
		}
		return new EffectList
		{
			m_effectPrefabs = list.ToArray()
		};
	}

	internal static Material CreateMaterial(GameObject golem, GameObject jotun, string colorRes, string normalRes, bool compress = false)
	{
		Material material = (from r in jotun.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true)
			where r.name == "bodymale"
			select r.sharedMaterial).FirstOrDefault((Material m) => m != null) ?? (from r in jotun.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true)
			select r.sharedMaterial).FirstOrDefault((Material m) => m != null);
		if (material == null && golem != null)
		{
			material = (from r in golem.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true)
				select r.sharedMaterial).FirstOrDefault((Material m) => m != null);
		}
		Material material2 = ((material != null) ? new Material(material) : new Material(Shader.Find("Standard") ?? Shader.Find("Diffuse")));
		material2.name = "IT granite";
		owned.Add(material2);
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true);
		using (Stream stream = Resource(colorRes))
		{
			using MemoryStream memoryStream = new MemoryStream();
			stream.CopyTo(memoryStream);
			if (!texture2D.LoadImage(memoryStream.ToArray()))
			{
				throw new InvalidDataException(colorRes);
			}
		}
		texture2D.name = "IT granite atlas";
		texture2D.wrapMode = TextureWrapMode.Clamp;
		texture2D.filterMode = FilterMode.Bilinear;
		texture2D.anisoLevel = 4;
		if (compress)
		{
			try
			{
				texture2D.Compress(highQuality: false);
				texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
			}
			catch (Exception ex)
			{
				Log.LogWarning("Texture compression skipped for " + colorRes + ": " + ex.Message);
			}
		}
		owned.Add(texture2D);
		Texture2D texture2D2 = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true, linear: true);
		using (Stream stream2 = Resource(normalRes))
		{
			using MemoryStream memoryStream2 = new MemoryStream();
			stream2.CopyTo(memoryStream2);
			if (!texture2D2.LoadImage(memoryStream2.ToArray()))
			{
				throw new InvalidDataException(normalRes);
			}
		}
		texture2D2.name = "IT granite normals";
		texture2D2.wrapMode = TextureWrapMode.Clamp;
		texture2D2.anisoLevel = 4;
		owned.Add(texture2D2);
		material2.mainTexture = texture2D;
		material2.color = Color.white;
		if (material2.HasProperty("_BumpMap"))
		{
			material2.SetTexture("_BumpMap", texture2D2);
			SetFloat(material2, "_BumpScale", 1f);
			material2.EnableKeyword("_NORMALMAP");
		}
		SetTexture(material2, "_MetallicGlossMap", null);
		SetTexture(material2, "_EmissionMap", null);
		material2.DisableKeyword("_METALLICGLOSSMAP");
		material2.DisableKeyword("_EMISSION");
		SetFloat(material2, "_Metallic", 0f);
		SetFloat(material2, "_MetalGloss", 0f);
		SetFloat(material2, "_Glossiness", 0.06f);
		SetFloat(material2, "_GlossMapScale", 0.06f);
		SetFloat(material2, "_UseGlossmap", 0f);
		SetFloat(material2, "_Hue", 0f);
		SetFloat(material2, "_Saturation", 0f);
		SetFloat(material2, "_Value", 0f);
		if (material2.HasProperty("_EmissionColor"))
		{
			material2.SetColor("_EmissionColor", Color.black);
		}
		return material2;
	}

	private static void SetTexture(Material m, string name, Texture t)
	{
		if (m.HasProperty(name))
		{
			m.SetTexture(name, t);
		}
	}

	private static void SetFloat(Material m, string name, float v)
	{
		if (m.HasProperty(name))
		{
			m.SetFloat(name, v);
		}
	}

	internal static GameObject BuildRagdoll(ZNetScene scene, GameObject source, GameObject creature, string name, MeshData data, Material material, string scaledNode, float scale, IEnumerable<KeyValuePair<string, float>> lengths)
	{
		GameObject gameObject = null;
		try
		{
			Character component = source.GetComponent<Character>();
			GameObject gameObject2 = ((component != null) ? component.m_deathEffects.m_effectPrefabs.Select((EffectList.EffectData e) => e.m_prefab).FirstOrDefault((GameObject p) => p != null && p.GetComponent<Ragdoll>() != null) : null);
			if (gameObject2 == null)
			{
				Log.LogWarning(name + ": the base creature has no ragdoll.");
				return null;
			}
			gameObject = UnityEngine.Object.Instantiate(gameObject2, storage.transform, worldPositionStays: false);
			gameObject.name = name;
			LevelEffects[] componentsInChildren = gameObject.GetComponentsInChildren<LevelEffects>(includeInactive: true);
			for (int num = 0; num < componentsInChildren.Length; num++)
			{
				UnityEngine.Object.DestroyImmediate(componentsInChildren[num]);
			}
			LODGroup[] componentsInChildren2 = gameObject.GetComponentsInChildren<LODGroup>(includeInactive: true);
			for (int num = 0; num < componentsInChildren2.Length; num++)
			{
				UnityEngine.Object.DestroyImmediate(componentsInChildren2[num]);
			}
			Dictionary<string, Transform> dictionary = new Dictionary<string, Transform>();
			Transform[] componentsInChildren3 = gameObject.GetComponentsInChildren<Transform>(includeInactive: true);
			foreach (Transform transform in componentsInChildren3)
			{
				if (!dictionary.ContainsKey(transform.name))
				{
					dictionary[transform.name] = transform;
				}
			}
			if (!Mathf.Approximately(scale, 1f))
			{
				if (scaledNode == null || !dictionary.TryGetValue(scaledNode, out var value))
				{
					value = gameObject.transform;
				}
				value.localScale *= scale;
			}
			if (lengths != null)
			{
				foreach (KeyValuePair<string, float> length in lengths)
				{
					if (dictionary.TryGetValue(length.Key, out var value2))
					{
						value2.localPosition *= length.Value;
					}
				}
			}
			Joint[] componentsInChildren4 = gameObject.GetComponentsInChildren<Joint>(includeInactive: true);
			foreach (Joint joint in componentsInChildren4)
			{
				if (!(joint.connectedBody == null))
				{
					joint.autoConfigureConnectedAnchor = false;
					joint.connectedAnchor = joint.connectedBody.transform.InverseTransformPoint(joint.transform.TransformPoint(joint.anchor));
				}
			}
			SkinnedMeshRenderer mainModel = ApplySkin(gameObject, data, material, owned, creature.transform);
			gameObject.GetComponent<Ragdoll>().m_mainModel = mainModel;
			RegisterScene(scene, gameObject);
			return gameObject;
		}
		catch (Exception ex)
		{
			Log.LogError(name + " failed (the creature will vanish on death): " + ex);
			if (gameObject != null)
			{
				UnityEngine.Object.Destroy(gameObject);
			}
			return null;
		}
	}

	internal static SkinnedMeshRenderer ApplySkin(GameObject root, MeshData data, Material material, List<UnityEngine.Object> owner, Transform alignTo = null)
	{
		Renderer[] componentsInChildren = root.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren)
		{
			if (renderer is SkinnedMeshRenderer || renderer is MeshRenderer)
			{
				renderer.enabled = false;
			}
		}
		Dictionary<string, Transform> dictionary = new Dictionary<string, Transform>();
		Transform[] componentsInChildren2 = root.GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform in componentsInChildren2)
		{
			if (!dictionary.ContainsKey(transform.name))
			{
				dictionary[transform.name] = transform;
			}
		}
		Transform transform2 = new GameObject("COAH stone body").transform;
		transform2.SetParent(root.transform, worldPositionStays: false);
		Transform[] array = new Transform[data.BoneNames.Length];
		int exact = -1;
		int j;
		for (j = 0; j < array.Length; j++)
		{
			if (dictionary.TryGetValue(data.BoneNames[j], out array[j]))
			{
				if (exact < 0)
				{
					exact = j;
				}
				continue;
			}
			if (data.BoneNames[j] == "IT_Axe")
			{
				if (!dictionary.TryGetValue("RightHand_Attach", out var value) && !dictionary.TryGetValue("RightHand", out value))
				{
					throw new InvalidOperationException("Right hand missing on " + root.name);
				}
				Transform transform3 = new GameObject("IT_Axe").transform;
				transform3.SetParent(value, worldPositionStays: false);
				array[j] = transform3;
				dictionary["IT_Axe"] = transform3;
				continue;
			}
			Transform transform4 = ((alignTo != null) ? alignTo.GetComponentsInChildren<Transform>(includeInactive: true).FirstOrDefault((Transform t) => t.name == data.BoneNames[j]) : null);
			Transform transform5 = ((transform4 != null) ? transform4.parent : null);
			while (transform5 != null && array[j] == null)
			{
				dictionary.TryGetValue(transform5.name, out array[j]);
				transform5 = transform5.parent;
			}
			if (array[j] == null && alignTo != null)
			{
				array[j] = root.transform;
			}
			if (array[j] == null)
			{
				throw new InvalidOperationException("Bone missing on " + root.name + ": " + data.BoneNames[j]);
			}
		}
		if (alignTo != null && exact >= 0)
		{
			Transform transform6 = alignTo.GetComponentsInChildren<Transform>(includeInactive: true).FirstOrDefault((Transform t) => t.name == data.BoneNames[exact]);
			if (transform6 != null)
			{
				Matrix4x4 matrix4x = array[exact].localToWorldMatrix * (alignTo.worldToLocalMatrix * transform6.localToWorldMatrix).inverse;
				transform2.position = matrix4x.GetColumn(3);
				transform2.rotation = matrix4x.rotation;
				Vector3 lossyScale = root.transform.lossyScale;
				Vector3 lossyScale2 = matrix4x.lossyScale;
				transform2.localScale = new Vector3(lossyScale2.x / Mathf.Max(1E-06f, lossyScale.x), lossyScale2.y / Mathf.Max(1E-06f, lossyScale.y), lossyScale2.z / Mathf.Max(1E-06f, lossyScale.z));
			}
		}
		Matrix4x4[] array2 = new Matrix4x4[array.Length];
		for (int num = 0; num < array.Length; num++)
		{
			array2[num] = array[num].worldToLocalMatrix * transform2.localToWorldMatrix;
			if (data.BindAdjust != null)
			{
				array2[num] *= data.BindAdjust[num];
			}
		}
		Mesh mesh = data.ToMesh("COAH stone soldier body", owner);
		mesh.bindposes = array2;
		SkinnedMeshRenderer skinnedMeshRenderer = transform2.gameObject.AddComponent<SkinnedMeshRenderer>();
		skinnedMeshRenderer.sharedMesh = mesh;
		skinnedMeshRenderer.bones = array;
		skinnedMeshRenderer.rootBone = (dictionary.TryGetValue("Hips", out var value2) ? value2 : array[0]);
		skinnedMeshRenderer.sharedMaterial = material;
		skinnedMeshRenderer.updateWhenOffscreen = true;
		skinnedMeshRenderer.quality = SkinQuality.Bone4;
		return skinnedMeshRenderer;
	}

	internal static Stream Resource(string name)
	{
		return Assembly.GetExecutingAssembly().GetManifestResourceStream("IT.QuestStone." + name) ?? throw new FileNotFoundException(Tr.F("Embedded resource missing: {0}", name));
	}
}
