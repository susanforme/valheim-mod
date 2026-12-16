using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class SkillEvents : MonoBehaviour
{
	private CreatureSkills owner;

	public void TdSkill(string step)
	{
		if (owner == null)
		{
			owner = GetComponentInParent<CreatureSkills>();
		}
		if (owner != null)
		{
			owner.Event(step);
		}
	}
}
