using UnityEngine;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

public class SE_DodgeMomentum : StatusEffect
{
	public int Stacks = 1;

	public float RegenPerStack;

	private float TotalRegenBonus => RegenPerStack * (float)Stacks;

	public override void ModifyStaminaRegen(ref float staminaRegen)
	{
		staminaRegen += TotalRegenBonus;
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
		return $"$se_staminaregen: <color=orange>+{Mathf.RoundToInt(TotalRegenBonus * 100f)}%</color>";
	}
}
