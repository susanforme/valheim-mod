using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestKillCount
{
	internal static void Count(string prefab, Vector3 at)
	{
		foreach (QuestDef item in QuestCatalog.All)
		{
			if (QuestProgress.GetState(item) != QuestState.Active)
			{
				continue;
			}
			int num = QuestProgress.Step(item);
			if (num >= item.Objectives.Count)
			{
				continue;
			}
			ObjectiveDef objectiveDef = item.Objectives[num];
			if (objectiveDef.Kind == ObjectiveKind.KillGroup && objectiveDef.AnyKills.Contains(prefab))
			{
				Vector2? vector = QuestProgress.Vec(item, objectiveDef.SiteKey);
				if (vector.HasValue && !(Vector2.Distance(vector.Value, new Vector2(at.x, at.z)) > 80f))
				{
					int num2 = Int(item, "kills" + num);
					QuestProgress.SetVar(item, "kills" + num, (num2 + 1).ToString());
					Plugin.Instance.LoggerGarden("Quest " + item.Id + ": " + prefab + " killed at the site (" + (num2 + 1) + ").");
				}
			}
			else if (objectiveDef.Kind == ObjectiveKind.KillCount && !(objectiveDef.Creature != prefab) && (string.IsNullOrEmpty(objectiveDef.Biome) || WorldGenerator.instance == null || !(WorldGenerator.instance.GetBiome(at).ToString() != objectiveDef.Biome)))
			{
				int num3 = Int(item, "kills" + num);
				if (num3 < objectiveDef.Count)
				{
					QuestProgress.SetVar(item, "kills" + num, (num3 + 1).ToString());
					Plugin.Instance.LoggerGarden("Quest " + item.Id + ": " + prefab + " killed (" + (num3 + 1) + "/" + objectiveDef.Count + ").");
				}
			}
		}
	}

	private static int Int(QuestDef q, string key)
	{
		if (!int.TryParse(QuestProgress.Var(q, key), out var result))
		{
			return 0;
		}
		return result;
	}
}
