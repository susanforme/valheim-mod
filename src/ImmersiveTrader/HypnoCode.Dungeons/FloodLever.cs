using UnityEngine;

namespace HypnoCode.Dungeons;

public static class FloodLever
{
	internal static Lever Make(Transform parent, Vector3 localPosition, Quaternion localRotation, FloodVolume flood, string label = "the room")
	{
		return Lever.MakeFlood(parent, localPosition, localRotation, flood, label);
	}
}
