using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestCommand
{
	private static readonly List<GameObject> shownScenery = new List<GameObject>();

	internal const string Help = "it quest list | status | open <trader> | step | complete <quest> | reset [quest] | caravan   (Grelka Q3 back to the search for the caravan, the towers kept) | scenery <all|look|clear> | dumpui | dumpprefabs [filter]   (e.g. it quest reset midka_q2)";

	private static QuestDef Find(string key, Terminal context)
	{
		List<QuestDef> all = QuestCatalog.All;
		QuestDef questDef = all.FirstOrDefault((QuestDef q) => q.Id == key);
		if (questDef != null)
		{
			return questDef;
		}
		List<QuestDef> list = all.Where((QuestDef q) => q.Id.StartsWith(key, StringComparison.OrdinalIgnoreCase)).ToList();
		if (list.Count == 1)
		{
			return list[0];
		}
		context.AddString((list.Count == 0) ? ("No quest matches '" + key + "'.") : ("'" + key + "' is ambiguous: " + string.Join(", ", list.Select((QuestDef q) => q.Id))));
		return null;
	}

	internal static void Goto(string key, Terminal context)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer)
		{
			context.AddString("Enter a world first.");
			return;
		}
		if (key.Length == 0)
		{
			context.AddString("Usage: it goto quest <quest>   (ids: it check quest)");
			return;
		}
		QuestDef questDef = Find(key, context);
		if (questDef != null)
		{
			Vector2? vector = QuestProgress.Vec(questDef, "t");
			if (!vector.HasValue)
			{
				context.AddString("This quest has no target yet (accept it and wait for the location search).");
				return;
			}
			float a = ((WorldGenerator.instance != null) ? (WorldGenerator.instance.GetHeight(vector.Value.x, vector.Value.y) + 2f) : 60f);
			localPlayer.TeleportTo(new Vector3(vector.Value.x, Mathf.Max(a, 31f), vector.Value.y), localPlayer.transform.rotation, distantTeleport: true);
			context.AddString("Teleporting to the target of " + questDef.Id + " (" + vector.Value.x.ToString("F0") + ", " + vector.Value.y.ToString("F0") + ").");
		}
	}

	internal static void Run(string[] args, Terminal context)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer)
		{
			context.AddString("Enter a world first.");
			return;
		}
		switch ((args.Length != 0) ? args[0] : "list")
		{
		case "scenery":
		{
			foreach (GameObject item in shownScenery)
			{
				if ((bool)item)
				{
					UnityEngine.Object.Destroy(item);
				}
			}
			shownScenery.Clear();
			string text4 = ((args.Length > 1) ? string.Join(" ", args.Skip(1)) : "all");
			if (text4 == "clear")
			{
				break;
			}
			string[] array = ((!(text4 == "all")) ? new string[1] { text4 } : new string[24]
			{
				"paws", "pawsglow", "dug", "satchel", "sign", "hide", "toy", "camp", "home", "figurine",
				"stag", "deer", "bait spot", "carcass", "tombstone", "banner", "tablet", "stash", "note", "refuse",
				"diarystone", "tarbook", "stove", "tyrronbanner"
			});
			for (int num3 = 0; num3 < array.Length; num3++)
			{
				Vector3 vector2 = localPlayer.transform.position + localPlayer.transform.forward * (6f + (float)(num3 / 5) * 7f) + localPlayer.transform.right * ((float)(num3 % 5 - 2) * 7f);
				if (array.Length == 1)
				{
					vector2 = localPlayer.transform.position + localPlayer.transform.forward * 5f;
				}
				vector2.y = ((ZoneSystem.instance != null) ? ZoneSystem.instance.GetGroundHeight(vector2) : vector2.y);
				shownScenery.Add(QuestVisuals.Build(array[num3], vector2));
			}
			context.AddString("Showing " + array.Length + " scenery look(s); 'it quest scenery clear' removes them.");
			break;
		}
		case "dumpui":
			QuestSkin.Dump(context);
			break;
		case "list":
		{
			foreach (QuestDef item2 in QuestCatalog.All)
			{
				context.AddString(item2.Id + " [" + item2.TraderId + "] " + QuestProgress.GetState(item2).ToString() + ((QuestProgress.GetState(item2) == QuestState.Active) ? (" step " + QuestProgress.Step(item2)) : ""));
			}
			break;
		}
		case "open":
		{
			string obj = ((args.Length > 1) ? args[1] : "midka");
			QuestWindow.Open(obj, obj, null);
			break;
		}
		case "step":
		{
			QuestDef questDef = QuestProgress.Tracked();
			if (questDef == null)
			{
				context.AddString("No tracked quest.");
			}
			else
			{
				QuestProgress.Advance(questDef);
			}
			break;
		}
		case "complete":
		{
			QuestDef questDef3 = ((args.Length > 1) ? Find(args[1], context) : null);
			if (questDef3 == null)
			{
				if (args.Length < 2)
				{
					context.AddString("it quest complete <quest>");
				}
			}
			else
			{
				QuestProgress.Complete(questDef3);
			}
			break;
		}
		case "caravan":
			context.AddString(QuestSites.BackToCaravan());
			break;
		case "reset":
		{
			if (args.Length > 1)
			{
				QuestDef questDef2 = Find(args[1], context);
				if (questDef2 != null)
				{
					int num = QuestObjectives.DespawnAll(questDef2);
					QuestProgress.Reset(questDef2);
					context.AddString("Reset " + questDef2.Id + " (" + num + " quest object(s) removed). Talk to the trader to take it again.");
				}
				break;
			}
			int num2 = 0;
			foreach (QuestDef item3 in QuestCatalog.All)
			{
				num2 += QuestObjectives.DespawnAll(item3);
			}
			QuestProgress.ResetAll();
			context.AddString("All quest progress reset (" + num2 + " quest object(s) removed).");
			break;
		}
		case "status":
		{
			Vector3 position = localPlayer.transform.position;
			int num4 = 0;
			foreach (QuestDef item4 in QuestCatalog.All)
			{
				if (QuestProgress.GetState(item4) != QuestState.Active)
				{
					continue;
				}
				num4++;
				int num5 = QuestProgress.Step(item4);
				Vector2? vector3 = QuestProgress.Vec(item4, "t");
				string text5 = Tr.F("{0}: step {1}/{2} \"{3}\"{4}, player {5}{6}", item4.Id, num5, item4.Objectives.Count, (num5 < item4.Objectives.Count) ? item4.Objectives[num5].Text : "-", vector3.HasValue ? (", target " + vector3.Value.x.ToString("F0") + " " + vector3.Value.y.ToString("F0") + " (" + QuestObjectives.Flat(new Vector3(vector3.Value.x, 0f, vector3.Value.y), position).ToString("F0") + " m away)") : ", no target yet", position.ToString("F0"), localPlayer.InInterior() ? " (inside)" : "");
				context.AddString(text5);
				Plugin.Instance.LoggerGarden("Quest status: " + text5);
				foreach (string item5 in QuestProgress.VarNames(item4))
				{
					Vector3? vector4 = QuestObjectives.PositionOf(item4, item5);
					if (vector4.HasValue)
					{
						string text6 = Tr.F("   {0} at {1}{2}, {3} m from you", item5, vector4.Value.ToString("F0"), vector3.HasValue ? (", " + QuestObjectives.Flat(vector4.Value, new Vector3(vector3.Value.x, 0f, vector3.Value.y)).ToString("F0") + " m from the target") : "", (vector4.Value - position).magnitude.ToString("F0"));
						context.AddString(text6);
						Plugin.Instance.LoggerGarden("Quest status: " + text6);
					}
				}
			}
			if (num4 == 0)
			{
				context.AddString("No quest is running.");
			}
			break;
		}
		case "dumpprefabs":
		{
			ZNetScene instance = ZNetScene.instance;
			if (instance == null)
			{
				context.AddString("No world loaded.");
				break;
			}
			string text = ((args.Length > 1) ? args[1] : null);
			List<string> list = new List<string>();
			foreach (GameObject item6 in instance.m_prefabs.OrderBy((GameObject x) => x.name))
			{
				if (text == null || item6.name.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0)
				{
					MeshRenderer[] componentsInChildren = item6.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
					MeshFilter[] componentsInChildren2 = item6.GetComponentsInChildren<MeshFilter>(includeInactive: true);
					string text2 = string.Join(",", from c in item6.GetComponents<Component>()
						where c != null
						select c.GetType().Name into n
						where n != "Transform" && n != "ZNetView"
						select n);
					Vector3 vector = ((componentsInChildren.Length != 0) ? componentsInChildren.Select((MeshRenderer r) => r.bounds).Aggregate((Bounds a, Bounds c) =>
					{
						a.Encapsulate(c);
						return a;
					}).size : Vector3.zero);
					list.Add(item6.name + " | " + text2 + " | meshes=" + componentsInChildren2.Length + " | size=" + vector.x.ToString("F1") + "x" + vector.y.ToString("F1") + "x" + vector.z.ToString("F1") + " | " + string.Join(";", componentsInChildren2.Select((MeshFilter m) => (!m.sharedMesh) ? "" : m.sharedMesh.name).Distinct().Take(6)));
				}
			}
			IEnumerable<string> second = ZoneSystem.instance?.m_locations?.Select((ZoneSystem.ZoneLocation l) => Tr.F("LOCATION {0} | {1}", l.m_prefabName, l.m_biome)) ?? new string[0];
			string text3 = Path.Combine(Paths.BepInExRootPath, "it_prefabs.txt");
			File.WriteAllLines(text3, list.Concat(second));
			context.AddString("Wrote " + list.Count + " prefabs and locations to " + text3);
			break;
		}
		default:
			context.AddString("it quest list | status | open <trader> | step | complete <quest> | reset [quest] | caravan   (Grelka Q3 back to the search for the caravan, the towers kept) | scenery <all|look|clear> | dumpui | dumpprefabs [filter]   (e.g. it quest reset midka_q2)");
			break;
		}
	}
}
