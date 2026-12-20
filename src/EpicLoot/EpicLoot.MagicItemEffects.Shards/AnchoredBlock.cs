using EpicLoot.src.Magic.MagicItemEffects.Helpers;

namespace EpicLoot.MagicItemEffects.Shards;

public static class AnchoredBlock
{
	public static void Apply(ItemDrop.ItemData __instance, ref float baseBlock)
	{
		Player playerWithEquippedItem = PlayerExtensions.GetPlayerWithEquippedItem(__instance);
		if (!(playerWithEquippedItem == null))
		{
			float totalActiveMagicEffectValue = playerWithEquippedItem.GetTotalActiveMagicEffectValue(MagicEffectType.AnchoredBlock);
			if (totalActiveMagicEffectValue != 0f)
			{
				float num = totalActiveMagicEffectValue * (PenaltyScaling.MovementPenalty(playerWithEquippedItem) * 100f);
				baseBlock += num;
			}
		}
	}
}
