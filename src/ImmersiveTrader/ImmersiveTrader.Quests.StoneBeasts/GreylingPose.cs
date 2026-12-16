using UnityEngine;

namespace ImmersiveTrader.Quests.StoneBeasts;

internal static class GreylingPose
{
	internal struct Bone(string name, float length, Quaternion stone)
	{
		public string Name = name;

		public float Length = length;

		public Quaternion Stone = stone;
	}

	internal const float RigScale = 1.1f;

	internal const float StoneDrop = 0.3f;

	internal static readonly Bone[] Bones = new Bone[21]
	{
		new Bone("root", 1f, new Quaternion(0f, 0f, 0f, 1f)),
		new Bone("spine1", 1f, new Quaternion(0.525731f, 0f, 0f, 0.850651f)),
		new Bone("spine2", 0.7846f, new Quaternion(0.707241f, 0f, 0f, 0.706973f)),
		new Bone("spine3", 0.7606f, new Quaternion(0.395643f, 0f, 0f, 0.918404f)),
		new Bone("head", 0.8785f, new Quaternion(0.542183f, 0f, 0f, 0.84026f)),
		new Bone("l_hip", 1f, new Quaternion(0f, -0.051579f, 0.084612f, 0.995078f)),
		new Bone("l_leg1", 0.8006f, new Quaternion(-0.424907f, -0.06169f, -0.049316f, 0.901785f)),
		new Bone("l_leg2", 0.6175f, new Quaternion(0.440854f, -0.072472f, -0.0851f, 0.890592f)),
		new Bone("l_foot", 1.2555f, new Quaternion(0.976498f, -0.049598f, -0.154389f, 0.141972f)),
		new Bone("l_shoulder", 0.8785f, new Quaternion(0.387033f, 0.062178f, -0.054818f, 0.918332f)),
		new Bone("l_arm1", 1.2539f, new Quaternion(0.330772f, -0.089833f, 0.511605f, 0.787896f)),
		new Bone("l_arm2", 0.6878f, new Quaternion(-0.238102f, 0.639294f, 0.35277f, 0.64044f)),
		new Bone("l_hand", 0.7366f, new Quaternion(-0.128376f, 0.737912f, 0.471299f, 0.465707f)),
		new Bone("r_hip", 1f, new Quaternion(0f, 0.051579f, -0.084612f, 0.995078f)),
		new Bone("r_leg1", 0.9038f, new Quaternion(-0.424907f, 0.06169f, 0.049316f, 0.901785f)),
		new Bone("r_leg2", 0.6118f, new Quaternion(0.440854f, 0.072472f, 0.0851f, 0.890592f)),
		new Bone("r_foot", 1.0528f, new Quaternion(0.976498f, 0.049598f, 0.154389f, 0.141972f)),
		new Bone("r_shoulder", 0.8785f, new Quaternion(0.387033f, -0.062178f, 0.054818f, 0.918332f)),
		new Bone("r_arm1", 1.4655f, new Quaternion(0.330772f, 0.089833f, -0.511605f, 0.787896f)),
		new Bone("r_arm2", 0.6767f, new Quaternion(-0.238102f, -0.639294f, -0.35277f, 0.64044f)),
		new Bone("r_hand", 1.0098f, new Quaternion(-0.128376f, -0.737912f, -0.471299f, 0.465707f))
	};
}
