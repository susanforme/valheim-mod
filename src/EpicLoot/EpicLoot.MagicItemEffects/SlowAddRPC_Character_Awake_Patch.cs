using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Character), "Awake")]
public static class SlowAddRPC_Character_Awake_Patch
{
	[UsedImplicitly]
	private static void Postfix(Character __instance)
	{
		__instance.m_nview?.Register("epic loot slow", (long s, float multiplier) =>
		{
			RPC_Slow(__instance, multiplier);
		});
	}

	private static void RPC_Slow(Character character, float multiplier)
	{
		if (character == null)
		{
			return;
		}
		multiplier = Slow.ClampMultiplier(multiplier);
		if (!Mathf.Approximately(multiplier, 1f))
		{
			if (!character.TryGetComponent<Slow>(out var component))
			{
				component = character.gameObject.AddComponent<Slow>();
				component.Multiplier = multiplier;
			}
			component.TimeToLive = 2f;
		}
	}
}
