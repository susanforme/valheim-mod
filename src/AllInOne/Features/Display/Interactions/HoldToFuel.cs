// Adapted from shudnal My Little UI 1.2.35. See Modules.md.
using System;
using System.Collections;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Display;

internal static class HoldToFuel
{
	[HarmonyPatch(typeof(Switch), "Interact")]
	public static class Switch_Interact_HoldToRepeat
	{
		public static bool Prefix(Switch __instance, bool hold)
		{
			return !DisplayModule.Enabled || !DisplayModule.hoverSmelterHoldToAddSeveral.Value || !hold || worker == null || activeSwitch != __instance;
		}

		public static void Postfix(Switch __instance, Humanoid character, bool hold, bool __runOriginal)
		{
			if (DisplayModule.Enabled && DisplayModule.hoverSmelterHoldToAddSeveral.Value && hold && __runOriginal && worker == null && (bool)character && !(character != Player.m_localPlayer))
			{
				Smelter smelter = GetSmelter(__instance);
				if (__instance.m_onUse != null && (bool)smelter && (__instance == smelter.m_addOreSwitch || __instance == smelter.m_addWoodSwitch))
				{
					activeSwitch = __instance;
					worker = AddOnHold(__instance, smelter, character);
					DisplayModule.instance.StartCoroutine(worker);
				}
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnDestroy")]
	private static class InventoryGui_OnDestroy_StopWorker
	{
		private static void Prefix() => StopWorker();
	}

	internal static void StopWorker()
	{
		if (worker != null && DisplayModule.instance)
			DisplayModule.instance.StopCoroutine(worker);
		worker = null;
		activeSwitch = null;
	}

	private static readonly WaitForSeconds wait = new WaitForSeconds(0.1f);

	private const float delay = 0.4f;

	private static IEnumerator worker;

	private static Switch activeSwitch;

	private static Smelter GetSmelter(Switch sw)
	{
		if (!sw)
		{
			return null;
		}
		if (sw.m_onUse != null)
		{
			Delegate[] invocationList = sw.m_onUse.GetInvocationList();
			foreach (Delegate obj in invocationList)
			{
				if (obj.Target is Smelter smelter && (smelter.m_addOreSwitch == sw || smelter.m_addWoodSwitch == sw))
				{
					return smelter;
				}
			}
		}
		Smelter componentInParent = sw.GetComponentInParent<Smelter>();
		return ((bool)componentInParent && (componentInParent.m_addOreSwitch == sw || componentInParent.m_addWoodSwitch == sw)) ? componentInParent : null;
	}

	public static IEnumerator AddOnHold(Switch addOreFuelSwitch, Smelter smelter, Humanoid human)
	{
		try
		{
			yield return new WaitForSeconds(0.4f);
			if (!CanContinue())
			{
				yield break;
			}
			bool allowed = false;
			yield return Network.InteractionAuthority.Authorize(smelter, Network.InteractionAuthority.Operation.Fuel, ok => allowed = ok);
			if (!allowed || !CanContinue()) yield break;
			if (!smelter.m_nview.IsOwner())
			{
				smelter.m_nview.ClaimOwnership();
				for (int i = 0; i < 5; i++)
				{
					if (!CanContinue())
					{
						break;
					}
					if (smelter.m_nview.IsOwner())
					{
						break;
					}
					yield return wait;
				}
			}
			while (CanContinue() && smelter.m_nview.IsOwner() && HaveRoomForOreFuel() && addOreFuelSwitch.m_onUse != null && addOreFuelSwitch.m_onUse(addOreFuelSwitch, human, null))
			{
				yield return wait;
			}
		}
		finally
		{
			worker = null;
			activeSwitch = null;
		}
		bool CanContinue()
		{
			return DisplayModule.Enabled && DisplayModule.hoverSmelterHoldToAddSeveral.Value && (bool)addOreFuelSwitch && (bool)smelter && (bool)smelter.m_nview && smelter.m_nview.IsValid() && (bool)human && human == Player.m_localPlayer && human.IsOwner() && PrivateArea.CheckAccess(smelter.transform.position, 0f, false) && !Player.m_localPlayer.IsDead() && ZInput.GetButton("Use") && ZInput.GetButtonPressedTimer("Use") >= 0.4f && Player.m_localPlayer.GetHoverObject() == addOreFuelSwitch.gameObject;
		}
		bool HaveRoomForOreFuel()
		{
			return (addOreFuelSwitch == smelter.m_addOreSwitch && smelter.GetQueueSize() < smelter.m_maxOre) || (addOreFuelSwitch == smelter.m_addWoodSwitch && smelter.GetFuel() < (float)smelter.m_maxFuel);
		}
	}
}
