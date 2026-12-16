using System.Globalization;
using UnityEngine;

namespace HypnoCode.Sea;

internal sealed class SeaSite
{
	internal int Index;

	internal string Kind;

	internal Vector3 Pos;

	internal float Yaw;

	internal float Radius;

	internal bool Found;

	internal Vector3 Along => Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward;

	internal Vector3 Across => Quaternion.Euler(0f, Yaw, 0f) * Vector3.right;

	public override string ToString()
	{
		return Kind + " #" + Index + (Found ? (" at " + Pos.x.ToString("0", CultureInfo.InvariantCulture) + ", " + Pos.z.ToString("0", CultureInfo.InvariantCulture)) : " (no place found)");
	}
}
