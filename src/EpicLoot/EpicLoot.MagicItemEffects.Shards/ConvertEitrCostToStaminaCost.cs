using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class ConvertEitrCostToStaminaCost
{
	[HarmonyPatch(typeof(Player), "UseEitr")]
	private static class UseEitr_Patch
	{
		[UsedImplicitly]
		private static void Postfix(Player __instance, float v)
		{
			if (v <= 0f || __instance != Player.m_localPlayer)
			{
				return;
			}
			float totalActiveMagicEffectValue = __instance.GetTotalActiveMagicEffectValue(MagicEffectType.ConvertEitrCostToStaminaCost, 0.01f);
			if (!(totalActiveMagicEffectValue <= 0f))
			{
				float num = v * totalActiveMagicEffectValue;
				if (Game.m_staminaRate > 0f)
				{
					num = Mathf.Min(num, __instance.GetStamina() / Game.m_staminaRate);
				}
				if (num > 0f)
				{
					__instance.AddEitr(num);
					__instance.UseStamina(num);
				}
			}
		}
	}
}
