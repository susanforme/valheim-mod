using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Managers;

namespace AllInOne.SkillFeatures;

internal static class UnlockMessages
{
	[HarmonyPatch(typeof(Skills), "RaiseSkill")]
	public static class AnnounceUnlocks
	{
		private static void Prefix(Skills __instance, Skills.SkillType skillType, out (float level, float factor)? __state)
		{
			__state = null;
			if (PerkConfig.EnableUnlockMessages.Value && PerkConfig.ShowUnlockMessages.Value && !(__instance.m_player == null) && !(__instance.m_player != Player.m_localPlayer) && SkillPerks.BySkill.ContainsKey(skillType))
			{
				__state = Read(__instance.m_player, skillType);
			}
		}

		private static void Postfix(Skills __instance, Skills.SkillType skillType, (float level, float factor)? __state)
		{
			if (!__state.HasValue || __instance.m_player == null)
			{
				return;
			}
			(float, float) value = __state.Value;
			(float, float) tuple = Read(__instance.m_player, skillType);
			(float, float) tuple2 = tuple;
			(float, float) tuple3 = value;
			if (tuple2.Item1 == tuple3.Item1 && tuple2.Item2 == tuple3.Item2)
			{
				return;
			}
			List<string> list = new List<string>();
			foreach (SkillPerks.Perk item in SkillPerks.BySkill[skillType])
			{
				if (item.Level != null && item.Enabled() && !item.Reached(value.Item1, value.Item2) && item.Reached(tuple.Item1, tuple.Item2))
				{
					list.Add(Loc.GameText("$unlock_message").Replace("{0}", Loc.GameText(item.Name)));
				}
			}
			if (list.Count > 0)
			{
				__instance.m_player.Message(MessageHud.MessageType.Center, string.Join("\n", list));
			}
		}

		private static (float level, float factor) Read(Player player, Skills.SkillType skillType)
		{
			return (level: player.GetSkillLevel(skillType), factor: player.GetSkillFactor(skillType));
		}
	}
}
