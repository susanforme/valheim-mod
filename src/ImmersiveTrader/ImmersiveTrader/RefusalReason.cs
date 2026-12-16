using System;
using System.Collections.Generic;
using System.Linq;
using ImmersiveTrader.Models;

namespace ImmersiveTrader;

internal static class RefusalReason
{
	internal const string Busy = "Easy - one deal at a time. Give me a moment and ask again.";

	internal const string UnknownCharacter = "The server does not recognise your character. Leave the server and join again.";

	private static readonly Dictionary<string, string> BossNames = new Dictionary<string, string>
	{
		["defeated_eikthyr"] = Tr.N("Eikthyr"),
		["defeated_gdking"] = Tr.N("The Elder"),
		["defeated_bonemass"] = Tr.N("Bonemass"),
		["defeated_dragon"] = Tr.N("Moder"),
		["defeated_goblinking"] = Tr.N("Yagluth"),
		["defeated_queen"] = Tr.N("The Queen")
	};

	internal const string GiftHeld = "I've a gift set aside for you, but not yet. ";

	internal const string GiftDidNotFit = "My gift won't fit in your pack. Make room and come see me again.";

	internal const string NotMineToSell = "That's not mine to sell.";

	internal const string NotMyJob = "That's not a job I hand out.";

	internal const string AlreadyOnJob = "You're already on that job. Finish it first.";

	internal const string BountyGone = "That one's already dead - every last one in these lands. No bounty left to pay.";

	internal const string PackFull = "Your pack is full. Make room first.";

	internal const string WentWrong = "Something went wrong. Here - take back what's yours and ask me again.";

	internal const string Changed = "Things changed while we talked. Ask me again.";

	internal const string NoRecord = "I've no record of this crate. I won't take it.";

	internal const string NotForMe = "That crate isn't meant for me.";

	internal const string NoPayment = "I've nothing to pay you with for that crate.";

	internal const string PaymentTooStrong = "Nothing I could pay you with is any use to you yet. Come back when you've grown stronger.";

	internal const string PaymentNoRoom = "Free a spot in your pack for your payment first. Keep the crate until then.";

	internal const string TurnInNoSlot = "Free a spot in your pack before you hand that in - your reward needs somewhere to go.";

	internal const string TurnInNoRoom = "Your pack's too full for the payment. Make room - the job will keep.";

	internal const string NotFinished = "The job isn't done yet. Kills only count while my paper is in your pack and you're close to the fight.";

	internal const string NotMyPaper = "This paper isn't mine. I won't pay for it.";

	internal const string Cancelled = "Fine, I'll strike it from my ledger. The coins stay with me, and so does the wait for a new one.";

	internal const string NotCancelled = "I can't cancel that - it's already settled or on its way.";

	internal static string Progress(long playerId, TraderDefinition source)
	{
		if (!ProgressionGate.CanAccessTrader(playerId, source))
		{
			return Missing(source.BiomeTier, Ledger(playerId), admin: false);
		}
		return string.Empty;
	}

	internal static string Progress(long playerId, TraderOfferDefinition offer)
	{
		if (!ProgressionGate.CanAccessOffer(playerId, offer))
		{
			return Missing(offer.RequiredTier, Ledger(playerId), admin: false);
		}
		return string.Empty;
	}

	internal static string Progress(Player player, TraderDefinition source)
	{
		if (!ProgressionGate.CanAccessTrader(player, source))
		{
			return Missing(source.BiomeTier, Character(player), admin: false);
		}
		return string.Empty;
	}

	internal static string Progress(Player player, TraderOfferDefinition offer)
	{
		if (!ProgressionGate.CanAccessOffer(player, offer))
		{
			return Missing(offer.RequiredTier, Character(player), admin: false);
		}
		return string.Empty;
	}

	internal static string ProgressForAdmin(long playerId, TraderDefinition source)
	{
		if (!ProgressionGate.CanAccessTrader(playerId, source))
		{
			return Missing(source.BiomeTier, Ledger(playerId), admin: true);
		}
		return string.Empty;
	}

