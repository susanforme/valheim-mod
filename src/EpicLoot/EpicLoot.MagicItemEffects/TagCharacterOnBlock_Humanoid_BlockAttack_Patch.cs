using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Humanoid), "BlockAttack")]
public static class TagCharacterOnBlock_Humanoid_BlockAttack_Patch
{
	[UsedImplicitly]
	private static void Prefix(Humanoid __instance, Character attacker)
	{
		if (attacker != null && !attacker.IsStaggering())
		{
			float num = 1f;
			if (__instance is Player player)
			{
				num += player.GetTotalActiveMagicEffectValue(MagicEffectType.ModifyStaggerDuration, 0.01f);
			}
			ModifyStaggerDuration.TagTarget(attacker, num);
		}
	}
}
