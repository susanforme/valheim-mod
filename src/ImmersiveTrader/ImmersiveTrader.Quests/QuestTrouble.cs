using System;
using System.Collections.Generic;
using System.Linq;
using HypnoCode;

namespace ImmersiveTrader.Quests;

internal static class QuestTrouble
{
	internal const string Discord = "https://discord.gg/QygN9rEKEw";

	private static readonly HashSet<string> told = new HashSet<string>();

	internal static void NoPlace(QuestDef q)
	{
		if (q != null)
		{
			bool flag = q.Objectives.Any((ObjectiveDef o) => o.Kind == ObjectiveKind.EnterDungeon);
			Tell(q, "place", flag ? Tr.T("No dungeon in your world please report it on discord") : Tr.T("No place for this quest in your world please report it on discord"), "this world has no place for it");
		}
	}

	internal static void NoItem(QuestDef q, string why)
	{
		if (q != null)
		{
			Tell(q, "item", Tr.T("No place for this quest in your world please report it on discord"), why);
		}
	}

	internal static void KeyTaken(string title)
	{
		if (!told.Add("thing." + title))
		{
			return;
		}
		string text = null;
		try
		{
			text = ModReport.WriteCommon();
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Quest thing '" + title + "': the report could not be written: " + ex.Message);
		}
		string[] array = new string[3]
		{
			"ImmersiveTrader: [E] was not passed on to a quest's thing (\"" + title + "\"); the mod did its task itself.",
			(text != null) ? ("A report was written: " + text) : "Type 'hypno report' to write the report file.",
			"Please send that file on the HypnoMODS Discord: https://discord.gg/QygN9rEKEw"
		};
		foreach (string text2 in array)
		{
			ImmersiveTrader.Plugin.Log.LogWarning(text2);
			try
			{
				if (Console.instance != null)
				{
					Console.instance.Print(text2);
				}
			}
			catch (Exception)
			{
			}
		}
	}

	private static void Tell(QuestDef q, string kind, string screen, string why)
	{
		if (!told.Add(q.Id + "." + kind))
		{
			return;
		}
		string text = null;
		try
		{
			text = ModReport.WriteCommon();
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the report could not be written: " + ex.Message);
		}
		string[] array = new string[3]
		{
			"ImmersiveTrader: the quest \"" + q.Title + "\" (" + q.Id + ") cannot go on: " + why + ".",
			(text != null) ? ("A report was written: " + text) : "Type 'hypno report' to write the report file.",
			"Please send that file on the HypnoMODS Discord: https://discord.gg/QygN9rEKEw"
		};
		foreach (string text2 in array)
		{
			ImmersiveTrader.Plugin.Log.LogWarning(text2);
			try
			{
				if (Console.instance != null)
				{
					Console.instance.Print(text2);
				}
			}
			catch (Exception)
			{
			}
		}
		if ((bool)Player.m_localPlayer)
		{
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, screen);
		}
	}
}
