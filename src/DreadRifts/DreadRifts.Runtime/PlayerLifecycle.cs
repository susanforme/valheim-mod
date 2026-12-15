using System;
using DreadRifts.Core;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace DreadRifts.Runtime;

internal static class PlayerLifecycle
{
	[HarmonyPatch(typeof(Player), "OnDeath")]
	private static class Death
	{
		[HarmonyPriority(800)]
		private static void Prefix(Player __instance, out bool __state)
		{
			__state = __instance == Player.m_localPlayer && (bool)Plugin.Instance && Plugin.Instance.Client.InTrial;
			if (__state)
			{
				deathScope++;
				ArenaSpectator.Begin(__instance);
				Plugin.Instance.Client.Send("death");
				Plugin.Instance.Client.Close();
			}
		}

		[HarmonyPriority(0)]
		private static Exception Finalizer(Exception __exception, bool __state)
		{
			if (__state)
			{
				deathScope--;
			}
			return __exception;
		}
	}

	[HarmonyPatch(typeof(ZoneSystem), "GetGlobalKey", new Type[] { typeof(GlobalKeys) })]
	private static class NativeDeathRules
	{
		private static bool Prefix(GlobalKeys key, ref bool __result)
		{
			if (deathScope <= 0)
			{
				return true;
			}
			switch (key)
			{
			case GlobalKeys.DeathKeepInventory:
				__result = true;
				return false;
			case GlobalKeys.DeathSkillsReset:
				__result = false;
				return false;
			default:
				return true;
			}
		}
	}

	[HarmonyPatch(typeof(Skills), "OnDeath")]
	private static class SkillLoss
	{
		private static bool Prefix()
		{
			return deathScope <= 0;
		}
	}

	[HarmonyPatch(typeof(Game), "RequestRespawn")]
	private static class RespawnDelay
	{
		private static void Prefix(ref float delay, bool afterDeath)
		{
			if ((deathScope > 0) & afterDeath)
			{
				delay = 60f;
			}
		}
	}

	[HarmonyPatch(typeof(Game), "FindSpawnPoint")]
	private static class SpawnPoint
	{
		private static bool Prefix(ref Vector3 point, ref bool usedLogoutPoint, ref bool __result)
		{
			if (!Plugin.Instance || GUIManager.IsHeadless())
			{
				return true;
			}
			RiftClient client = Plugin.Instance.Client;
			if (!client.Synced)
			{
				return client.UseNativeSpawn("waiting for expedition sync");
			}
			if (!client.InTrial)
			{
				return true;
			}
			Member own = client.Own;
			if (own.Dead && client.ServerNow < own.RespawnAtMs)
			{
				point = Vector3.zero;
				usedLogoutPoint = false;
				__result = false;
				return false;
			}
			if (!client.Run.HasCheckpoint)
			{
				return client.UseNativeSpawn("arena checkpoint unavailable: run=" + client.Run.Id + " stage=" + client.Run.Stage);
			}
			point = RiftWire.Vec(client.Run.Checkpoint);
			usedLogoutPoint = false;
			ZNet.instance.SetReferencePosition(point);
			__result = ArenaRuntime.TryEnsure(client.Run, out var arena) && arena.CheckpointSupported() && ZNetScene.instance.IsAreaReady(point);
			return false;
		}
	}

	[ThreadStatic]
	private static int deathScope;
}
