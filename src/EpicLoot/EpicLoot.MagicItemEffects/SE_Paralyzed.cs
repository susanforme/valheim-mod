using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public class SE_Paralyzed : StatusEffect
{
	public void Setup(float lifetime)
	{
		m_ttl = Mathf.Max(lifetime, GetRemaningTime());
		ResetTime();
	}

	public override void ModifySpeed(float baseSpeed, ref float speed, Character character, Vector3 dir)
	{
		speed *= 0f;
	}
}
