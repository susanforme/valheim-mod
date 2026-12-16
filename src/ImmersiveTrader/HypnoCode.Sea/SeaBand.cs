using UnityEngine;

namespace HypnoCode.Sea;

internal struct SeaBand
{
	internal Vector3 Middle;

	internal Vector3 Along;

	internal Vector3 Across;

	internal float HalfLength;

	internal float HalfWidth;

	internal static SeaBand Of(SeaEvent site)
	{
		return new SeaBand
		{
			Middle = site.Pos,
			Along = site.Along,
			Across = site.Across,
			HalfLength = 150f,
			HalfWidth = 150f
		};
	}

	internal void Local(Vector3 p, out float u, out float v)
	{
		Vector3 lhs = p - Middle;
		lhs.y = 0f;
		u = Vector3.Dot(lhs, Along);
		v = Vector3.Dot(lhs, Across);
	}

	internal bool Inside(Vector3 p)
	{
		Local(p, out var u, out var v);
		if (Mathf.Abs(u) <= HalfLength)
		{
			return Mathf.Abs(v) <= HalfWidth;
		}
		return false;
	}

	internal float Outside(Vector3 p)
	{
		Local(p, out var u, out var v);
		float num = Mathf.Max(0f, Mathf.Abs(u) - HalfLength);
		float num2 = Mathf.Max(0f, Mathf.Abs(v) - HalfWidth);
		return Mathf.Sqrt(num * num + num2 * num2);
	}

	internal Vector3 At(float u, float v)
	{
		return Middle + Along * u + Across * v;
	}
}
