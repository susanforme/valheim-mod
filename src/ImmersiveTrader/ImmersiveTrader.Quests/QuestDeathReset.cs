using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Player), "OnDeath")]
internal static class QuestDeathReset
{
	private static void Postfix(Player __instance)
	{
		if (__instance != Player.m_localPlayer)
		{
			return;
		}
		QuestDef questDef = QuestCatalog.Get("grimvald_q3_shoal");
		if (questDef != null && QuestProgress.GetState(questDef) == QuestState.Active && QuestProgress.Step(questDef) == 2)
		{
			QuestProgress.SetStep(questDef, 1);
			QuestProgress.SetVar(questDef, "outcome", null);
			QuestProgress.SetVar(questDef, "c2", null);
		}
		QuestDef questDef2 = QuestCatalog.Get("grimvald_q4_brinewyrm");
		if (questDef2 != null && QuestProgress.GetState(questDef2) == QuestState.Active)
		{
			int num = QuestProgress.Step(questDef2);
			if (num == 1 || num == 2)
			{
				QuestProgress.SetStep(questDef2, 0);
			}
		}
		foreach (QuestDef item in QuestCatalog.All)
		{
			if (QuestProgress.GetState(item) != QuestState.Active)
			{
				continue;
			}
			int num2 = QuestProgress.Step(item);
			if (num2 >= item.Objectives.Count)
			{
				continue;
			}
			ObjectiveDef objectiveDef = item.Objectives[num2];
			if (objectiveDef.DeathBackTo >= 0 && objectiveDef.DeathBackTo < num2)
			{
				for (int i = objectiveDef.DeathBackTo; i <= num2; i++)
				{
					QuestTally.Clear(item, i);
				}
				QuestProgress.SetStep(item, objectiveDef.DeathBackTo);
				Plugin.Instance.LoggerGarden("Quest " + item.Id + ": the player died at objective " + num2 + ", back to objective " + objectiveDef.DeathBackTo + ".");
				__instance.Message(MessageHud.MessageType.TopLeft, objectiveDef.DeathText ?? Tr.F("You died: {0} starts again from \"{1}\".", item.Title, item.Objectives[objectiveDef.DeathBackTo].Text));
			}
		}
	}
}
