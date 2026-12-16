using UnityEngine;

namespace HypnoCode.Pack;

internal sealed class PackAnchor
{
	internal Vector3 Rest;

	private readonly Transform[] bones;

	private readonly Matrix4x4[] back;

	private readonly float[] weights;

	internal PackAnchor(PackData.Skin skin, Transform[] live, Matrix4x4[] rest)
	{
		Rest = skin.Point;
		bones = new Transform[skin.Bones.Length];
		back = new Matrix4x4[skin.Bones.Length];
		weights = new float[skin.Bones.Length];
		for (int i = 0; i < skin.Bones.Length; i++)
		{
			bones[i] = live[skin.Bones[i]];
			back[i] = rest[skin.Bones[i]].inverse;
			weights[i] = skin.Weights[i];
		}
	}

	internal Vector3 World()
	{
		Vector3 zero = Vector3.zero;
		float num = 0f;
		for (int i = 0; i < bones.Length; i++)
		{
			if (!(bones[i] == null) && !(weights[i] <= 0f))
			{
				zero += (bones[i].localToWorldMatrix * back[i]).MultiplyPoint3x4(Rest) * weights[i];
				num += weights[i];
			}
		}
		if (!(num > 0f))
		{
			return Vector3.zero;
		}
		return zero / num;
	}
}
