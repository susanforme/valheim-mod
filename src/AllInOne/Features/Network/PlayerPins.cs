using HarmonyLib;
using UnityEngine;

namespace AllInOne.Networking.Client;

[HarmonyPatch(typeof(Minimap), "UpdatePlayerPins")]
internal static class PlayerPins
{
	private static void Postfix(Minimap __instance)
	{
		var players = __instance.m_tempPlayerInfo;
		var pins = __instance.m_playerPins;
		if (pins.Count == 0 || players.Count != pins.Count || !NetworkSettings.Interpolate) return;
		float now = Time.unscaledTime;
		for (int i = 0; i < pins.Count; i++)
		{
			var info = players[i];
			if (!info.m_publicPosition || !PublicPositions.Sample(info.m_characterID, now, out var pos)) continue;
			if (pins[i].m_pos == pos) continue;
			pins[i].m_pos = pos;
			__instance.m_pinUpdateRequired = true;
		}
	}
}
