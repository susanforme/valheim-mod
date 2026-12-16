using System;
using HarmonyLib;
using HypnoCode;

namespace ImmersiveTrader.Patches;

[HarmonyPatch(typeof(Player), "Update")]
internal static class ContractExpiryPatch
{
	private static void Postfix(Player __instance)
	{
		if (__instance == null || __instance != Player.m_localPlayer)
		{
			return;
		}
		try
		{
			ContractExpiry.Check(__instance);
		}
		catch (Exception ex)
		{
			LogLimit.Warn(Plugin.Log, "contract.expiry", "Contract expiry check failed: " + ex.Message);
		}
	}
}
