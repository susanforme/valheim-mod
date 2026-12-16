using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.ItemKit;

internal static class Skinned
{
	internal sealed class Data
	{
		public string[] Bones;

		public Vector3[] Pos;

		public Vector3[] Nrm;

		public Vector2[] Uv;

		public byte[] Idx;

		public float[] Weights;

		public int[] Tris;
	}

	private static Transform[] bodyBones;

	private static Matrix4x4[] bodyBind;

	internal static int BoneCount
	{
		get
		{
			if (bodyBones == null)
			{
				return 0;
			}
			return bodyBones.Length;
		}
	}

	internal static Data Read(string file)
	{
		byte[] array = Kit.Raw(file);
		if (array == null)
		{
			return null;
		}
		using GZipStream input = new GZipStream(new MemoryStream(array), CompressionMode.Decompress);
		using BinaryReader binaryReader = new BinaryReader(input);
		if (Encoding.ASCII.GetString(binaryReader.ReadBytes(8)) != "TDARM001")
		{
			throw new InvalidDataException("not an armour model: " + file);
		}
		Data data = new Data();
		int num = binaryReader.ReadInt32();
		data.Bones = new string[num];
		for (int i = 0; i < num; i++)
		{
			data.Bones[i] = Encoding.UTF8.GetString(binaryReader.ReadBytes(binaryReader.ReadInt32()));
		}
		int num2 = binaryReader.ReadInt32();
		data.Pos = new Vector3[num2];
		data.Nrm = new Vector3[num2];
		data.Uv = new Vector2[num2];
		for (int j = 0; j < num2; j++)
		{
			data.Pos[j] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
		}
		for (int k = 0; k < num2; k++)
		{
			data.Nrm[k] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
		}
		for (int l = 0; l < num2; l++)
		{
			data.Uv[l] = new Vector2(binaryReader.ReadSingle(), binaryReader.ReadSingle());
		}
		data.Idx = binaryReader.ReadBytes(num2 * 4);
		data.Weights = new float[num2 * 4];
		for (int m = 0; m < num2 * 4; m++)
		{
			data.Weights[m] = binaryReader.ReadSingle();
		}
		int num3 = binaryReader.ReadInt32();
		data.Tris = new int[num3];
		for (int n = 0; n < num3; n++)
		{
			data.Tris[n] = binaryReader.ReadInt32();
		}
		return data;
	}

	internal static bool Body()
	{
		if (bodyBones != null)
		{
			return true;
		}
		GameObject prefab = PrefabManager.Instance.GetPrefab("Player");
		if (prefab == null)
		{
			return false;
		}
		SkinnedMeshRenderer skinnedMeshRenderer = null;
		SkinnedMeshRenderer[] componentsInChildren = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
		foreach (SkinnedMeshRenderer skinnedMeshRenderer2 in componentsInChildren)
		{
			if (skinnedMeshRenderer2.gameObject.name == "body")
			{
				skinnedMeshRenderer = skinnedMeshRenderer2;
				break;
			}
		}
		if (skinnedMeshRenderer == null || skinnedMeshRenderer.bones == null || skinnedMeshRenderer.bones.Length == 0)
		{
			return false;
		}
		Matrix4x4 worldToLocalMatrix = prefab.transform.worldToLocalMatrix;
		bodyBones = skinnedMeshRenderer.bones;
		bodyBind = new Matrix4x4[bodyBones.Length];
		for (int j = 0; j < bodyBones.Length; j++)
		{
			bodyBind[j] = (worldToLocalMatrix * bodyBones[j].localToWorldMatrix).inverse;
		}
		return true;
	}

	internal static Mesh MakeMesh(Data data, bool skinned, string name)
	{
		Mesh mesh = new Mesh
		{
			name = Kit.Name + " " + name
		};
		if (data.Pos.Length > 65000)
		{
			mesh.indexFormat = IndexFormat.UInt32;
		}
		mesh.vertices = data.Pos;
		mesh.normals = data.Nrm;
		mesh.uv = data.Uv;
		mesh.triangles = data.Tris;
		if (skinned)
		{
			int[] array = new int[data.Bones.Length];
			int i;
			for (i = 0; i < array.Length; i++)
			{
				array[i] = Array.FindIndex(bodyBones, (Transform b) => b != null && b.name == data.Bones[i]);
			}
			BoneWeight[] array2 = new BoneWeight[data.Pos.Length];
			for (int num = 0; num < array2.Length; num++)
			{
				array2[num] = new BoneWeight
				{
					boneIndex0 = Mathf.Max(0, array[data.Idx[num * 4]]),
					boneIndex1 = Mathf.Max(0, array[data.Idx[num * 4 + 1]]),
					boneIndex2 = Mathf.Max(0, array[data.Idx[num * 4 + 2]]),
					boneIndex3 = Mathf.Max(0, array[data.Idx[num * 4 + 3]]),
					weight0 = data.Weights[num * 4],
					weight1 = data.Weights[num * 4 + 1],
					weight2 = data.Weights[num * 4 + 2],
					weight3 = data.Weights[num * 4 + 3]
				};
			}
			mesh.boneWeights = array2;
			mesh.bindposes = bodyBind;
		}
		mesh.RecalculateBounds();
		mesh.RecalculateTangents();
		return mesh;
	}
}
