using UnityEngine;

namespace HypnoCode.Dungeons;

internal sealed class RuneBoardSpot
{
	internal Vector3 Position;

	internal Quaternion Rotation;

	internal float Drop = 2.6f;

	internal string Colour = "blue";

	internal string Open = "";

	internal float Depth = 0.6f;

	internal bool Backing = true;

	internal string With = "";
}
