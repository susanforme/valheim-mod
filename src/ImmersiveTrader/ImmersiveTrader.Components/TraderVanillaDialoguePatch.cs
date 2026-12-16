using System;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Components;

[HarmonyPatch(typeof(Chat), "SetNpcText", new Type[]
{
	typeof(GameObject),
	typeof(Vector3),
	typeof(float),
	typeof(float),
	typeof(string),
	typeof(string),
	typeof(bool)
})]
internal static class TraderVanillaDialoguePatch
{
	private static bool Prefix(GameObject __0)
	{
		if (TraderBanter.Emitting || __0 == null)
		{
			return true;
		}
		if (__0.GetComponent<TraderNpc>() == null)
		{
			return __0.GetComponentInParent<TraderNpc>() == null;
		}
		return false;
	}
}
