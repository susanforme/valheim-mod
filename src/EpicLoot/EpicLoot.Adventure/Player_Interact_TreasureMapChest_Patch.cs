using System;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.Adventure;

[HarmonyPatch(typeof(Player), "Interact")]
public static class Player_Interact_TreasureMapChest_Patch
{
	public static bool Prefix(Player __instance, GameObject go, bool hold, bool alt)
	{
		if (go == null || !(go.GetComponentInParent<Interactable>() is Container container) || !TreasureMapChest.IsBuyer(container, __instance.GetPlayerID()))
		{
			return true;
		}
		if (__instance.InAttack() || __instance.InDodge() || (hold && Time.time - __instance.m_lastHoverInteractTime < 0.2f))
		{
			return false;
		}
		__instance.m_lastHoverInteractTime = Time.time;
		if (VanillaInteract(container, __instance, hold, alt))
		{
			((Humanoid)__instance).DoInteractAnimation(container.gameObject);
		}
		return false;
	}

	[HarmonyReversePatch(HarmonyReversePatchType.Original)]
	[HarmonyPatch(typeof(Container), "Interact")]
	public static bool VanillaInteract(Container instance, Humanoid character, bool hold, bool alt)
	{
		throw new NotImplementedException("Harmony reverse patch stub");
	}
}
