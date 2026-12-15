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
			if (Settings.Ready && PerkConfig.ShowUnlockMessages.Value && !(__instance.m_player == null) && !(__instance.m_player != Player.m_localPlayer) && SkillPerks.BySkill.ContainsKey(skillType))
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
			var previous = __state.Value;
			var current = Read(__instance.m_player, skillType);
			if (previous == current) return;

			List<string> messages = null;
			foreach (var perk in SkillPerks.BySkill[skillType])
			{
				if (perk.Level == null || perk.Linear || !perk.Enabled()) continue;
				if (perk.Reached(previous.level, previous.factor) || !perk.Reached(current.level, current.factor)) continue;
				messages ??= new List<string>();
				messages.Add(Loc.GameText("$unlock_message").Replace("{0}", Loc.GameText(perk.Name)));
			}
			if (messages != null)
				__instance.m_player.Message(MessageHud.MessageType.Center, string.Join("\n", messages));
		}

		private static (float level, float factor) Read(Player player, Skills.SkillType skillType)
		{
			return (level: player.GetSkillLevel(skillType), factor: player.GetSkillFactor(skillType));
		}
	}
}
