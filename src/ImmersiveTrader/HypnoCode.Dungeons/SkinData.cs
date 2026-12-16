using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal sealed class SkinData
{
	internal float Height;

	internal float Stand;

	internal bool Posture;

	internal Quaternion[] Sculpt;

	internal Vector3[] Offset;

	internal string[] Names;

	internal float[] Factor;

	internal bool[] Top;

	internal Vector3[] Joint;

	internal Vector3[] Rest;

	internal Matrix4x4[] Rot;

	internal Vector3[] Pos;

	internal Vector3[] Nrm;

	internal Vector2[] Uv;

	internal BoneWeight[] Weights;

	internal int[] Tris;

	private static readonly Dictionary<string, SkinData> cache = new Dictionary<string, SkinData>();

	internal static SkinData Load(string model)
	{
		if (cache.TryGetValue(model, out var value))
		{
			return value;
		}
		SkinData skinData = null;
		try
		{
			byte[] array = Models.Raw(model + ".skin");
			if (array != null)
			{
				skinData = Read(array);
			}
			else
			{
				Host.Log.LogWarning("IT dung rig: no skin for " + model);
			}
		}
		catch (Exception ex)
		{
			Host.Log.LogError("IT dung rig: the skin of " + model + " is unreadable: " + ex);
		}
		cache[model] = skinData;
		return skinData;
	}

	private static SkinData Read(byte[] raw)
	{
		using GZipStream input = new GZipStream(new MemoryStream(raw), CompressionMode.Decompress);
		using BinaryReader binaryReader = new BinaryReader(input);
		if (Encoding.ASCII.GetString(binaryReader.ReadBytes(8)) != "TDSKIN02")
		{
			throw new InvalidDataException("not a skin");
		}
		SkinData skinData = new SkinData
		{
			Height = binaryReader.ReadSingle(),
			Stand = binaryReader.ReadSingle()
		};
		skinData.Posture = binaryReader.ReadByte() != 0;
		int num = binaryReader.ReadInt32();
		skinData.Names = new string[num];
		skinData.Factor = new float[num];
		skinData.Top = new bool[num];
		skinData.Joint = new Vector3[num];
		skinData.Rest = new Vector3[num];
		skinData.Rot = new Matrix4x4[num];
		skinData.Sculpt = new Quaternion[num];
		skinData.Offset = new Vector3[num];
		for (int i = 0; i < num; i++)
		{
			skinData.Names[i] = Encoding.UTF8.GetString(binaryReader.ReadBytes(binaryReader.ReadInt32()));
			skinData.Factor[i] = binaryReader.ReadSingle();
			skinData.Top[i] = binaryReader.ReadByte() != 0;
			skinData.Joint[i] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
			skinData.Rest[i] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
			Matrix4x4 identity = Matrix4x4.identity;
			for (int j = 0; j < 3; j++)
			{
				for (int k = 0; k < 3; k++)
				{
					identity[j, k] = binaryReader.ReadSingle();
				}
			}
			skinData.Rot[i] = identity;
			Matrix4x4 identity2 = Matrix4x4.identity;
			for (int l = 0; l < 3; l++)
			{
				for (int m = 0; m < 3; m++)
				{
					identity2[l, m] = binaryReader.ReadSingle();
				}
			}
			skinData.Sculpt[i] = identity2.rotation;
			skinData.Offset[i] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
		}
		int num2 = binaryReader.ReadInt32();
		skinData.Pos = new Vector3[num2];
		skinData.Nrm = new Vector3[num2];
		skinData.Uv = new Vector2[num2];
		skinData.Weights = new BoneWeight[num2];
		for (int n = 0; n < num2; n++)
		{
			skinData.Pos[n] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
		}
		for (int num3 = 0; num3 < num2; num3++)
		{
			skinData.Nrm[num3] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
		}
		for (int num4 = 0; num4 < num2; num4++)
		{
			skinData.Uv[num4] = new Vector2(binaryReader.ReadSingle(), binaryReader.ReadSingle());
		}
		byte[] array = binaryReader.ReadBytes(num2 * 4);
		for (int num5 = 0; num5 < num2; num5++)
		{
			BoneWeight boneWeight = new BoneWeight
			{
				boneIndex0 = array[num5 * 4],
				boneIndex1 = array[num5 * 4 + 1],
				boneIndex2 = array[num5 * 4 + 2],
				boneIndex3 = array[num5 * 4 + 3]
			};
			skinData.Weights[num5] = boneWeight;
		}
		for (int num6 = 0; num6 < num2; num6++)
		{
			BoneWeight boneWeight2 = skinData.Weights[num6];
			boneWeight2.weight0 = binaryReader.ReadSingle();
			boneWeight2.weight1 = binaryReader.ReadSingle();
			boneWeight2.weight2 = binaryReader.ReadSingle();
			boneWeight2.weight3 = binaryReader.ReadSingle();
			skinData.Weights[num6] = boneWeight2;
		}
		int num7 = binaryReader.ReadInt32();
		skinData.Tris = new int[num7];
		for (int num8 = 0; num8 < num7; num8++)
		{
			skinData.Tris[num8] = binaryReader.ReadInt32();
		}
		return skinData;
	}
}