	internal static string Speaker(string traderId)
	{
		string text;
		if (!(traderId == "legendary_mieteg"))
		{
			text = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == traderId)?.Name;
			if (text == null)
			{
				return traderId;
			}
		}
		else
		{
			text = "???";
		}
		return text;
	}

	internal static string BossName(int tier)
	{
		string text = ProgressionGate.RequiredBossKey(tier);
		if (text == null || !BossNames.TryGetValue(text, out string value))
		{
			return Tr.T("the previous boss");
		}
		return Tr.T(value);
	}

	private static Func<string, bool> Ledger(long playerId)
	{
		return (string key) => MultiplayerProgressionLedger.Has(playerId, ProgressionGate.PersonalBossKey(key)) || MultiplayerProgressionLedger.Has(playerId, key);
	}

	private static Func<string, bool> Character(Player player)
	{
		return (string key) => ProgressionGate.HoldsBossKey(player, key);
	}

	private static string Missing(int tier, Func<string, bool> hasKill, bool admin)
	{
		string text = ProgressionGate.RequiredBossKey(tier);
		string text2 = BossName(tier);
		bool flag = text != null && hasKill(text);
		bool flag2 = text != null && ProgressionGate.WorldKill(text);
		if (admin)
		{
			if (flag || flag2)
			{
				if (flag)
				{
					return Tr.F("no kill of {0} in this world", text2);
				}
				return Tr.F("no kill of {0} recorded for the character (within 100 m when it dies)", text2);
			}
			return Tr.F("no kill of {0} in this world or on the character", text2);
		}
		if (!flag && !flag2)
		{
			return Tr.F("You're not ready for this. {0} still lives - bring it down first, and be there when it falls.", text2);
		}
		if (!flag)
		{
			return Tr.F("{0} has fallen, I hear - but not with you anywhere near. I deal with those who stood within a hundred metres when it died.", text2);
		}
		return Tr.F("You claim {0}'s head, but in these lands it still lives. Prove it here first.", text2);
	}

	internal static string Purchase(long? playerId, TraderOfferDefinition? offer, string traderId, string itemPrefab, bool mietegHere, int scrollDays)
	{
		if (!playerId.HasValue)
		{
			return "The server does not recognise your character. Leave the server and join again.";
		}
		if (offer == null)
		{
			return Tr.T("That's not mine to sell.");
		}
		if (!EnhancementStock.Allows(itemPrefab))
		{
			return Tr.T("I don't carry that in these parts.");
		}
		string text = Progress(playerId.Value, offer);
		if (text.Length > 0)
		{
			return text;
		}
		string text2 = Reputation(TraderReputation.GetLevel(playerId.Value, traderId), offer);
		if (text2.Length > 0)
		{
			return text2;
		}
		if (!mietegHere)
		{
			return Tr.T("Not here. Not now.");
		}
		if (scrollDays > 0)
		{
			return ScrollWait(offer.Label, scrollDays);
		}
		return string.Empty;
	}

	internal static string ScrollWait(string label, int days)
	{
		return Tr.F("You bought {0} from me not long ago. Come back in {1} day(s) - I don't conjure them from thin air.", label, days);
	}

	internal static string Reputation(int level, TraderOfferDefinition offer)
	{
		if (level < offer.RequiredReputationLevel)
		{
			return Tr.F("{0} isn't for strangers. Earn my trust first - level {1}, you're at {2}.", offer.Label, offer.RequiredReputationLevel, level);
		}
		return string.Empty;
	}

	internal static string Trust(long? playerId, string traderId, out bool quiet)
	{
		quiet = true;
		if (!playerId.HasValue)
		{
			return "The server does not recognise your character. Leave the server and join again.";
		}
		TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == traderId);
		if (traderDefinition == null || !TraderTrustReward.Gifts.ContainsKey(traderId))
		{
			return Tr.T("This trader has no Trusted gift.");
		}
		if (TraderReputation.GetLevel(playerId.Value, traderId) < 5)
		{
			return Tr.T("Reputation below 5.");
		}
		if (TraderTrustReward.ClaimedAuthoritative(playerId.Value, traderId))
		{
			return Tr.T("Already taken.");
		}
		quiet = false;
		string text = Progress(playerId.Value, traderDefinition);
		if (text.Length <= 0)
		{
			return Tr.T("Your gift isn't ready yet. Come back to my shop in a moment.");
		}
		return "I've a gift set aside for you, but not yet. " + text;
	}

	internal static string GiftNoRoom(int slots)
	{
		return Tr.F("I've a gift for you, but your pack is full. Make room for {0} things and come back to my shop.", slots);
	}

	internal static string GiftGiven(string list)
	{
		return Tr.F("You've earned my trust. Take this: {0}.", list);
	}

	internal static string Cargo(long? playerId, TraderDefinition? source, TreasureDefinition? treasure, string traderId, string treasureId, int cooldownDays)
	{
		if (!playerId.HasValue)
		{
			return "The server does not recognise your character. Leave the server and join again.";
		}
		if (source == null || treasure == null || source.IsLegendary || TreasureRegistry.GetOwnerTraderId(treasureId) != traderId)
		{
			return "That's not mine to sell.";
		}
		string text = Progress(playerId.Value, source);
		if (text.Length > 0)
		{
			return text;
		}
		int num = MultiplayerIssuedLedger.CountActive(playerId.Value, "cargo", traderId);
		if (num >= ActivitySettings.CargoMaxCarried.Value)
		{
			return ShipmentLimit(num);
		}
		if (MultiplayerIssuedLedger.HasActive(playerId.Value, "cargo", traderId, treasureId))
		{
			return Tr.T("That crate is already in your care. Deliver it first.");
		}
		if (cooldownDays > 0)
		{
			return ShipmentWait(cooldownDays);
		}
		return string.Empty;
	}

	internal static string Coins(int price)
	{
		return Tr.F("That's {0} coins, and your purse is lighter than that.", price);
	}

	internal static string CoinsAndSlot(int price)
	{
		return Tr.F("That's {0} coins - and you'll need a free spot in your pack.", price);
	}

	internal static string ShipmentWait(int days)
	{
		return Tr.F("I've no crate like that ready yet. Come back in {0} day(s).", days);
	}

	internal static string ContractWait(int days)
	{
		return Tr.F("You did that job not long ago. Come back in {0} day(s).", days);
	}

	internal static string ShipmentLimit(int active)
	{
		return Tr.F("Don't be overeager - first deliver the {0} crates I already gave you. Lost one on the road? Choose 'Cancel active shipment' at my caravan and I'll strike it from my ledger.", active);
	}

	internal static string ContractLimit(int active)
	{
		return Tr.F("Don't be overeager - first finish the {0} jobs I already gave you. Lost a paper? Choose 'Cancel active contract' at my board and I'll tear it up.", active);
	}

	internal static string SkillMaxed(Skills.SkillType skill)
	{
		return Tr.F("There's nothing more I can teach you in {0}, and your pack's too full for anything else. Make room and come back - the job will keep.", skill);
	}

	internal static string SkillUnavailable(Skills.SkillType skill)
	{
		return Tr.F("I can't teach you {0} right now. Keep the paper, we'll settle it later.", skill);
	}

	internal static string Contract(long? playerId, TraderDefinition? source, TraderActivityDefinition? contract, string traderId, string contractId)
	{
		if (!playerId.HasValue)
		{
			return "The server does not recognise your character. Leave the server and join again.";
		}
		if (source == null || contract == null)
		{
			return "That's not a job I hand out.";
		}
		string text = Progress(playerId.Value, source);
		if (text.Length > 0)
		{
			return text;
		}
		int num = MultiplayerIssuedLedger.CountActive(playerId.Value, "contract", traderId);
		if (num >= ActivitySettings.HuntingTaskMaxCarried.Value)
		{
			return ContractLimit(num);
		}
		if (MultiplayerIssuedLedger.HasActive(playerId.Value, "contract", traderId, contractId))
		{
			return "You're already on that job. Finish it first.";
		}
		if (!ItemPurchaseCooldown.CanBuyAuthoritative(playerId.Value, traderId, "contract", contractId, ActivitySettings.HuntingTaskCooldown.Value, out var daysRemaining))
		{
			return ContractWait(daysRemaining);
		}
		if (!HildirBossLedger.Available(contract.TargetPrefab))
		{
			return "That one's already dead - every last one in these lands. No bounty left to pay.";
		}
		return string.Empty;
	}

	internal static string ForPlayer(string traderName, string reason, string fallback)
	{
		if (!string.IsNullOrEmpty(reason))
		{
			return traderName + ": " + reason;
		}
		return fallback;
	}
}
