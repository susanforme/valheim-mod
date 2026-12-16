namespace ImmersiveTrader.Quests;

internal static class QuestNestCount
{
	internal static void Count()
	{
		foreach (QuestDef item in QuestCatalog.All)
		{
			if (QuestProgress.GetState(item) == QuestState.Active)
			{
				int num = QuestProgress.Step(item);
				if (num < item.Objectives.Count && item.Objectives[num].Kind == ObjectiveKind.DestroyNests)
				{
					int result = 0;
					int.TryParse(QuestProgress.Var(item, "nests"), out result);
					QuestProgress.SetVar(item, "nests", (result + 1).ToString());
				}
			}
		}
	}
}
