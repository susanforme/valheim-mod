using System;

namespace HypnoCode.Dungeons;

[Serializable]
public class CrDrop
{
	public string Item;

	public float Chance = 1f;

	public int Min = 1;

	public int Max = 1;
}
