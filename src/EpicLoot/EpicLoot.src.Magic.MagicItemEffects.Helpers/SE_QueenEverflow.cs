using System.Text;
using UnityEngine;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

public class SE_QueenEverflow : StatusEffect
{
	public int Stacks = 1;

	public float RegenPerStack;

	private float TotalRegenBonus => RegenPerStack * (float)Stacks;

	public override void ModifyHealthRegen(ref float regenMultiplier)
	{
		regenMultiplier += TotalRegenBonus;
	}

	public override void ModifyStaminaRegen(ref float staminaRegen)
	{
		staminaRegen += TotalRegenBonus;
	}

	public override void ModifyEitrRegen(ref float eitrRegen)
	{
		eitrRegen += TotalRegenBonus;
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
		string arg = Mathf.RoundToInt(TotalRegenBonus * 100f).ToString();
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendFormat("$se_healthregen: <color=orange>+{0}%</color>\n", arg);
		stringBuilder.AppendFormat("$se_staminaregen: <color=orange>+{0}%</color>\n", arg);
		stringBuilder.AppendFormat("$se_eitrregen: <color=orange>+{0}%</color>\n", arg);
		return stringBuilder.ToString();
	}
}
