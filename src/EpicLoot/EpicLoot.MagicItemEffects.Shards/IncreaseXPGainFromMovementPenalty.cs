using EpicLoot.MagicItemEffects.Helpers;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects.Shards;

public static class IncreaseXPGainFromMovementPenalty
{
	[HarmonyPatch(typeof(Skills), "RaiseSkill")]
	private static class RaiseSkill_Patch
	{
		[UsedImplicitly]
		private static void Prefix(Skills __instance, ref float factor)
		{
			if (SkillXpGrant.InProgress)
			{
				return;
			}
			Player player = __instance.m_player;
			if (!(player == null))
			{
				float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.IncreaseXPGainFromMovementPenalty, 0.01f);
				if (totalActiveMagicEffectValue != 0f)
				{
					factor *= 1f + totalActiveMagicEffectValue * PenaltyScaling.MovementPenaltyFactor(player);
				}
			}
		}
	}
}
