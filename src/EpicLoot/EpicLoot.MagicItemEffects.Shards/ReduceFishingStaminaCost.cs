using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class ReduceFishingStaminaCost
{
	[HarmonyPatch(typeof(FishingFloat), "FixedUpdate")]
	private static class FishingFloat_FixedUpdate_Patch
	{
		[UsedImplicitly]
		private static void Prefix()
		{
			_inFishingUpdate = true;
		}

		[UsedImplicitly]
		private static void Finalizer()
		{
			_inFishingUpdate = false;
		}
	}

	[HarmonyPatch(typeof(Player), "UseStamina")]
	[HarmonyPriority(800)]
	private static class Player_UseStamina_Patch
	{
		[UsedImplicitly]
		private static void Prefix(Player __instance, ref float v)
		{
			if (_inFishingUpdate && !(v <= 0f) && !(__instance != Player.m_localPlayer))
			{
				float totalActiveMagicEffectValue = __instance.GetTotalActiveMagicEffectValue(MagicEffectType.ReduceFishingStaminaCost, 0.01f);
				if (totalActiveMagicEffectValue > 0f)
				{
					v *= Mathf.Max(0f, 1f - totalActiveMagicEffectValue);
				}
			}
		}
	}

	private static bool _inFishingUpdate;
}
