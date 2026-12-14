using System;
using HarmonyLib;
using UnityEngine;

namespace BalrondExtraSkills;

internal static class BalrondSkillLevelupMessagePatch
{
	[HarmonyPatch(typeof(Player), "Message", new Type[]
	{
		typeof(MessageHud.MessageType),
		typeof(string),
		typeof(int),
		typeof(Sprite),
		typeof(bool)
	})]
	private static class Player_Message_SkillupTokenFix
	{
		[HarmonyPrefix]
		private static void Prefix(ref string msg)
		{
			if (string.IsNullOrEmpty(msg) || !msg.StartsWith("$msg_skillup"))
			{
				return;
			}
			int num = msg.IndexOf("$skill_");
			if (num < 0)
			{
				return;
			}
			int i = num + 7;
			int num2 = i;
			for (; i < msg.Length; i++)
			{
				char c = msg[i];
				if (c < '0' || c > '9')
				{
					break;
				}
			}
			if (i == num2 || !int.TryParse(msg.Substring(num2, i - num2), out var result))
			{
				return;
			}
			Skills.SkillType key = (Skills.SkillType)result;
			if (BalrondSkillSystem.Registered.TryGetValue(key, out var value) && value != null)
			{
				string text = value.LocalizedName;
				if (string.IsNullOrEmpty(text))
				{
					text = value.SkillNameEnglish;
				}
				msg = msg.Substring(0, num) + text + msg.Substring(i);
			}
		}
	}
}
