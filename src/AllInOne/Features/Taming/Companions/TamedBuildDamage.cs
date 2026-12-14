// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[HarmonyPatch(typeof(WearNTear), "RPC_Damage")]
internal static class TamedBuildDamage
{
	private static void Prefix(HitData hit)
	{
		if (!Settings.Ready || hit == null || AllInOnePlugin.TamedBuildDamage == null)
		{
			return;
		}
		float num = Mathf.Clamp(AllInOnePlugin.TamedBuildDamage.Value, 0f, 100f);
		if (!(num >= 100f))
		{
			Character attacker = hit.GetAttacker();
			if (!(attacker == null) && !attacker.IsPlayer() && attacker.IsTamed())
			{
				hit.m_damage.Modify(num / 100f);
			}
		}
	}
}
