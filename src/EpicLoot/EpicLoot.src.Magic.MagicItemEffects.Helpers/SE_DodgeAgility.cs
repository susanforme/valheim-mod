using UnityEngine;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

public class SE_DodgeAgility : StatusEffect
{
	public float SpeedBonus;

	public override void ModifySpeed(float baseSpeed, ref float speed, Character character, Vector3 dir)
	{
		speed += baseSpeed * SpeedBonus;
	}

	public override string GetTooltipString()
	{
		return $"$mod_epicloot_se_dodgeagility_speed: <color=orange>+{Mathf.RoundToInt(SpeedBonus * 100f)}%</color>";
	}
}
