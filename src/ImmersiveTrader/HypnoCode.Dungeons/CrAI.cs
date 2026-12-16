using System;

namespace HypnoCode.Dungeons;

[Serializable]
public class CrAI
{
	public bool Aggressive = true;

	public float ViewRange = 30f;

	public float HearingRange = 20f;

	public float AlertRange = 20f;
}
