using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Hunter_Legacy;

[HarmonyPatch(typeof(Player), "Update")]
internal static class BSU_PlayerUpdate_Postfix
{
	private static float _lastTriggerTime;
	private static readonly HashSet<string> _notified = new HashSet<string>(StringComparer.Ordinal);
	private static readonly Func<Player, bool> VanillaTakeInput = AccessTools.MethodDelegate<Func<Player, bool>>(AccessTools.Method(typeof(Player), "TakeInput"));
	private static void Postfix(Player __instance)
	{
		try
		{
			if (__instance != Player.m_localPlayer || !VanillaTakeInput(__instance) || !BSU_Util.SecondaryPressedThisFrame())
			{
				return;
			}
			ItemDrop.ItemData equippedBow = BSU_Util.GetEquippedBow(__instance);
			if (equippedBow == null)
			{
				return;
			}
			string prefabName = BSU_Util.GetPrefabName(equippedBow);
			if (!BSU_Whitelist.Match(prefabName))
			{
				return;
			}
			if (!string.IsNullOrEmpty(prefabName) && _notified.Add(prefabName))
			{
				BSU_Log.Info("Secondary unlocked for '" + prefabName + "'.");
			}
			if (Time.time - _lastTriggerTime < 0.1f)
			{
				return;
			}
			_lastTriggerTime = Time.time;
			float attackCooldown = BSU_Util.GetAttackCooldown(equippedBow.m_shared?.m_secondaryAttack);
			if (!BSU_Util.IsInAttackStrict(__instance))
			{
				if (BSU_RateLimiter.IsLocked(__instance, prefabName))
				{
					BSU_Util.ClearStuckCurrentAttackIfSafe(__instance, BSU_RateLimiter.GetLastStart(__instance, prefabName), attackCooldown);
				}
				else if (BSU_Util.TryStartSecondary(__instance, equippedBow))
				{
					BSU_DrawTransitionLock.MarkSecondaryStarted(__instance, prefabName);
					BSU_RateLimiter.MarkStartedAndLock(__instance, prefabName, attackCooldown);
				}
			}
		}
		catch (Exception ex)
		{
			BSU_Log.Err("Player.Update error: " + ex.GetType().Name + ": " + ex.Message);
		}
	}
}
