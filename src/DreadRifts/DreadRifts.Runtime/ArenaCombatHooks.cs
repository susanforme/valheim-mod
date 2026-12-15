using DreadRifts.Core;
using HarmonyLib;
using UnityEngine;

namespace DreadRifts.Runtime;

internal static class ArenaCombatHooks
{
	[HarmonyPatch(typeof(Character), "RPC_Damage")]
	private static class Damage
	{
		private static void Prefix(Character __instance, HitData hit, out float __state)
		{
			__state = __instance.GetHealth();
			RiftClient riftClient = Plugin.Instance?.Client;
			if (riftClient == null)
			{
				return;
			}
			RiftActor component = __instance.GetComponent<RiftActor>();
			Player player = hit.GetAttacker() as Player;
			if ((bool)component && (bool)player && (bool)component.View && component.View.IsValid() && component.View.IsOwner())
			{
				component.View.GetZDO().Set("dr_last_hit_player", player.GetPlayerID());
				RunState runState = Plugin.Instance.Server.FindRun(component.RunId) ?? riftClient.Run;
				if (runState?.Id == component.RunId && runState.Phase == RunPhase.Combat && runState.BattleRoster.Contains(player.GetPlayerID()))
				{
					hit.ApplyModifier(1f + 0.08f * (float)ArenaProgress.Stacks(runState, player.GetPlayerID(), 0));
				}
			}
			if (__instance == Player.m_localPlayer && riftClient.InTrial && riftClient.Run.Phase == RunPhase.Combat)
			{
				hit.ApplyModifier(1f - 0.05f * (float)ArenaProgress.Stacks(riftClient.Run, riftClient.PlayerId, 1));
			}
		}

		private static void Postfix(Character __instance, HitData hit, float __state)
		{
			float num = Mathf.Max(0f, __state - Mathf.Max(0f, __instance.GetHealth()));
			if (num <= 0f || !Plugin.Instance)
			{
				return;
			}
			if (__instance == Player.m_localPlayer && Plugin.Instance.Client.InTrial)
			{
				Plugin.Instance.Client.InterruptRescue();
			}
			RiftActor component = __instance.GetComponent<RiftActor>();
			Player player = hit.GetAttacker() as Player;
			if ((bool)component && (bool)player && (bool)component.View && component.View.IsValid() && component.View.IsOwner() && component.RunId.Length != 0)
			{
				RunState runState = Plugin.Instance.Server.FindRun(component.RunId) ?? Plugin.Instance.Client.Run;
				if (!(runState?.Id != component.RunId) && runState.Report != null)
				{
					Plugin.Instance.Wire.Request(new RiftRequest
					{
						Command = "battle_hit",
						RunId = component.RunId,
						ActorId = component.ActorId,
						NetworkId = RiftWire.Identity(component.View.GetZDO()),
						TargetPlayer = player.GetPlayerID(),
						Amount = num,
						Encounter = runState.Report.Encounter
					});
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "UseStamina")]
	private static class Stamina
	{
		private static void Prefix(Player __instance, ref float __0)
		{
			RiftClient riftClient = Plugin.Instance?.Client;
			if (__instance == Player.m_localPlayer && riftClient != null && riftClient.InTrial && riftClient.Run.Phase == RunPhase.Combat)
			{
				__0 *= 1f - 0.08f * (float)ArenaProgress.Stacks(riftClient.Run, riftClient.PlayerId, 3);
			}
		}
	}
}
