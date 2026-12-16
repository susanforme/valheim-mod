using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Quests.Wyrm;

internal sealed class WyrmModel
{
	internal Mesh Mesh;

	internal string[] Names;

	internal int[] Parents;

	internal Vector3[] Position;

	internal Quaternion[] Rotation;

	internal float[] Radius;

	internal int Spine;

	internal int Shoulder;

	internal int WingBones;

	internal float Segment;

	private static readonly Dictionary<string, WyrmModel> cache = new Dictionary<string, WyrmModel>();

	internal static WyrmModel Load(string name)
	{
		if (cache.TryGetValue(name, out WyrmModel value) && (bool)value.Mesh)
		{
			return value;
		}
		using Stream stream = Packed.Open(Assembly.GetExecutingAssembly(), "IT.QuestGeometry." + name + ".skin");
		if (stream == null)
		{
			throw new FileNotFoundException(name + ".skin is not embedded");
		}
		using BinaryReader binaryReader = new BinaryReader(stream);
		if (Encoding.ASCII.GetString(binaryReader.ReadBytes(4)) != "RNB2")
		{
			throw new InvalidDataException(name + ".skin header");
		}
		int num = binaryReader.ReadInt32();
		int num2 = binaryReader.ReadInt32();
		int num3 = binaryReader.ReadInt32();
		WyrmModel wyrmModel = new WyrmModel
		{
			Spine = binaryReader.ReadInt32(),
			Shoulder = binaryReader.ReadInt32(),
			WingBones = binaryReader.ReadInt32(),
			Segment = binaryReader.ReadSingle(),
			Names = new string[num3],
			Parents = new int[num3],
			Position = new Vector3[num3],
			Rotation = new Quaternion[num3],
			Radius = new float[num3]
		};
		for (int i = 0; i < num3; i++)
		{
			int count = binaryReader.ReadInt32();
			wyrmModel.Names[i] = Encoding.UTF8.GetString(binaryReader.ReadBytes(count));
			wyrmModel.Parents[i] = binaryReader.ReadInt32();
			wyrmModel.Position[i] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
			wyrmModel.Rotation[i] = new Quaternion(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
			wyrmModel.Radius[i] = binaryReader.ReadSingle();
		}
		Vector3[] array = new Vector3[num];
		Vector3[] array2 = new Vector3[num];
		Vector2[] array3 = new Vector2[num];
		for (int j = 0; j < num; j++)
		{
			array[j] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
		}
		for (int k = 0; k < num; k++)
		{
			array2[k] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
		}
		for (int l = 0; l < num; l++)
		{
			array3[l] = new Vector2(binaryReader.ReadSingle(), binaryReader.ReadSingle());
		}
		int[] array4 = new int[num * 4];
		for (int m = 0; m < array4.Length; m++)
		{
			array4[m] = binaryReader.ReadInt32();
		}
		float[] array5 = new float[num * 4];
		for (int n = 0; n < array5.Length; n++)
		{
			array5[n] = binaryReader.ReadSingle();
		}
		int[] array6 = new int[num2 * 3];
		for (int num4 = 0; num4 < array6.Length; num4++)
		{
			array6[num4] = binaryReader.ReadInt32();
		}
		BoneWeight[] array7 = new BoneWeight[num];
		for (int num5 = 0; num5 < num; num5++)
		{
			array7[num5] = new BoneWeight
			{
				boneIndex0 = array4[num5 * 4],
				boneIndex1 = array4[num5 * 4 + 1],
				boneIndex2 = array4[num5 * 4 + 2],
				boneIndex3 = array4[num5 * 4 + 3],
				weight0 = array5[num5 * 4],
				weight1 = array5[num5 * 4 + 1],
				weight2 = array5[num5 * 4 + 2],
				weight3 = array5[num5 * 4 + 3]
			};
		}
		Mesh mesh = new Mesh
		{
			name = "IT " + name,
			indexFormat = ((num > 65000) ? IndexFormat.UInt32 : IndexFormat.UInt16)
		};
		mesh.vertices = array;
		mesh.normals = array2;
		mesh.uv = array3;
		mesh.triangles = array6;
		mesh.boneWeights = array7;
		mesh.RecalculateTangents();
		mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 40f);
		wyrmModel.Mesh = mesh;
		cache[name] = wyrmModel;
		return wyrmModel;
	}
}
