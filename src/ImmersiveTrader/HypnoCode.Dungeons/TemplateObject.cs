using UnityEngine;

namespace HypnoCode.Dungeons;

internal sealed class TemplateObject
{
	internal string Prefab;

	internal Vector3 Position;

	internal Quaternion Rotation = Quaternion.identity;

	internal Vector3 Scale = Vector3.one;

	internal string Info = "";
}
