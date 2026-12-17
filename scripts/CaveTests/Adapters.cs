using System.IO.Compression;
using UnityEngine;

// Only primitives used by the linked save codec. No installed game or plugin is required.
namespace UnityEngine
{
	internal struct Vector3(float x, float y, float z)
	{
		public float x = x, y = y, z = z;
		internal static Vector3 up => new(0, 1, 0);
		public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x+b.x, a.y+b.y, a.z+b.z);
		public static Vector3 operator *(Vector3 a, float n) => new(a.x*n, a.y*n, a.z*n);
	}

	internal static class Mathf
	{
		internal static float Max(float a, float b) => Math.Max(a, b);
	}
}

internal sealed class ZPackage
{
	private readonly MemoryStream bytes;
	private readonly BinaryWriter writer;
	private readonly BinaryReader reader;

	internal ZPackage() : this(null) { }
	internal ZPackage(byte[]? payload)
	{
		bytes = payload == null ? new MemoryStream() : new MemoryStream(payload);
		writer = new BinaryWriter(bytes);
		reader = new BinaryReader(bytes);
	}

	internal int GetPos() => (int)bytes.Position;
	internal int Size() => (int)bytes.Length;
	internal byte[] GetArray() => bytes.ToArray();
	internal void Write(byte value) => writer.Write(value);
	internal void Write(int value) => writer.Write(value);
	internal void Write(long value) => writer.Write(value);
	internal void Write(float value) => writer.Write(value);
	internal void Write(Vector3 value) { Write(value.x); Write(value.y); Write(value.z); }
	internal byte ReadByte() => reader.ReadByte();
	internal int ReadInt() => reader.ReadInt32();
	internal long ReadLong() => reader.ReadInt64();
	internal float ReadSingle() => reader.ReadSingle();
	internal Vector3 ReadVector3() => new(ReadSingle(), ReadSingle(), ReadSingle());
}

internal static class Utils
{
	internal static byte[] Compress(byte[] bytes)
	{
		using var target = new MemoryStream();
		using (var zip = new GZipStream(target, CompressionLevel.Fastest)) zip.Write(bytes);
		return target.ToArray();
	}

	internal static byte[] Decompress(byte[] bytes)
	{
		using var zip = new GZipStream(new MemoryStream(bytes), CompressionMode.Decompress);
		using var target = new MemoryStream();
		zip.CopyTo(target);
		return target.ToArray();
	}

	internal static int GetStableHashCode(this string text)
	{
		int a = 5381, b = a;
		for (int i = 0; i < text.Length; ++i)
			if (i % 2 == 0) a = a * 33 ^ text[i];
			else b = b * 33 ^ text[i];
		return a + b * 1566083941;
	}
}

namespace AllInOne
{
	internal static class Loc
	{
		internal static string T(string key, params object[] args) => key;
	}

	internal sealed class AllInOnePlugin
	{
		internal static readonly AllInOnePlugin Log = new();
		internal void LogWarning(string message) { }
	}
}
