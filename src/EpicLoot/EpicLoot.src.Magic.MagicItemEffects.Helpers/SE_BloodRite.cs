using EpicLoot.MagicItemEffects.Shards;
using UnityEngine;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

public class SE_BloodRite : StatusEffect
{
	private static string DiscountText => $"-{Mathf.RoundToInt(KillsReduceNextBloodCost.BankedReduction * 100f)}%";

	public override string GetIconText()
	{
		string iconText = base.GetIconText();
		if (!string.IsNullOrEmpty(iconText))
		{
			return iconText + "\n" + DiscountText;
		}
		return DiscountText;
	}

	public override string GetTooltipString()
	{
		return "$mod_epicloot_se_bloodrite_discount: <color=orange>" + DiscountText + "</color>";
	}

	public override bool IsDone()
	{
		if (!(KillsReduceNextBloodCost.BankedReduction <= 0f) && !(Player.m_localPlayer == null) && Player.m_localPlayer.HasActiveMagicEffect(MagicEffectType.KillsReduceNextBloodCost))
		{
			return base.IsDone();
		}
		return true;
	}

	public override void Stop()
	{
		base.Stop();
		if (m_character == Player.m_localPlayer)
		{
			KillsReduceNextBloodCost.ClearBank();
		}
	}
}
