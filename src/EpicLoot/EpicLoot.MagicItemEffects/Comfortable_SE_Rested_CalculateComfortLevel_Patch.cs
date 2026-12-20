using System;
using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(SE_Rested), "CalculateComfortLevel", new Type[] { typeof(Player) })]
public class Comfortable_SE_Rested_CalculateComfortLevel_Patch
{
	[UsedImplicitly]
	private static void Postfix(Player player, ref int __result)
	{
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.Comfortable);
		__result += (int)totalActiveMagicEffectValue;
	}
}
