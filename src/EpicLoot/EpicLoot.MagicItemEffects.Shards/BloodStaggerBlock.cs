using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;

namespace EpicLoot.MagicItemEffects.Shards;

public static class BloodStaggerBlock
{
	[HarmonyPatch(typeof(Humanoid), "UpdateBlock")]
	private class BlockState_Patch
	{
		private static void Postfix(Humanoid __instance)
		{
			BloodBlockSelfDamage.OnBlockStart(__instance, MagicEffectType.BloodStaggerBlock);
		}
	}

	[HarmonyPatch(typeof(Character), "AddStaggerDamage")]
	public class BloodStaggerBlock_StaggerReduction_Patch
	{
		private static void Prefix(Character __instance, ref float damage)
		{
			if (!(__instance != Player.m_localPlayer) && Player.m_localPlayer.IsBlocking())
			{
				damage *= 1f - Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.BloodStaggerBlock, 0.01f);
			}
		}
	}
}
