using UnityEngine;

namespace ImmersiveTrader.Quests.StoneBeasts;

internal static class StagPose
{
	internal struct Bone(string name, Quaternion sculpt, float untwist)
	{
		public string Name = name;

		public Quaternion Sculpt = sculpt;

		public float Untwist = untwist;
	}

	internal const float RigScale = 0.57f;

	internal const float HeadYaw = -77.005f;

	internal static readonly Bone[] Bones = new Bone[4]
	{
		new Bone("DEF-spine.006", new Quaternion(-0.29344f, -0.033587f, 0.008712f, 0.955348f), 0.2f),
		new Bone("DEF-neck.001", new Quaternion(-0.110128f, -0.053173f, 0.050211f, 0.991223f), 0.5f),
		new Bone("DEF-neck.004", new Quaternion(-0.271901f, -0.106039f, 0.070342f, 0.953875f), 0.75f),
		new Bone("DEF-head", new Quaternion(-0.100869f, -0.617358f, -0.080242f, 0.776051f), 1f)
	};
}
