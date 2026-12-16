using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImmersiveTrader.Models;

namespace ImmersiveTrader;

public static class ContractMetadata
{
	private const string ContractIdKey = "ImmersiveTrader.ContractId";

	private const string TraderIdKey = "ImmersiveTrader.ContractTrader";

	private const string ProgressKey = "ImmersiveTrader.ContractProgress";

	private const string IssuedDayKey = "ImmersiveTrader.ContractIssuedDay";

	private const string IssuedWorldKey = "ImmersiveTrader.ContractIssuedWorld";

	private const string IssuedAtKey = "ImmersiveTrader.ContractIssuedAt";

	private const string RequiredKey = "ImmersiveTrader.ContractRequired";

	private const string VariantKey = "ImmersiveTrader.ContractVariant";

	private const string RewardSkillKey = "ImmersiveTrader.ContractRewardSkill";

	private const string AuthorityTokenKey = "ImmersiveTrader.ContractAuthorityToken";

	private const string ContextKey = "ImmersiveTrader.ContractContext";

	private static readonly IReadOnlyDictionary<string, Skills.SkillType> LegacyRewards = new Dictionary<string, Skills.SkillType>
	{
		["midka_1"] = Skills.SkillType.Knives,
		["midka_2"] = Skills.SkillType.Run,
		["midka_3"] = Skills.SkillType.Blocking,
		["midka_4"] = Skills.SkillType.Bows,
		["midka_5"] = Skills.SkillType.Jump,
		["troldad_1"] = Skills.SkillType.Run,
		["troldad_2"] = Skills.SkillType.Blocking,
		["troldad_3"] = Skills.SkillType.Bows,
		["troldad_4"] = Skills.SkillType.Jump,
		["troldad_5"] = Skills.SkillType.Sneak,
		["grimvald_1"] = Skills.SkillType.Axes,
		["grimvald_2"] = Skills.SkillType.Clubs,
		["grimvald_3"] = Skills.SkillType.Swords,
		["grimvald_4"] = Skills.SkillType.Sneak,
		["grimvald_5"] = Skills.SkillType.Blocking,
		["rudy_1"] = Skills.SkillType.Bows,
		["rudy_2"] = Skills.SkillType.Spears,
		["rudy_3"] = Skills.SkillType.Knives,
		["rudy_4"] = Skills.SkillType.Run,
		["rudy_5"] = Skills.SkillType.Sneak,
		["dzika_1"] = Skills.SkillType.Spears,
		["dzika_2"] = Skills.SkillType.Swords,
		["dzika_3"] = Skills.SkillType.Blocking,
		["dzika_4"] = Skills.SkillType.Clubs,
		["dzika_5"] = Skills.SkillType.Axes,
		["encek_1"] = Skills.SkillType.Polearms,
		["encek_2"] = Skills.SkillType.Run,
		["encek_3"] = Skills.SkillType.Clubs,
		["encek_4"] = Skills.SkillType.Blocking,
		["encek_5"] = Skills.SkillType.Sneak,
		["hrothgar_1"] = Skills.SkillType.Bows,
		["hrothgar_2"] = Skills.SkillType.Blocking,
		["hrothgar_3"] = Skills.SkillType.Pickaxes,
		["hrothgar_4"] = Skills.SkillType.Swords,
		["hrothgar_5"] = Skills.SkillType.Run,
		["ylva_1"] = Skills.SkillType.Spears,
		["ylva_2"] = Skills.SkillType.Knives,
		["ylva_3"] = Skills.SkillType.Blocking,
		["ylva_4"] = Skills.SkillType.Bows,
		["ylva_5"] = Skills.SkillType.Jump,
		["bjarki_1"] = Skills.SkillType.Swords,
		["bjarki_2"] = Skills.SkillType.Spears,
		["bjarki_3"] = Skills.SkillType.Blocking,
		["bjarki_4"] = Skills.SkillType.Bows,
		["bjarki_5"] = Skills.SkillType.Polearms,
		["ragnar_1"] = Skills.SkillType.Axes,
		["ragnar_2"] = Skills.SkillType.Bows,
		["ragnar_3"] = Skills.SkillType.Blocking,
		["ragnar_4"] = Skills.SkillType.Clubs,
		["ragnar_5"] = Skills.SkillType.Run,
		["cmok_1"] = Skills.SkillType.Polearms,
		["cmok_2"] = Skills.SkillType.Blocking,
		["cmok_3"] = Skills.SkillType.Knives,
		["cmok_4"] = Skills.SkillType.Bows,
		["cmok_5"] = Skills.SkillType.Run,
		["grelka_1"] = Skills.SkillType.Swords,
		["grelka_2"] = Skills.SkillType.Clubs,
		["grelka_3"] = Skills.SkillType.Spears,
		["grelka_4"] = Skills.SkillType.Sneak,
		["grelka_5"] = Skills.SkillType.Jump,
		["zenek_1"] = Skills.SkillType.Swords,
		["zenek_2"] = Skills.SkillType.Blocking,
		["zenek_3"] = Skills.SkillType.Bows,
		["zenek_4"] = Skills.SkillType.Spears,
		["zenek_5"] = Skills.SkillType.Run,
		["skjold_1"] = Skills.SkillType.Axes,
		["skjold_2"] = Skills.SkillType.Polearms,
		["skjold_3"] = Skills.SkillType.Blocking,
		["skjold_4"] = Skills.SkillType.Bows,
		["skjold_5"] = Skills.SkillType.Sneak
	};

