using System.Collections.Generic;
using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Humanoid), "UseItem")]
internal static class QuestLetterRead
{
	private static bool Prefix(Humanoid __instance, ItemDrop.ItemData item)
	{
		if (item == null || item.m_dropPrefab == null || !QuestItems.Readable.TryGetValue(item.m_dropPrefab.name, out KeyValuePair<string, string> value))
		{
			return true;
		}
		if (__instance == Player.m_localPlayer && TextViewer.instance != null)
		{
			if (InventoryGui.instance != null && InventoryGui.IsVisible())
			{
				InventoryGui.instance.Hide();
			}
			if (item.m_dropPrefab.name == "IT_RagnarLetter" && ItBridge.TryTraderPosition("ragnar_turnipson", out var position) && QuestObjectives.Flat(position, Player.m_localPlayer.transform.position) < 200f)
			{
				TextViewer.instance.ShowText(TextViewer.Style.Rune, Tr.T("Ragnar Turnipson"), Tr.T("HEY! HEY! HEY! Put that DOWN!\n\nThat is CONFIDENTIAL! You do not open that where I can hear you breathe!\n\nTwo hundred paces! At least! Go on! Shoo! I will know if you cheat, I have a telescope!"), autoHide: false);
				return false;
			}
			if (!QuestReader.Show(value.Key, value.Value, QuestHideout.Picture(item.m_dropPrefab.name)))
			{
				TextViewer.instance.ShowText(TextViewer.Style.Rune, value.Key, value.Value, autoHide: false);
			}
			if (item.m_dropPrefab.name == "IT_CultistRoutes")
			{
				QuestDef questDef = QuestCatalog.Get("hrothgar_05_a_thief_dresses_warm");
				if (questDef != null && QuestProgress.GetState(questDef) == QuestState.Active)
				{
					QuestProgress.SetVar(questDef, "read", "1");
				}
			}
			if (item.m_dropPrefab.name == "IT_CultistMap")
			{
				QuestDef questDef2 = QuestCatalog.Get("hrothgar_04_firewood");
				if (questDef2 != null && QuestProgress.GetState(questDef2) == QuestState.Active)
				{
					QuestProgress.SetVar(questDef2, "read", "1");
				}
			}
			if (item.m_dropPrefab.name == "IT_MikiLetter")
			{
				QuestDef questDef3 = QuestCatalog.Get("midka_q2_miki");
				if (questDef3 != null && QuestProgress.GetState(questDef3) == QuestState.Active)
				{
					QuestProgress.SetVar(questDef3, "read", "1");
				}
			}
			if (item.m_dropPrefab.name == "IT_RagnarLetter")
			{
				QuestDef questDef4 = QuestCatalog.Get("ragnar_06_letter_for_grelka");
				if (questDef4 != null && QuestProgress.GetState(questDef4) == QuestState.Active)
				{
					QuestProgress.SetVar(questDef4, "read", "1");
				}
			}
		}
		return false;
	}
}
