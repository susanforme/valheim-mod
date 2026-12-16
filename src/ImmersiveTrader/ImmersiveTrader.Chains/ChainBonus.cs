using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader.Chains;

internal static class ChainBonus
{
	private static readonly Dictionary<string, SE_Stats> Made = new Dictionary<string, SE_Stats>();

	internal static void Keep(Player player, string worn)
	{
		if (player == null || player.IsDead())
		{
			return;
		}
		SEMan sEMan = player.GetSEMan();
		if (sEMan == null)
		{
			return;
		}
		ChainDef[] all = TrophyChains.All;
		foreach (ChainDef chainDef in all)
		{
			SE_Stats sE_Stats = Of(chainDef.Id);
			if (!(sE_Stats == null))
			{
				bool flag = chainDef.Id == worn;
				bool flag2 = sEMan.HaveStatusEffect(sE_Stats.NameHash());
				if (flag && !flag2)
				{
					sEMan.AddStatusEffect(sE_Stats, resetTime: false, 0, 0f, -1);
				}
				else if (!flag & flag2)
				{
					sEMan.RemoveStatusEffect(sE_Stats.NameHash(), quiet: true);
				}
			}
		}
	}

	internal static string Text(string id)
	{
		return id.Substring("IT_TrophyChain_".Length) switch
		{
			"Eikthyr" => Tr.T("Running uses 1% less stamina."),
			"Elder" => Tr.T("3% more damage when chopping trees and with the pickaxe."),
			"Bonemass" => Tr.T("1% less blunt, slash and pierce damage taken."),
			"Moder" => Tr.T("1% faster movement."),
			"Yagluth" => Tr.T("1% more damage dealt."),
			"Queen" => Tr.T("2% more eitr regeneration."),
			"Fader" => Tr.T("Adrenaline comes 5% faster."),
			"CryptWarden" => Tr.T("Attacks use 1% less stamina."),
			"Draugmar" => Tr.T("1% more stamina regeneration."),
			"Colossus" => Tr.T("1% more poison damage dealt."),
			"Isvard" => Tr.T("1% more frost damage dealt."),
			_ => string.Empty,
		};
	}

	private static SE_Stats? Of(string id)
	{
		if (Made.TryGetValue(id, out SE_Stats value) && value != null)
		{
			return value;
		}
		string text = id.Substring("IT_TrophyChain_".Length);
		SE_Stats sE_Stats = ((text == "Bonemass") ? ScriptableObject.CreateInstance<SE_ChainBones>() : ScriptableObject.CreateInstance<SE_Stats>());
		switch (text)
		{
		case "Eikthyr":
			sE_Stats.m_runStaminaDrainModifier = -0.01f;
			break;
		case "Elder":
			sE_Stats.m_percentigeDamageModifiers = new HitData.DamageTypes
			{
				m_chop = 0.03f,
				m_pickaxe = 0.03f
			};
			break;
		case "Moder":
			sE_Stats.m_speedModifier = 0.01f;
			break;
		case "Yagluth":
			sE_Stats.m_modifyAttackSkill = Skills.SkillType.All;
			sE_Stats.m_damageModifier = 1.01f;
			break;
		case "Queen":
			sE_Stats.m_eitrRegenMultiplier = 1.02f;
			break;
		case "Fader":
			sE_Stats.m_adrenalineModifier = 0.05f;
			break;
		case "CryptWarden":
			sE_Stats.m_attackStaminaUseModifier = -0.01f;
			break;
		case "Draugmar":
			sE_Stats.m_staminaRegenMultiplier = 1.01f;
			break;
		case "Colossus":
			sE_Stats.m_percentigeDamageModifiers = new HitData.DamageTypes
			{
				m_poison = 0.01f
			};
			break;
		case "Isvard":
			sE_Stats.m_percentigeDamageModifiers = new HitData.DamageTypes
			{
				m_frost = 0.01f
			};
			break;
		default:
			Plugin.Log.LogWarning("Trophy chain " + id + " has no bonus.");
			break;
		case "Bonemass":
			break;
		}
		sE_Stats.name = "IT_ChainBonus_" + text;
		sE_Stats.m_name = string.Empty;
		Made[id] = sE_Stats;
		return sE_Stats;
	}
}
