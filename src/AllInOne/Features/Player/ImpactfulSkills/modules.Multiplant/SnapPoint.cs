using UnityEngine;

namespace ImpactfulSkills.modules.Multiplant;

internal class SnapPoint
{
	internal Vector3 pos;

	internal Vector3 rowDir;

	internal Vector3 colDir;

	internal Vector3 origin;

	internal SnapPoint()
	{
	}

	internal SnapPoint(Vector3 pos, Vector3 rowDir, Vector3 colDir, Vector3 origin)
	{
		this.pos = pos;
		this.rowDir = rowDir;
		this.colDir = colDir;
		this.origin = origin;
	}
}
