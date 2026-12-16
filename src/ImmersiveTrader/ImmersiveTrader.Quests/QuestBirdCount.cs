using System.Linq;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestBirdCount
{
	internal static void Count(Vector3 where)
	{
		string biome = WorldGenerator.instance.GetBiome(where).ToString();
		foreach (QuestDef item in QuestCatalog.All)
		{
			if (QuestProgress.GetState(item) != QuestState.Active)
			{
				continue;
			}
			int num = QuestProgress.Step(item);
			if (num < item.Objectives.Count && item.Objectives[num].Kind == ObjectiveKind.BirdKill)
			{
				ObjectiveDef objectiveDef = item.Objectives.Skip(num).FirstOrDefault((ObjectiveDef x) => x.Kind == ObjectiveKind.BirdKill && x.Biome == biome);
				if (objectiveDef != null)
				{
					int result = 0;
					int.TryParse(QuestProgress.Var(item, "birds." + biome), out result);
					QuestProgress.SetVar(item, "birds." + biome, (result + 1).ToString());
					Plugin.Instance.LoggerGarden("Quest " + item.Id + ": bird killed in " + biome + " (" + (result + 1) + "/" + objectiveDef.Count + ").");
				}
			}
		}
	}
}
