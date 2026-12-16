using HarmonyLib;

namespace HypnoCode.Dummy;

[HarmonyPatch(typeof(Character), "RPC_Damage")]
internal static class HarmlessPatch
{
	private static void Prefix(Character __instance, HitData hit)
	{
		try
		{
			if (hit != null && !(__instance == null) && __instance.IsPlayer())
			{
				Character attacker = hit.GetAttacker();
				if (!(attacker == null) && !(attacker.GetComponent<TrainingDummyBase>() == null))
				{
					hit.m_damage = default;
					hit.m_pushForce = 0f;
					hit.m_staggerMultiplier = 0f;
					hit.m_statusEffectHash = 0;
					hit.m_backstabBonus = 1f;
					hit.m_blockable = true;
				}
			}
		}
		catch
		{
		}
	}
}
