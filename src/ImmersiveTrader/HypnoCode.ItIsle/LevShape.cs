using UnityEngine;

namespace HypnoCode.ItIsle;

internal abstract class LevShape
{
	internal int Width;

	internal float Reach;

	internal float BodyScale;

	internal float BodySink;

	internal Vector3 BodyShift;

	internal float Sand;

	internal abstract float Height(float x, float z);

	internal virtual bool Meshed(float x, float z)
	{
		return !float.IsNaN(Height(x, z));
	}

	internal virtual float GroundHeight(float x, float z, float floor)
	{
		return Height(x, z);
	}

	protected static float Smooth(float u)
	{
		u = Mathf.Clamp01(u);
		return u * u * (3f - 2f * u);
	}
}
