using UnityEngine;

namespace ImmersiveTrader.Armor;

internal static class FrostboundArticulationMath
{
	internal static readonly string[] Names = new string[2] { "TDG_FW_Kneecap_L", "TDG_FW_Kneecap_R" };

	internal static readonly int[] From = new int[2] { 45, 49 };

	internal static readonly int[] To = new int[2] { 46, 50 };

	internal static Matrix4x4 JointFrame(int joint, Matrix4x4 from, Matrix4x4 to, Vector3 pivot, Vector3 unused)
	{
		return Matrix4x4.TRS(to.MultiplyPoint3x4(pivot), Quaternion.Slerp(from.rotation, to.rotation, 0.5f), Vector3.one);
	}
}
