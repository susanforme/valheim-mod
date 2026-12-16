using System;
using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Character), "OnDeath")]
internal static class QuestBossDeathPatch
{
	private static void Prefix(Character __instance)
	{
		try
		{
			if ((bool)__instance && __instance.IsBoss())
			{
				ZNetView component = __instance.GetComponent<ZNetView>();
				string text = (((bool)component && component.IsValid()) ? component.GetZDO().GetString("it_dmg") : "");
				string prefabName = Utils.GetPrefabName(__instance.gameObject);
				Plugin.Instance.LoggerGarden("Quest boss kill: " + prefabName + " fell at " + __instance.transform.position.ToString("F0") + ", hit by [" + text + "].");
				QuestBossTrophies.Drop(__instance, prefabName, text);
				QuestBossNet.Report(prefabName, __instance.transform.position, text);
			}
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Quest boss patch: " + ex.Message);
		}
	}
}
