using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Player), "SetControls")]
internal static class QuestInvestigateLock
{
	private static void Prefix(Player __instance, ref Vector3 movedir, ref bool attack, ref bool attackHold, ref bool secondaryAttack, ref bool secondaryAttackHold, ref bool jump, ref bool crouch, ref bool run, ref bool autoRun, ref bool dodge, ref bool ___m_autoRun)
	{
		if (QuestInvestigate.Held(__instance))
		{
			movedir = Vector3.zero;
			attack = (attackHold = (secondaryAttack = (secondaryAttackHold = (jump = (crouch = (run = (autoRun = (dodge = false))))))));
			___m_autoRun = false;
		}
	}
}
