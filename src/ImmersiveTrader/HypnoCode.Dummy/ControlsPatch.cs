using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Dummy;

[HarmonyPatch(typeof(Player), "SetControls")]
internal static class ControlsPatch
{
	private static void Prefix(Player __instance, ref Vector3 movedir, ref bool attack, ref bool attackHold, ref bool secondaryAttack, ref bool secondaryAttackHold, ref bool block, ref bool blockHold, ref bool jump, ref bool crouch, ref bool run, ref bool autoRun)
	{
		if (Training.Active && !(__instance != Player.m_localPlayer))
		{
			Training.Controls(ref movedir, ref attack, ref attackHold, ref secondaryAttack, ref secondaryAttackHold, ref block, ref blockHold, ref jump, ref crouch, ref run, ref autoRun);
		}
	}
}
