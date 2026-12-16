using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestBossTrophies
{
	private const string Key = "it_quest_bonemass";

	private const string Quest = "encek_05_proof_of_worth";

	private const string Boss = "Bonemass";

	private const string Trophy = "TrophyBonemass";

	private const float Reach = 100f;

	internal static void Mark(Player player)
	{
		ZNetView zNetView = (player ? player.GetComponent<ZNetView>() : null);
		if ((bool)zNetView && zNetView.IsValid() && zNetView.IsOwner())
		{
			QuestDef questDef = QuestCatalog.Get("encek_05_proof_of_worth");
			bool flag = questDef != null && QuestProgress.GetState(questDef) == QuestState.Active;
			if (zNetView.GetZDO().GetBool("it_quest_bonemass") != flag)
			{
				zNetView.GetZDO().Set("it_quest_bonemass", flag);
			}
		}
	}

	internal static void Drop(Character boss, string prefab, string damagers)
	{
		if (prefab != "Bonemass" || ObjectDB.instance == null)
		{
			return;
		}
		HashSet<string> hashSet = new HashSet<string>((damagers ?? "").Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries));
		int num = 0;
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			ZNetView zNetView = (allPlayer ? allPlayer.GetComponent<ZNetView>() : null);
			if ((bool)zNetView && zNetView.IsValid() && zNetView.GetZDO().GetBool("it_quest_bonemass") && hashSet.Contains(allPlayer.GetPlayerID().ToString()) && Vector3.Distance(allPlayer.transform.position, boss.transform.position) <= 100f)
			{
				num++;
			}
		}
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab("TrophyBonemass");
		if (num >= 2 && (bool)itemPrefab)
		{
			CharacterDrop.DropItems(new List<KeyValuePair<GameObject, int>>
			{
				new KeyValuePair<GameObject, int>(itemPrefab, num - 1)
			}, boss.GetCenterPoint(), 0.5f, cheated: false);
			Plugin.Instance.LoggerGarden("Quest boss trophies: " + num + " players on the quest hit " + prefab + ", " + (num - 1) + " more dropped.");
		}
	}
}
