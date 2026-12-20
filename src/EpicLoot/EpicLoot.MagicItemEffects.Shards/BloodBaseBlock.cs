using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;

namespace EpicLoot.MagicItemEffects.Shards;

public static class BloodBaseBlock
{
	[HarmonyPatch(typeof(Humanoid), "UpdateBlock")]
	private class BlockState_Patch
	{
		private static void Postfix(Humanoid __instance)
		{
			BloodBlockSelfDamage.OnBlockStart(__instance, MagicEffectType.BloodBaseBlock);
		}
	}

	public static void Apply(ItemDrop.ItemData __instance, ref float baseBlock)
	{
		Player playerWithEquippedItem = PlayerExtensions.GetPlayerWithEquippedItem(__instance);
		if (!(playerWithEquippedItem == null))
		{
			float totalActiveMagicEffectValue = playerWithEquippedItem.GetTotalActiveMagicEffectValue(MagicEffectType.BloodBaseBlock);
			baseBlock += totalActiveMagicEffectValue;
		}
	}
}
