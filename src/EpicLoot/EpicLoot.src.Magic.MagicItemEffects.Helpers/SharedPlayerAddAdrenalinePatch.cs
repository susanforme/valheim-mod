using System;
using EpicLoot.MagicItemEffects.Shards;
using HarmonyLib;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

[HarmonyPatch(typeof(Player), "AddAdrenaline")]
internal static class SharedPlayerAddAdrenalinePatch
{
	private struct AdrenalineChange
	{
		public float Before;

		public bool WasGain;
	}

	[HarmonyPrefix]
	private static void PreAddAdrenaline(Player __instance, float v, out AdrenalineChange __state)
	{
		__state = new AdrenalineChange
		{
			Before = __instance.GetAdrenaline(),
			WasGain = (v > 0f)
		};
	}

	[HarmonyPostfix]
	private static void PostAddAdrenaline(Player __instance, AdrenalineChange __state)
	{
		try
		{
			AfterAddAdrenaline(__instance, __state);
		}
		catch (Exception e)
		{
			DispatchGuard.Report("AddAdrenaline postfix", e);
		}
	}

	private static void AfterAddAdrenaline(Player __instance, AdrenalineChange __state)
	{
		if (__instance != Player.m_localPlayer)
		{
			return;
		}
		float maxAdrenaline = __instance.GetMaxAdrenaline();
		if (!(maxAdrenaline <= 0f))
		{
			float adrenaline = __instance.GetAdrenaline();
			bool num = __state.Before < maxAdrenaline && adrenaline >= maxAdrenaline;
			bool flag = __state.WasGain && __state.Before > 1f && adrenaline <= 0.01f;
			if (num || flag)
			{
				SummonBatWhenActivatingAdrenaline.OnAdrenalineActivated(__instance);
				AdrenalineCharge.OnAdrenalineActivated(__instance);
				AdrenalineFrostWave.OnAdrenalineActivated(__instance);
				AdrenalineIncreasesHealthRegen.OnAdrenalineActivated(__instance);
			}
		}
	}
}
