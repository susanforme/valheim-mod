using UnityEngine;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

public class SE_AdrenalineSurge : StatusEffect
{
	public float RegenBonus;

	public override void ModifyHealthRegen(ref float regenMultiplier)
	{
		regenMultiplier += RegenBonus;
	}

	public override string GetTooltipString()
	{
		return $"$se_healthregen: <color=orange>+{Mathf.RoundToInt(RegenBonus * 100f)}%</color>";
	}
}
