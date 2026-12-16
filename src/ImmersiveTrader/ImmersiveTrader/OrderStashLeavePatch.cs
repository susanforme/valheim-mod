using System;
using HarmonyLib;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(Game), "Shutdown")]
internal static class OrderStashLeavePatch
{
	[HarmonyPrefix]
	private static void Prefix(bool ___m_shuttingDown)
	{
		if (___m_shuttingDown)
		{
			return;
		}
		try
		{
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer != null)
			{
				OrderStash.Leave(localPlayer);
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Items of this world were not suspended on leaving: " + ex.Message);
		}
	}
}
