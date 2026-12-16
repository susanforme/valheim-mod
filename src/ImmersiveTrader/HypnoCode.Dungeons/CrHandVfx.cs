using System;

namespace HypnoCode.Dungeons;

[Serializable]
public class CrHandVfx
{
	public string Style;

	public string[] Bones;

	public float Scale = 1f;

	public float Along = 0.4f;

	public bool Light = true;
}
