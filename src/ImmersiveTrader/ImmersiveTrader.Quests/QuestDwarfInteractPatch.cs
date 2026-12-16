using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Player), "Interact", new Type[]
{
	typeof(GameObject),
	typeof(bool),
	typeof(bool)
})]
[HarmonyPriority(800)]
internal static class QuestDwarfInteractPatch
{
	private static readonly MethodInfo Animate = AccessTools.Method(typeof(Player), "DoInteractAnimation");

	private static bool Prefix(Player __instance, GameObject go, bool hold, bool alt)
	{
		try
		{
			if (__instance != Player.m_localPlayer || go == null)
			{
				return true;
			}
			ZNetView componentInParent = go.GetComponentInParent<ZNetView>();
			if (componentInParent == null || !QuestDwarfFlag.Is(componentInParent))
			{
				return true;
			}
			if (hold || __instance.InAttack() || __instance.InDodge())
			{
				return false;
			}
			GameObject gameObject = componentInParent.gameObject;
			QuestInteract componentInChildren = gameObject.GetComponentInChildren<QuestInteract>();
			ImmersiveTrader.Plugin.Log.LogInfo("Quest dwarf '" + gameObject.name + "': [E] on '" + go.name + "', the quest's prompt " + ((componentInChildren != null) ? "is there" : "is not on him (nothing to ask in this step)") + ".");
			QuestDwarfOwn.Strip(gameObject);
			if (componentInChildren != null && componentInChildren.Interact(__instance, hold: false, alt) && Animate != null)
			{
				Animate.Invoke(__instance, new object[1] { gameObject });
			}
			return false;
		}
		catch (Exception ex)
		{
			ImmersiveTrader.Plugin.Log.LogWarning("Quest dwarf [E]: " + ex);
			return true;
		}
	}
}
