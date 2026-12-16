using System;
using HarmonyLib;

namespace ImmersiveTrader.Quests.Wyrm;

[HarmonyPatch(typeof(Character), "OnDeath")]
internal static class EncounterDeath
{
	private static void Prefix(Character __instance)
	{
		try
		{
			ZNetView zNetView = (__instance ? __instance.GetComponent<ZNetView>() : null);
			if ((bool)zNetView && zNetView.IsValid() && zNetView.IsOwner() && zNetView.GetZDO().GetBool("it_sea"))
			{
				ZDOID uid = zNetView.GetZDO().m_uid;
				QuestAreaNet.Report("seadied:" + uid.UserID + ";" + uid.ID, __instance.transform.position);
			}
		}
		catch (Exception)
		{
		}
	}

	private static void Postfix(Character __instance)
	{
		if ((bool)__instance && (bool)__instance.GetComponent<WyrmBrain>())
		{
			SeaEncounterRunner.Deaths++;
		}
	}
}
