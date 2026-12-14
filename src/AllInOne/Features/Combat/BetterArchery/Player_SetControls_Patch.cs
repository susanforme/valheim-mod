using HarmonyLib;
using UnityEngine;

namespace BetterArchery;

[HarmonyPatch(typeof(Player), "SetControls")]
public static class Player_SetControls_Patch
{
	private static void Prefix(Player __instance, ref Vector3 movedir, ref bool attack, ref bool attackHold, ref bool secondaryAttack, ref bool secondaryAttackHold, ref bool block, ref bool blockHold, ref bool jump, ref bool crouch, ref bool run, ref bool autoRun, bool dodge = false)
	{
		if (!BetterArchery.ConfigBowZoomEnabled.Value)
		{
			return;
		}
		if (attackHold)
		{
			if (BetterArchery.BowDrawCancelEnabled.Value && BetterArchery.IsBowDrawCancelPressed())
			{
				CrouchBowDrawOverlay.CancelBowDraw(__instance);
			}
			else if (BetterArchery.IsBowZoomHeld())
			{
				blockHold = false;
			}
		}
		else
		{
			ItemDrop.ItemData leftItem = __instance.GetLeftItem();
			if (leftItem != null && leftItem.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Bow && BetterArchery.__ZoomState == BetterArchery.ZoomState.ZoomingIn)
			{
				blockHold = false;
			}
		}
	}
}
