using System;
using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Character), "OnDeath")]
internal static class QuestCreatureDeathPatch
{
	internal const string Mark = "it_qcreature";

	private static void Prefix(Character __instance, HitData ___m_lastHit)
	{
		try
		{
			if (!__instance || __instance is Player)
			{
				return;
			}
			ZNetView component = __instance.GetComponent<ZNetView>();
			if ((bool)component && component.IsValid() && component.IsOwner())
			{
				ZDOID uid = component.GetZDO().m_uid;
				string text = uid.UserID + ";" + uid.ID;
				QuestProgress.MarkKilled(text);
				Character character = ___m_lastHit?.GetAttacker();
				bool flag = (bool)character && !(character is Player) && !character.IsTamed() && character != __instance && !QuestGuards.IsGuard(character);
				if (flag)
				{
					QuestProgress.MarkStolen(text);
				}
				if (component.GetZDO().GetBool("it_qcreature"))
				{
					QuestAreaNet.Report("qdead:" + text + (flag ? "|stolen" : ""), __instance.transform.position);
				}
			}
		}
		catch (Exception)
		{
		}
	}
}
