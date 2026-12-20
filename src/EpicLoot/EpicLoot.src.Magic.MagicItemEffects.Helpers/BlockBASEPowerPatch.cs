using System;
using EpicLoot.MagicItemEffects.Shards;
using HarmonyLib;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

[HarmonyPatch(typeof(ItemDrop.ItemData), "GetBaseBlockPower", new Type[] { typeof(int) })]
internal static class BlockBASEPowerPatch
{
	[HarmonyPostfix]
	private static void BlockBasePower(ItemDrop.ItemData __instance, ref float __result)
	{
		BurdenedBlock.Apply(__instance, ref __result);
		AnchoredBlock.Apply(__instance, ref __result);
		BloodBaseBlock.Apply(__instance, ref __result);
	}
}
