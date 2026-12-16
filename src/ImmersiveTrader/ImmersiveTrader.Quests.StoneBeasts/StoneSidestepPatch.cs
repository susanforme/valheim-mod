using System;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Quests.StoneBeasts;

[HarmonyPatch(typeof(Character), "RPC_Damage")]
internal static class StoneSidestepPatch
{
	private static void Prefix(Character __instance, HitData hit)
	{
		try
		{
			if (__instance == null || hit == null || hit.GetTotalDamage() <= 0f)
			{
				return;
			}
			RnrSidestep component = __instance.GetComponent<RnrSidestep>();
			if (component == null)
			{
				return;
			}
			ZNetView component2 = __instance.GetComponent<ZNetView>();
			if (!(component2 == null) && component2.IsValid() && component2.IsOwner())
			{
				Character attacker = hit.GetAttacker();
				if (attacker != null && Vector3.Distance(attacker.transform.position, __instance.transform.position) < 6f)
				{
					component.Trigger(attacker.transform.position);
				}
			}
		}
		catch (Exception ex)
		{
			StoneKit.Log.LogWarning("stone sidestep: " + ex.Message);
		}
	}
}
