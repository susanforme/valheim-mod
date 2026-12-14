using HarmonyLib;

namespace AllInOne.Combat;

[HarmonyPatch(typeof(Humanoid), "OnDamaged")]
public static class Humanoid_OnDamaged_Patch
{
	public static void Postfix(ref Humanoid __instance, HitData hit)
	{
		if ((bool)__instance && hit.HaveAttacker() && hit.GetAttacker().IsPlayer() && ArcheryModule.ShowSneakDamage.Value)
		{
			ArcheryModule.Log(string.Format("(Humanoid) - __instance.m_name: {0}, __instance.InAttack(): {1}, __instance.m_baseAI.IsAlerted(): {2}, __instance.m_baseAI.m_alerted: {3}", new object[4]
			{
				__instance.m_name,
				__instance.InAttack(),
				__instance.m_baseAI.IsAlerted(),
				__instance.m_baseAI.m_alerted
			}));
			ArcheryModule.Log($"(Humanoid) - GetTotalPhysicalDamage: {hit.GetTotalPhysicalDamage()}, GetTotalDamage: {hit.GetTotalDamage()}");
			if (!__instance.InAttack() && !__instance.m_baseAI.IsAlerted())
			{
				hit.GetAttacker().Message(MessageHud.MessageType.TopLeft, Loc.T("BetterArchery.sneak", hit.m_backstabBonus, hit.GetTotalDamage().ToString("0.0")));
			}
		}
	}
}
