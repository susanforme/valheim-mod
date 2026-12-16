using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Humanoid), "BlockAttack")]
internal static class QuestParryPatch
{
	private static readonly AccessTools.FieldRef<Humanoid, float> BlockTimer = AccessTools.FieldRefAccess<Humanoid, float>("m_blockTimer");

	private static readonly MethodInfo Blocker = AccessTools.Method(typeof(Humanoid), "GetCurrentBlocker");

	private static void Prefix(Humanoid __instance, HitData hit, Character attacker, out bool __state)
	{
		__state = false;
		try
		{
			if (!(__instance != Player.m_localPlayer) && hit != null && (bool)attacker && QuestTally.WantsParry(Utils.GetPrefabName(attacker.gameObject)) && !(Vector3.Dot(hit.m_dir, __instance.transform.forward) > 0f) && Blocker?.Invoke(__instance, null) is ItemDrop.ItemData itemData)
			{
				float num = BlockTimer(__instance);
				__state = itemData.m_shared.m_timedBlockBonus > 1f && num != -1f && num < 0.25f;
			}
		}
		catch (Exception)
		{
			__state = false;
		}
	}

	private static void Postfix(Humanoid __instance, Character attacker, bool __state)
	{
		if (__state && (bool)attacker && __instance.HaveStamina() && !(__instance.GetStaggerPercentage() >= 1f))
		{
			QuestTally.Parry(Utils.GetPrefabName(attacker.gameObject));
		}
	}
}
