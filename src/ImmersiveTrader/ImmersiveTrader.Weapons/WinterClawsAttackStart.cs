using HarmonyLib;

namespace ImmersiveTrader.Weapons;

[HarmonyPatch(typeof(Attack), "Start")]
internal static class WinterClawsAttackStart
{
	private static readonly AccessTools.FieldRef<Attack, int> Level = AccessTools.FieldRefAccess<Attack, int>("m_currentAttackCainLevel");

	private static void Postfix(Attack __instance, bool __result, Humanoid character, ItemDrop.ItemData weapon)
	{
		if (__result && character != null && weapon != null && weapon.m_shared != null && !(weapon.m_shared.m_name != WinterClaws.ItemName) && __instance.m_attackType == Attack.AttackType.Projectile)
		{
			int attackChainLevels = __instance.m_attackChainLevels;
			int num = Level(__instance);
			__instance.m_projectileBursts = ((attackChainLevels <= 1 || num != attackChainLevels - 1) ? 1 : 2);
		}
	}
}
