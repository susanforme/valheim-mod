using HarmonyLib;
using HypnoCode.Dummy;
using ImmersiveTrader.Components;
using UnityEngine;

namespace ImmersiveTrader.Patches;

[HarmonyPatch(typeof(Humanoid), "StartAttack")]
internal static class SafeZoneAttackPatch
{
	private static float _nextMessage;

	private static bool Prefix(Humanoid __instance, ref bool __result)
	{
		if (!(__instance is Player player) || player != Player.m_localPlayer)
		{
			return true;
		}
		if (!TraderSafeZone.Contains(player.transform.position))
		{
			return true;
		}
		if (Training.Active)
		{
			return true;
		}
		if (Time.time >= _nextMessage)
		{
			_nextMessage = Time.time + 3f;
			player.Message(MessageHud.MessageType.Center, Tr.T("No fighting inside the trader's camp."));
		}
		__result = false;
		return false;
	}
}
