using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects.Shards;

public static class RollCleanse
{
	[HarmonyPatch(typeof(Player), "UpdateDodge")]
	private static class UpdateDodge_Patch
	{
		[UsedImplicitly]
		private static void Postfix(Player __instance)
		{
			if (!(__instance != Player.m_localPlayer))
			{
				bool inDodge = __instance.m_inDodge;
				bool num = inDodge && !_wasInDodge;
				_wasInDodge = inDodge;
				if (num)
				{
					ApplyCleanse(__instance);
				}
			}
		}
	}

	private static bool _wasInDodge;

	private static void ApplyCleanse(Player player)
	{
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.RollCleanse);
		if (totalActiveMagicEffectValue <= 0f)
		{
			return;
		}
		foreach (StatusEffect statusEffect in player.GetSEMan().GetStatusEffects())
		{
			if ((statusEffect is SE_Poison || statusEffect is SE_Burning) && statusEffect.m_ttl > 0f)
			{
				statusEffect.m_time += totalActiveMagicEffectValue;
			}
		}
	}
}
