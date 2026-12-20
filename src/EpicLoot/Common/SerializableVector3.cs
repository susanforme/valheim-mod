using System;
using UnityEngine;

namespace Common;

[Serializable]
public struct SerializableVector3(float x, float y, float z)
{
	public float x = x;

	public float y = y;

	public float z = z;

	public void ToPackage(ZPackage pkg)
	{
		pkg.Write(x);
		pkg.Write(y);
		pkg.Write(z);
	}

	public static SerializableVector3 FromPackage(ZPackage pkg)
	{
		return new SerializableVector3
		{
			x = pkg.ReadSingle(),
			y = pkg.ReadSingle(),
			z = pkg.ReadSingle()
		};
	}

	public override string ToString()
	{
		return $"[{x}, {y}, {z}]";
	}

	public static implicit operator Vector3(SerializableVector3 s)
	{
		return new Vector3(s.x, s.y, s.z);
	}

	public static implicit operator SerializableVector3(Vector3 v)
	{
		return new SerializableVector3(v.x, v.y, v.z);
	}

	public static SerializableVector3 operator +(SerializableVector3 a, SerializableVector3 b)
	{
		return new SerializableVector3(a.x + b.x, a.y + b.y, a.z + b.z);
	}

	public static SerializableVector3 operator -(SerializableVector3 a, SerializableVector3 b)
	{
		return new SerializableVector3(a.x - b.x, a.y - b.y, a.z - b.z);
	}

	public static SerializableVector3 operator -(SerializableVector3 a)
	{
		return new SerializableVector3(0f - a.x, 0f - a.y, 0f - a.z);
	}

	public static SerializableVector3 operator *(SerializableVector3 a, float m)
	{
		return new SerializableVector3(a.x * m, a.y * m, a.z * m);
	}

	public static SerializableVector3 operator *(float m, SerializableVector3 a)
	{
		return new SerializableVector3(a.x * m, a.y * m, a.z * m);
	}

	public static SerializableVector3 operator /(SerializableVector3 a, float d)
	{
		return new SerializableVector3(a.x / d, a.y / d, a.z / d);
	}
}
