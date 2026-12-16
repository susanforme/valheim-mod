using System;
using HarmonyLib;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(Player), "Load")]
internal static class OrderStashEnterPatch
{
	[HarmonyPostfix]
	private static void Postfix(Player __instance)
	{
		if (Game.instance == null || ZNet.instance == null || __instance == null || __instance != Player.m_localPlayer)
		{
			return;
		}
		try
		{
			OrderStash.Enter(__instance);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Items of other worlds were not put away on entering: " + ex.Message);
		}
	}
}
