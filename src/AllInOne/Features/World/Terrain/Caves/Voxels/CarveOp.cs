using System;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Voxels;

internal struct CarveOp
{
	public readonly struct Key(int id, Vector3 point) : IEquatable<Key>
	{
		private readonly int _id = id;

		private readonly float _x = point.x;

		private readonly float _y = point.y;

		private readonly float _z = point.z;

		public bool Equals(Key other)
		{
			if (_id == other._id && _x == other._x && _y == other._y)
			{
				return _z == other._z;
			}
			return false;
		}

		public override bool Equals(object? obj)
		{
			if (obj is Key other)
			{
				return Equals(other);
			}
			return false;
		}

		public override int GetHashCode()
		{
			int num = _id * 397;
			float x = _x;
			int num2 = (num ^ x.GetHashCode()) * 397;
			x = _y;
			int num3 = (num2 ^ x.GetHashCode()) * 397;
			x = _z;
			return num3 ^ x.GetHashCode();
		}
	}

	public int Id;

	public long Sequence;

	public byte Type;

	public byte Shape;

	public Vector3 Point;

	public float Radius;

	public Vector3 Direction;

	public float Depth;

	public float Power;

	public float FloorHeight;

	// New grading requests must agree on the affected floor. Saved operations
	// keep their original FloorHeight when replayed.
	internal readonly float GradeFloor(float spacing) =>
		Type == (byte)VoxelOpType.Raise && Depth > 0f ? Point.y - spacing : float.NegativeInfinity;

	public Key DedupKey => new Key(Id, Point);

	public bool IsCarve
	{
		get
		{
			byte type = Type;
			if (type == 0 || type == 3)
			{
				return true;
			}
			return false;
		}
	}

	public readonly bool IsCube => Shape == 1;

	public bool IsBox => Shape == 2;

	public bool IsPlane
	{
		get
		{
			byte type = Type;
			if (type == 2 || (uint)(type - 4) <= 1u)
			{
				return true;
			}
			return false;
		}
	}

	public float Reach
	{
		get
		{
			if (Type != 3)
			{
				return Radius;
			}
			return Mathf.Max(Radius, Depth);
		}
	}

	public void Write(ZPackage package)
	{
		package.Write(Id);
		package.Write(Sequence);
		package.Write(Type);
		package.Write(Shape);
		package.Write(Point);
		package.Write(Radius);
		package.Write(FloorHeight);
		if (Type == 3)
		{
			package.Write(Direction);
			package.Write(Depth);
		}
		else if (IsBox)
		{
			package.Write(Direction);
		}
		else if (Type == 5)
		{
			package.Write(Depth);
			package.Write(Power);
		}
		else if (Type == 4)
		{
			package.Write(Power);
		}
	}

	public static CarveOp Read(ZPackage package)
	{
		return Read(package, 9);
	}

	public static CarveOp Read(ZPackage package, int version)
	{
		CarveOp result = new CarveOp
		{
			Id = package.ReadInt(),
			Sequence = ((version >= 7) ? package.ReadLong() : 0),
			Type = (byte)((version >= 2) ? package.ReadByte() : 0),
			Shape = (byte)((version >= 3) ? package.ReadByte() : 0),
			Point = package.ReadVector3(),
			Radius = package.ReadSingle(),
			FloorHeight = ((version >= 5) ? package.ReadSingle() : float.NegativeInfinity)
		};
		if (result.Type == 3 && version >= 4)
		{
			result.Direction = package.ReadVector3();
			result.Depth = package.ReadSingle();
		}
		else if (result.IsBox && version >= 8)
		{
			result.Direction = package.ReadVector3();
		}
		else if (result.Type == 5 && version >= 6)
		{
			result.Depth = package.ReadSingle();
			result.Power = package.ReadSingle();
		}
		else if (result.Type == 4 && version >= 9)
		{
			result.Power = package.ReadSingle();
		}
		return result;
	}
}
