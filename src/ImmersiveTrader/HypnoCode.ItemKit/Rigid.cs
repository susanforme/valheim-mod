using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.ItemKit;

internal static class Rigid
{
	private static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

	internal static Mesh Read(string file)
	{
		if (cache.TryGetValue(file, out var value))
		{
			return value;
		}
		byte[] array = Kit.Raw(file);
		if (array == null)
		{
			cache[file] = null;
			return null;
		}
		using GZipStream input = new GZipStream(new MemoryStream(array), CompressionMode.Decompress);
		using BinaryReader binaryReader = new BinaryReader(input);
		if (Encoding.ASCII.GetString(binaryReader.ReadBytes(4)) != "RNR2")
		{
			throw new InvalidDataException("not a mesh: " + file);
		}
		int num = binaryReader.ReadInt32();
		int num2 = binaryReader.ReadInt32();
		Vector3[] array2 = new Vector3[num];
		Vector3[] array3 = new Vector3[num];
		Vector2[] array4 = new Vector2[num];
		for (int i = 0; i < num; i++)
		{
			array2[i] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
		}
		for (int j = 0; j < num; j++)
		{
			array3[j] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
		}
		for (int k = 0; k < num; k++)
		{
			array4[k] = new Vector2(binaryReader.ReadSingle(), binaryReader.ReadSingle());
		}
		value = new Mesh
		{
			name = Kit.Name + " " + file
		};
		if (num > 65000)
		{
			value.indexFormat = IndexFormat.UInt32;
		}
		value.vertices = array2;
		value.normals = array3;
		value.uv = array4;
		value.subMeshCount = num2;
		for (int l = 0; l < num2; l++)
		{
			binaryReader.ReadBytes(binaryReader.ReadInt32());
			int[] array5 = new int[binaryReader.ReadInt32()];
			for (int m = 0; m < array5.Length; m++)
			{
				array5[m] = binaryReader.ReadInt32();
			}
			value.SetTriangles(array5, l);
		}
		value.RecalculateBounds();
		cache[file] = value;
		return value;
	}
}
