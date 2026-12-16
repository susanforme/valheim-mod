using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class SE_Mired : StatusEffect
{
	public float Factor = 0.6f;

	public override void ModifySpeed(float baseSpeed, ref float speed, Character character, Vector3 dir)
	{
		speed *= Factor;
	}
}
