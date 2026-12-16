using System;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Quests.StoneBeasts;

[HarmonyPatch(typeof(ZNetScene), "Awake")]
internal static class StoneRegisterPatch
{
	private static void Postfix(ZNetScene __instance)
	{
		GameObject gameObject = new GameObject("IT stone storage");
		gameObject.SetActive(value: false);
		gameObject.transform.SetParent(__instance.transform, worldPositionStays: false);
		StoneKit.storage = gameObject;
		try
		{
			StoneStag.Register(__instance);
		}
		catch (Exception ex)
		{
			StoneKit.Log.LogError("Stone Stag registration failed: " + ex);
		}
		try
		{
			StoneGreyling.Register(__instance);
		}
		catch (Exception ex2)
		{
			StoneKit.Log.LogError("Stone Greyling registration failed: " + ex2);
		}
	}
}
