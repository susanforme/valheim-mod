using System;

namespace DreadRifts.Core;

[Serializable]
public sealed class Position
{
	public float X;
	public float Y;
	public float Z;
	public Position()
	{
	}

	public Position(float x, float y, float z)
	{
		X = x;
		Y = y;
		Z = z;
	}

	public Position Copy()
	{
		return new Position(X, Y, Z);
	}
}
