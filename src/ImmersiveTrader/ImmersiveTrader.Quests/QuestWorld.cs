using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestWorld
{
	private static readonly HashSet<string> buildingQuests = new HashSet<string>
	{
		"grimvald_q1_recipe", "midka_q1_supplies", "midka_q2_miki", "midka_q5_ectoplasm", "encek_04_name_on_stone", "mokra_02_juicy_rumor", "mokra_03_who_slept", "mokra_04_beautiful_smell", "mokra_05_gossip_of_the_dead", "encek_01_man_who_came_back",
		"encek_02_stolen_standard", "encek_05_proof_of_worth", "rudy_05_hunted", "troldad_03_clan_remains", "troldad_04_lost_toy", "hrothgar_02_paper_cuts_deeper", "ylva_03_the_words_for_calm", "ragnar_04_the_smell_gets_out", "ragnar_05_book_at_the_bottom", "bjarki_01_old_cultivator",
		"tyrron_04_combat_test", "grelka_01_lost_runes", "grelka_02_sap_collectors", "grelka_04_grandfathers_outpost"
	};

	internal static bool NeedsBuilding(string questId)
	{
		return buildingQuests.Contains(questId);
	}

	internal static void Begin(QuestDef q, Vector3 origin)
	{
		Vector2 vector = new Vector2(origin.x, origin.z);
		switch (q.Id)
		{
		case "hrothgar_04_firewood":
			QuestProgress.SetVar(q, "v2", "1");
			break;
		case "rudy_01_hunters_stock":
			QuestAreaNet.Report("nestsback", origin);
			break;
		case "grelka_01_lost_runes":
		case "midka_q5_ectoplasm":
		case "grimvald_q1_recipe":
		case "midka_q1_supplies":
		case "midka_q2_miki":
		case "grelka_02_sap_collectors":
			QuestFind.RequestBuilding(q, origin);
			break;
		case "grelka_04_grandfathers_outpost":
			QuestFind.RequestBuilding(q, origin);
			break;
		case "grelka_03_marble_caravan":
			QuestFind.RequestExtra(q, origin, "t1");
			QuestFind.RequestExtra(q, origin, "t2");
			QuestFind.RequestExtra(q, origin, "t3");
			break;
		case "grelka_05_lighting_the_dark":
		{
			List<Vector2> list = QuestFind.FindNearestN(new string[3] { "Mistlands_GuardTower1_ruined_new", "Mistlands_GuardTower1_ruined_new2", "Mistlands_GuardTower3_ruined_new" }, Heightmap.Biome.Mistlands, vector, 3, 0f, 8000f);
			if (list.Count < 3)
			{
				Warn("Fewer than three ruined towers were found near Grelka for the signal fires.");
			}
			for (int num3 = 0; num3 < list.Count && num3 < 3; num3++)
			{
				QuestProgress.SetVec(q, "fw" + num3, list[num3]);
			}
			if (list.Count > 0)
			{
				QuestProgress.SetVec(q, "c0", QuestFind.Offset(list[0], q.Objectives[0].Radius));
			}
			break;
		}
		case "encek_04_name_on_stone":
			QuestFind.RequestBuilding(q, origin);
			QuestFind.RequestExtra(q, origin, "boss");
			break;
		case "mokra_02_juicy_rumor":
		case "tyrron_04_combat_test":
		case "mokra_03_who_slept":
		case "bjarki_01_old_cultivator":
		case "encek_02_stolen_standard":
		case "mokra_04_beautiful_smell":
		case "mokra_05_gossip_of_the_dead":
		case "encek_01_man_who_came_back":
		case "ylva_03_the_words_for_calm":
		case "encek_05_proof_of_worth":
		case "troldad_03_clan_remains":
		case "ragnar_04_the_smell_gets_out":
		case "ragnar_05_book_at_the_bottom":
		case "rudy_05_hunted":
		case "hrothgar_02_paper_cuts_deeper":
			QuestFind.RequestBuilding(q, origin);
			break;
		case "troldad_04_lost_toy":
			QuestFind.RequestBuilding(q, origin);
			QuestProgress.SetVar(q, "v2", "1");
			QuestFind.RequestTrail(q, origin);
			break;
		case "midka_q3_rudy":
			if (!RudyCamp(q))
			{
				Plugin.Instance.LoggerGarden("Quest " + q.Id + ": Rudy Warg's camp is not known yet, the server is asked for it.");
			}
			break;
		case "grimvald_q2_barrels":
		{
			List<Vector2> list2 = DeepBarrels(QuestFind.FromGiver("grimvald", vector));
			if (list2.Count < 3)
			{
				QuestTrouble.NoPlace(q);
				break;
			}
			for (int num4 = 0; num4 < 3; num4++)
			{
				QuestProgress.SetVec(q, "bt" + num4, list2[num4]);
				QuestProgress.SetVec(q, "bc" + num4, QuestFind.Offset(list2[num4], q.Objectives[1].Radius));
			}
			QuestProgress.SetVec(q, "c0", QuestProgress.Vec(q, "bc0").Value);
			break;
		}
		case "bjarki_03_kelp_barrels":
		{
			Vector2 vector5 = vector;
			float num = 300f;
			float num2 = 3000f;
			bool flag = true;
			List<Vector3> held = WaterSpots.Occupied(Player.m_localPlayer, q.Id);
			for (int i = 0; i < 3; i++)
			{
				Vector2? vector6 = QuestFind.FindWater(vector5, (i == 0) ? num : 200f, (i == 0) ? num2 : 300f, 80f, 400f, null, (Vector2 p) => !WaterSpots.Near(held, new Vector3(p.x, 0f, p.y), 600f));
				if (!vector6.HasValue)
				{
					flag = false;
					break;
				}
				QuestProgress.SetVec(q, "bt" + i, vector6.Value);
				QuestProgress.SetVec(q, "bc" + i, QuestFind.Offset(vector6.Value, q.Objectives[1].Radius));
				vector5 = vector6.Value;
			}
			if (flag)
			{
				QuestProgress.SetVec(q, "c0", QuestProgress.Vec(q, "bc0").Value);
			}
			else
			{
				Warn("No open water found for the barrels.");
			}
			break;
		}
		case "grimvald_q3_shoal":
		{
			Vector2? vector7 = ShoalSpot(vector);
			if (!vector7.HasValue)
			{
				QuestTrouble.NoPlace(q);
				break;
			}
			QuestProgress.SetVec(q, "t", vector7.Value);
			Vector2 v = QuestFind.Offset(vector7.Value, q.Objectives[0].Radius);
			QuestProgress.SetVec(q, "c0", v);
			QuestProgress.SetVec(q, "c1", v);
			break;
		}
		case "grimvald_q4_brinewyrm":
		{
			QuestDef questDef = QuestCatalog.Get("grimvald_q3_shoal");
			Vector2? vector2 = ((questDef == null) ? ((Vector2?)null) : QuestProgress.Vec(questDef, "t"));
			Vector2? vector3 = ((questDef == null) ? ((Vector2?)null) : QuestProgress.Vec(questDef, "c0"));
			if (!vector2.HasValue || !vector3.HasValue)
			{
				Vector2? vector4 = ShoalSpot(vector);
				if (!vector4.HasValue)
				{
					QuestTrouble.NoPlace(q);
					break;
				}
				vector2 = vector4.Value;
				vector3 = QuestFind.Offset(vector4.Value, q.Objectives[0].Radius);
			}
			QuestProgress.SetVec(q, "t", vector2.Value);
			QuestProgress.SetVec(q, "c0", vector3.Value);
			break;
		}
		default:
			QuestSites.Begin(q, origin);
			break;
		}
	}

	internal static List<Vector2> DeepBarrels(Vector2 origin)
	{
		Vector2 vector = origin;
		System.Random lot = QuestFind.LotOf("grimvald_q2_barrels");
		List<Vector2> list = new List<Vector2>();
		for (int i = 0; i < 3; i++)
		{
			Vector2? vector2 = ((i != 0) ? QuestFind.FindWater(vector, 200f, 300f, 40f, 600f, lot) : (QuestFind.FindWater(vector, 300f, 1200f, 40f, 600f, lot) ?? QuestFind.FindWater(vector, 300f, 3000f, 40f, 600f, lot)));
			if (!vector2.HasValue)
			{
				break;
			}
			list.Add(vector2.Value);
			vector = vector2.Value;
		}
		return list;
	}

	internal static Vector2? ShoalSpot(Vector2 origin)
	{
		return QuestFind.FindWater(QuestFind.FromGiver("grimvald", origin), 300f, 5000f, 150f, 500f, QuestFind.LotOf("grimvald_q3_shoal"));
	}

	private static void Warn(string text)
	{
		Plugin.Instance.LoggerGarden("Quest: " + text);
		if ((bool)Player.m_localPlayer)
		{
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, text);
		}
	}

	internal static bool RudyCamp(QuestDef q)
	{
		if (!ItBridge.TryTraderPosition("rudy_warg", out var position))
		{
			ItBridge.AskForCamps();
			return false;
		}
		Vector2 v = new Vector2(position.x, position.z);
		QuestProgress.SetVec(q, "t", v);
		QuestProgress.SetVec(q, "c0", v);
		QuestProgress.SetVec(q, "c1", v);
		return true;
	}
}
