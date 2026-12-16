using UnityEngine;

namespace HypnoCode.ItIsle;

internal sealed class LevOval : LevShape
{
	private const float HalfX = 48f;

	private const float HalfZ = 38f;

	private const float Edge = 1.15f;

	internal LevOval()
	{
		Width = 128;
		Reach = 65f;
		BodyScale = 1.5f;
		BodySink = 16f;
		BodyShift = new Vector3(-6f, 0f, 0f);
	}

	internal override float Height(float x, float z)
	{
		float num = x / 48f;
		float num2 = z / 38f;
		float num3 = Mathf.Sqrt(num * num + num2 * num2);
		if (num3 > 1.15f)
		{
			return float.NaN;
		}
		if (num3 <= 0.35f)
		{
			return 5f;
		}
		if (num3 <= 0.55f)
		{
			return Mathf.Lerp(5f, 3.6f, LevShape.Smooth((num3 - 0.35f) / 0.2f));
		}
		if (num3 <= 0.75f)
		{
			return 3.6f;
		}
		if (num3 <= 1f)
		{
			return Mathf.Lerp(3.6f, 0.3f, LevShape.Smooth((num3 - 0.75f) / 0.25f));
		}
		return Mathf.Lerp(0.3f, -4f, LevShape.Smooth((num3 - 1f) / 0.14999998f));
	}
}
