// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[HarmonyPatch(typeof(Tameable), "DecreaseRemainingTime")]
internal static class Patch_Tameable_DecreaseRemainingTime
{
	private static void Prefix(ref float time)
	{
		if (Settings.Ready && AllInOnePlugin.TamingTime != null)
		{
			float num = Mathf.Clamp(AllInOnePlugin.TamingTime.Value, 5f, 100f);
			if (!(num >= 99.9f))
			{
				time *= 100f / num;
			}
		}
	}
}
