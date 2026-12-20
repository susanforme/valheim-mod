using System;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Character), "ApplyPushback", new Type[]
{
	typeof(Vector3),
	typeof(float)
})]
public class Immovable_Character_ApplyPushback_Patch
{
	[UsedImplicitly]
	private static bool Prefix(Character __instance)
	{
		if (__instance is Player player && player.HasActiveMagicEffect(MagicEffectType.Immovable, out var _))
		{
			return !player.IsBlocking();
		}
		return true;
	}
}
