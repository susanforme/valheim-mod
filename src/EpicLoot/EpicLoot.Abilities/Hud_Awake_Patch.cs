using HarmonyLib;
using UnityEngine;

namespace EpicLoot.Abilities;

[HarmonyPatch(typeof(Hud), "Awake")]
public static class Hud_Awake_Patch
{
	public static void Postfix(Hud __instance)
	{
		Object.Instantiate(EpicAssets.AbilityBar, __instance.m_rootObject.transform, worldPositionStays: false).AddComponent<AbilityBar>();
	}
}