	public static void Stamp(ItemDrop.ItemData item, string contractId, string traderId, int issuedDay, int requiredAmount, bool rare, Skills.SkillType rewardSkill)
	{
		item.m_customData["ImmersiveTrader.ContractId"] = contractId;
		item.m_customData["ImmersiveTrader.ContractTrader"] = traderId;
		item.m_customData["ImmersiveTrader.ContractProgress"] = "0";
		item.m_customData["ImmersiveTrader.ContractIssuedDay"] = issuedDay.ToString(CultureInfo.InvariantCulture);
		if (ZNet.instance != null)
		{
			SetIssuedAt(item, ZNet.instance.GetTimeSeconds());
		}
		item.m_customData["ImmersiveTrader.ContractRequired"] = requiredAmount.ToString(CultureInfo.InvariantCulture);
		item.m_customData["ImmersiveTrader.ContractVariant"] = (rare ? "Rare" : "Normal");
		item.m_customData["ImmersiveTrader.ContractRewardSkill"] = rewardSkill.ToString();
		OrderStash.StampNew(item);
	}

	public static int GetRequiredAmount(ItemDrop.ItemData item, int fallback)
	{
		if (!item.m_customData.TryGetValue("ImmersiveTrader.ContractRequired", out var value) || !int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) || result <= 0)
		{
			return fallback;
		}
		return result;
	}

	public static Skills.SkillType GetRewardSkill(ItemDrop.ItemData item, string contractId, Skills.SkillType fallback)
	{
		if (item.m_customData.TryGetValue("ImmersiveTrader.ContractRewardSkill", out var value) && Enum.TryParse<Skills.SkillType>(value, out var result) && Enum.IsDefined(typeof(Skills.SkillType), result))
		{
			return result;
		}
		if (!LegacyRewards.TryGetValue(contractId, out var value2))
		{
			return fallback;
		}
		return value2;
	}

	public static bool TryRead(ItemDrop.ItemData item, out string contractId, out string traderId, out int progress)
	{
		contractId = string.Empty;
		traderId = string.Empty;
		progress = 0;
		if (item.m_dropPrefab == null || !item.m_customData.TryGetValue("ImmersiveTrader.ContractId", out contractId))
		{
			return false;
		}
		string a = item.m_dropPrefab.name.Replace("(Clone)", string.Empty);
		if (!string.Equals(a, "ImmersiveTrader_ContractScroll", StringComparison.Ordinal) && !string.Equals(a, ContractRegistry.GetPrefabName(contractId), StringComparison.Ordinal))
		{
			return false;
		}
		if (!string.IsNullOrEmpty(contractId) && item.m_customData.TryGetValue("ImmersiveTrader.ContractTrader", out traderId) && item.m_customData.TryGetValue("ImmersiveTrader.ContractProgress", out var value) && !string.IsNullOrEmpty(traderId) && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out progress))
		{
			return progress >= 0;
		}
		return false;
	}

	public static bool TryGetIssuedAt(ItemDrop.ItemData item, out double seconds)
	{
		seconds = 0.0;
		if (item.m_customData.TryGetValue("ImmersiveTrader.ContractIssuedAt", out var value) && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out seconds))
		{
			return seconds > 0.0;
		}
		return false;
	}

	public static void SetIssuedAt(ItemDrop.ItemData item, double seconds)
	{
		item.m_customData["ImmersiveTrader.ContractIssuedAt"] = seconds.ToString("R", CultureInfo.InvariantCulture);
		item.m_customData["ImmersiveTrader.ContractIssuedWorld"] = HereStamp();
	}

	private static string HereStamp()
	{
		string current = WorldTag.Current;
		if (current.Length <= 0)
		{
			return MultiplayerPlayerState.WorldId();
		}
		return current;
	}

	public static bool IssuedInThisWorld(ItemDrop.ItemData item)
	{
		if (item.m_customData.TryGetValue("ImmersiveTrader.ContractIssuedWorld", out var value) && !(value == HereStamp()))
		{
			if (!WorldTag.IsTag(value))
			{
				return value == MultiplayerPlayerState.WorldId();
			}
			return false;
		}
		return true;
	}

	public static void SetProgress(ItemDrop.ItemData item, int progress)
	{
		item.m_customData["ImmersiveTrader.ContractProgress"] = progress.ToString(CultureInfo.InvariantCulture);
	}

	public static string GetContext(ItemDrop.ItemData item)
	{
		if (!item.m_customData.TryGetValue("ImmersiveTrader.ContractContext", out var value))
		{
			return string.Empty;
		}
		return value;
	}

	public static void SetContext(ItemDrop.ItemData item, string context)
	{
		if (!string.IsNullOrEmpty(context))
		{
			item.m_customData["ImmersiveTrader.ContractContext"] = context;
		}
	}

	public static void SetAuthorityToken(ItemDrop.ItemData item, string token)
	{
		item.m_customData["ImmersiveTrader.ContractAuthorityToken"] = token;
	}

	public static string GetAuthorityToken(ItemDrop.ItemData item)
	{
		if (!item.m_customData.TryGetValue("ImmersiveTrader.ContractAuthorityToken", out var value))
		{
			return string.Empty;
		}
		return value;
	}

	public static string GetProgressText(ItemDrop.ItemData item)
	{
		if (!TryRead(item, out string contractId, out string issuer, out int progress))
		{
			return string.Empty;
		}
		TraderActivityDefinition traderActivityDefinition = TraderActivityRegistry.Activities.FirstOrDefault((TraderActivityDefinition x) => x.Id == contractId && x.TraderId == issuer);
		if (traderActivityDefinition == null)
		{
			return string.Empty;
		}
		int requiredAmount = GetRequiredAmount(item, traderActivityDefinition.RequiredAmount);
		Skills.SkillType rewardSkill = GetRewardSkill(item, contractId, traderActivityDefinition.RewardSkill);
		TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == issuer);
		string text = ((item.m_customData.TryGetValue("ImmersiveTrader.ContractVariant", out var value) && value == "Rare") ? Tr.T(" (Rare)") : string.Empty);
		string text2 = ContractTargets.DescribeProgress(traderActivityDefinition.TargetPrefab, GetContext(item));
		string text3 = ((text2.Length > 0) ? text2 : $"{progress}/{requiredAmount}");
		string text4;
		if (PovXp.Active)
		{
			text4 = PovXp.RewardText(issuer) + ((traderActivityDefinition.RewardValue > 0) ? (" " + Tr.F("and valuables worth {0} coins", traderActivityDefinition.RewardValue)) : string.Empty);
		}
		else
		{
			text4 = ((traderActivityDefinition.RewardValue > 0) ? Tr.F("+{0:0} levels ({1}) and valuables worth {2} coins", traderActivityDefinition.RewardSkillLevels, rewardSkill, traderActivityDefinition.RewardValue) : Tr.F("+{0:0} levels ({1})", traderActivityDefinition.RewardSkillLevels, rewardSkill));
		}
		return Tr.F("Target: <color=yellow>{0}</color>{1}", ContractTargets.Describe(traderActivityDefinition.TargetPrefab, requiredAmount), text) + Tr.F("\nProgress: <color=yellow>{0}</color>", text3) + Tr.F("\nReward: <color=yellow>{0}</color>", text4) + ContractExpiry.TooltipLine(item, issuer, progress >= requiredAmount) + Tr.F("\nIssued by: <color=yellow>{0}</color>", traderDefinition?.Name ?? issuer);
	}
}
