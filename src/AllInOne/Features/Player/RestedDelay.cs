// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[HarmonyPatch(typeof(SE_Cozy), "UpdateStatusEffect")]
internal static class Patch_SE_Cozy_Delay
{
	private const float Vanilla = 20f;

	private static readonly ConditionalWeakTable<SE_Cozy, StrongBox<float>> Original = new ConditionalWeakTable<SE_Cozy, StrongBox<float>>();

	private static readonly AccessTools.FieldRef<StatusEffect, Character> _character = AccessTools.FieldRefAccess<StatusEffect, Character>("m_character");

	private static void Prefix(SE_Cozy __instance)
	{
		if (AllInOnePlugin.RestedDelay != null && (object)_character(__instance) == Player.m_localPlayer)
		{
			StrongBox<float> value = Original.GetValue(__instance, (SE_Cozy se) => new StrongBox<float>(se.m_delay));
			float value2 = AllInOnePlugin.RestedDelay.Value;
			__instance.m_delay = (Mathf.Approximately(value2, 20f) ? value.Value : Mathf.Clamp(value2, 0f, 20f));
		}
	}
}
