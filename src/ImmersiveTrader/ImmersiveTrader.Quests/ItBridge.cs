using System;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class ItBridge
{
	private static float nextAsk;

	internal static void Connect()
	{
		TraderQuestApi.QuestPanelRequested += OnRequested;
	}

	internal static void AskForCamps()
	{
		if (Time.unscaledTime < nextAsk)
		{
			return;
		}
		nextAsk = Time.unscaledTime + 8f;
		try
		{
			MultiplayerNetwork.RequestTraderLocations();
		}
		catch (Exception)
		{
		}
	}

	internal static bool TryTraderPosition(string id, out Vector3 position)
	{
		position = default;
		return Lookup(id, out position);
	}

	private static bool Lookup(string id, out Vector3 position)
	{
		return TraderQuestApi.TryGetTraderPosition(id, out position);
	}

	private static void ShowDialogue(string who, string text)
	{
		who = Tr.T(who);
		text = Tr.T(text);
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return;
		}
		if (string.IsNullOrEmpty(text))
		{
			localPlayer.Message(MessageHud.MessageType.Center, text ?? "");
			return;
		}
		if (InventoryGui.instance != null && InventoryGui.IsVisible())
		{
			InventoryGui.instance.Hide();
		}
		if (!QuestReader.Show(who, text))
		{
			if (TextViewer.instance == null)
			{
				localPlayer.Message(MessageHud.MessageType.Center, text);
			}
			else
			{
				TextViewer.instance.ShowText(TextViewer.Style.Rune, who, text, autoHide: false);
			}
		}
	}

	internal static void FinishWithoutTalk(string traderId, string traderName)
	{
		QuestObjectives.HandOverParts(traderId, out string dialogue);
		if (dialogue != null)
		{
			ShowDialogue(traderName, dialogue);
			return;
		}
		if (QuestObjectives.TryDeliver(traderId, out string dialogue2) != null)
		{
			ShowDialogue(traderName, dialogue2);
			return;
		}
		foreach (QuestDef item in QuestCatalog.All)
		{
			if (!(item.TraderId != traderId) && QuestObjectives.TurnIn(item))
			{
				string text = QuestProgress.Var(item, "outcome");
				ShowDialogue(traderName, (text != null && item.CompleteVariants.TryGetValue(text, out string value)) ? value : item.CompleteText);
				break;
			}
		}
	}

	private static void OnRequested(TraderQuestContext c)
	{
		int refusals = QuestProgress.Refusals;
		QuestProgress.PayOwed(c.Trader.Id);
		bool flag = QuestObjectives.HandOverParts(c.Trader.Id, out string dialogue);
		if (dialogue != null)
		{
			ShowDialogue(c.Trader.Name, dialogue);
		}
		else
		{
			if (flag && !QuestProgress.TraderOpen(c.Trader.Id))
			{
				return;
			}
			if (QuestObjectives.TryDeliver(c.Trader.Id, out string dialogue2) == null)
			{
				QuestWindow.Open(c.Trader.Id, c.Trader.Name, c.Transform);
				if (QuestProgress.Refusals != refusals)
				{
					QuestWindow.ShowNoRoom();
				}
				{
					foreach (QuestDef item in QuestCatalog.All)
					{
						if (item.TraderId == c.Trader.Id && item.LostSaid && !string.IsNullOrEmpty(item.LostText) && QuestObjectives.CarriedMissing(item))
						{
							QuestReader.Show(c.Trader.Name, item.LostText);
							break;
						}
					}
					return;
				}
			}
			ShowDialogue(c.Trader.Name, dialogue2);
		}
	}
}
