using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestTally
{
	private static HashSet<string> kills;

	private static HashSet<string> parries;

	private static readonly Dictionary<string, float> emptySince = new Dictionary<string, float>();

	private static float nextLook;

	private static string Key(int step, int t)
	{
		return "tl" + step + "." + t;
	}

	private static int Int(QuestDef q, string key)
	{
		if (!int.TryParse(QuestProgress.Var(q, key), out var result))
		{
			return 0;
		}
		return result;
	}

	private static void Known()
	{
		if (kills != null)
		{
			return;
		}
		kills = new HashSet<string>();
		parries = new HashSet<string>();
		foreach (QuestDef item in QuestCatalog.All)
		{
			foreach (ObjectiveDef objective in item.Objectives)
			{
				if (objective.Kind != ObjectiveKind.KillTally)
				{
					continue;
				}
				foreach (TallyDef tally in objective.Tallies)
				{
					(tally.Parry ? parries : kills).Add(tally.Creature);
				}
			}
		}
	}

	internal static bool WantsKill(string prefab)
	{
		Known();
		return kills.Contains(prefab);
	}

	internal static bool WantsParry(string prefab)
	{
		Known();
		return parries.Contains(prefab);
	}

	internal static string SkillOf(HitData hit)
	{
		if (hit == null)
		{
			return "None";
		}
		Character attacker = hit.GetAttacker();
		if ((bool)attacker && !(attacker is Player) && attacker.IsTamed())
		{
			string prefabName = Utils.GetPrefabName(attacker.gameObject);
			if (prefabName.IndexOf("Friendly", StringComparison.OrdinalIgnoreCase) >= 0 || prefabName.IndexOf("Summon", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return "BloodMagic";
			}
		}
		return hit.m_skill.ToString();
	}

	private static List<(QuestDef q, int step, ObjectiveDef o)> Current()
	{
		List<(QuestDef, int, ObjectiveDef)> list = new List<(QuestDef, int, ObjectiveDef)>();
		foreach (QuestDef item in QuestCatalog.All)
		{
			if (QuestProgress.GetState(item) == QuestState.Active)
			{
				int num = QuestProgress.Step(item);
				if (num < item.Objectives.Count && item.Objectives[num].Kind == ObjectiveKind.KillTally)
				{
					list.Add((item, num, item.Objectives[num]));
				}
			}
		}
		return list;
	}

	private static bool InQuestDungeon(QuestDef q, Vector3 at)
	{
		Vector2? vector = QuestProgress.Vec(q, "t");
		if (vector.HasValue && at.y > 3000f)
		{
			return QuestObjectives.SameZone(at, new Vector3(vector.Value.x, 0f, vector.Value.y));
		}
		return false;
	}

	internal static void Kill(string prefab, string skill, Vector3 at)
	{
		foreach (var (questDef, step, objectiveDef) in Current())
		{
			if (!objectiveDef.Tallies.Any((TallyDef t) => !t.Parry && t.Creature == prefab) || (objectiveDef.InDungeon && !InQuestDungeon(questDef, at)))
			{
				continue;
			}
			if (objectiveDef.NoSkills != null && Enumerable.Contains(objectiveDef.NoSkills, skill))
			{
				Player.m_localPlayer?.Message(MessageHud.MessageType.Center, Tr.T("That kill does not count: no bow and no magic."));
				Plugin.Instance.LoggerGarden("Quest " + questDef.Id + ": " + prefab + " killed with " + skill + ", not counted.");
				continue;
			}
			for (int num = 0; num < objectiveDef.Tallies.Count; num++)
			{
				TallyDef tallyDef = objectiveDef.Tallies[num];
				if (!tallyDef.Parry && !(tallyDef.Creature != prefab))
				{
					int num2 = Int(questDef, Key(step, num));
					if (num2 < tallyDef.Count)
					{
						QuestProgress.SetVar(questDef, Key(step, num), (num2 + 1).ToString());
						Plugin.Instance.LoggerGarden("Quest " + questDef.Id + ": " + prefab + " killed with " + skill + " (" + (num2 + 1) + "/" + tallyDef.Count + ").");
					}
				}
			}
		}
	}

	internal static void Parry(string prefab)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer)
		{
			return;
		}
		foreach (var (questDef, step, objectiveDef) in Current())
		{
			if (objectiveDef.InDungeon && !QuestObjectives.InTargetDungeon(localPlayer, questDef))
			{
				continue;
			}
			for (int i = 0; i < objectiveDef.Tallies.Count; i++)
			{
				TallyDef tallyDef = objectiveDef.Tallies[i];
				if (tallyDef.Parry && !(tallyDef.Creature != prefab))
				{
					int num = Int(questDef, Key(step, i));
					if (num < tallyDef.Count)
					{
						QuestProgress.SetVar(questDef, Key(step, i), (num + 1).ToString());
						localPlayer.Message(MessageHud.MessageType.TopLeft, Tr.F("Perfect block {0}/{1}", num + 1, tallyDef.Count));
						Plugin.Instance.LoggerGarden("Quest " + questDef.Id + ": perfect block against " + prefab + " (" + (num + 1) + "/" + tallyDef.Count + ").");
					}
				}
			}
		}
	}

	internal static IEnumerable<(string text, bool full)> Lines(QuestDef q, int i)
	{
		ObjectiveDef o = q.Objectives[i];
		for (int t = 0; t < o.Tallies.Count; t++)
		{
			int num = Mathf.Min(Int(q, Key(i, t)), o.Tallies[t].Count);
			yield return (text: o.Tallies[t].Label + " " + num + "/" + o.Tallies[t].Count, full: num >= o.Tallies[t].Count);
		}
	}

	internal static void Clear(QuestDef q, int step)
	{
		if (step >= 0 && step < q.Objectives.Count)
		{
			ObjectiveDef objectiveDef = q.Objectives[step];
			for (int i = 0; i < objectiveDef.Tallies.Count; i++)
			{
				QuestProgress.SetVar(q, Key(step, i), null);
			}
		}
	}

	internal static void Tick(Player player, QuestDef q, int step, ObjectiveDef o)
	{
		bool flag = true;
		for (int i = 0; i < o.Tallies.Count; i++)
		{
			if (Int(q, Key(step, i)) < o.Tallies[i].Count)
			{
				flag = false;
			}
		}
		if (flag)
		{
			QuestProgress.Advance(q);
		}
		else if (o.TopUp && o.InDungeon)
		{
			TopUp(player, q, step, o);
		}
	}

	private static void TopUp(Player player, QuestDef q, int step, ObjectiveDef o)
	{
		if (Time.time < nextLook)
		{
			return;
		}
		nextLook = Time.time + 2f;
		if (!QuestObjectives.InTargetDungeon(player, q) || !QuestDungeon.Settled(player))
		{
			emptySince.Clear();
			return;
		}
		Vector3 pos = player.transform.position;
		for (int i = 0; i < o.Tallies.Count; i++)
		{
			TallyDef tally = o.Tallies[i];
			if (tally.Parry)
			{
				continue;
			}
			int num = tally.Count - Int(q, Key(step, i));
			if (num <= 0)
			{
				continue;
			}
			string key = q.Id + "|" + tally.Creature;
			float value;
			if (Character.GetAllCharacters().Any((Character c) => (bool)c && !c.IsDead() && !c.IsTamed() && Utils.GetPrefabName(c.gameObject) == tally.Creature && InQuestDungeon(q, c.transform.position) && (c.transform.position - pos).sqrMagnitude < 22500f))
			{
				emptySince.Remove(key);
			}
			else if (!emptySince.TryGetValue(key, out value))
			{
				emptySince[key] = Time.time;
			}
			else
			{
				if (Time.time - value < 15f)
				{
					continue;
				}
				emptySince[key] = Time.time;
				GameObject gameObject = (ZNetScene.instance ? ZNetScene.instance.GetPrefab(tally.Creature) : null);
				if (!gameObject)
				{
					continue;
				}
				List<Vector3> list = QuestDungeon.RoomSpots(player);
				if (list.Count == 0)
				{
					list = QuestDungeon.LevelSpots(player, 4);
				}
				if (list.Count == 0 || !QuestObjectives.AllowRespawn(q, "tally." + tally.Creature, 6))
				{
					continue;
				}
				int num2 = Mathf.Min(num, 4);
				int num3 = Mathf.Min(list.Count, 3);
				for (int num4 = 0; num4 < num2; num4++)
				{
					Vector3 position = list[num4 % num3] + new Vector3(UnityEngine.Random.Range(-1f, 1f), 0.3f, UnityEngine.Random.Range(-1f, 1f));
					ZDO zDO = UnityEngine.Object.Instantiate(gameObject, position, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f)).GetComponent<ZNetView>()?.GetZDO();
					int num5 = Int(q, "tu.n");
					if (zDO != null)
					{
						QuestProgress.SetVar(q, "tu" + num5, zDO.m_uid.UserID + ";" + zDO.m_uid.ID);
						QuestProgress.SetVar(q, "tu.n", (num5 + 1).ToString());
					}
				}
				player.Message(MessageHud.MessageType.Center, Tr.T("Something stirs deeper in the mine."));
				Plugin.Instance.LoggerGarden("Quest " + q.Id + ": no " + tally.Creature + " left alive in the dungeon for 15 s, " + num2 + " more in the farthest rooms (" + num + " still wanted).");
			}
		}
	}
}
