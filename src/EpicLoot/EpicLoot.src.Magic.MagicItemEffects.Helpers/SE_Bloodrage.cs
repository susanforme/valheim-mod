using UnityEngine;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

public class SE_Bloodrage : StatusEffect
{
	public int Stacks = 1;

	public float DamagePerStack;

	private float TotalBonus => DamagePerStack * (float)Stacks;

	public override void ModifyAttack(Skills.SkillType skill, ref HitData hitData)
	{
		hitData.m_damage.Modify(1f + TotalBonus);
	}

	public override string GetIconText()
	{
		string iconText = base.GetIconText();
		string text = $"×{Stacks}";
		if (!string.IsNullOrEmpty(iconText))
		{
			return iconText + "\n" + text;
		}
		return text;
	}

	public override string GetTooltipString()
	{
		return $"$inventory_damage: <color=orange>+{Mathf.RoundToInt(TotalBonus * 100f)}%</color>";
	}
}
