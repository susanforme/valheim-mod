using System;
using System.Linq;
using ImmersiveTrader.Components;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader;

internal static class TraderReactions
{
	private static readonly string[] ContractLines = new string[7]
	{
		Tr.N("You did it!"),
		Tr.N("Well done. The beasts will think twice now."),
		Tr.N("That's the work I was hoping for."),
		Tr.N("Clean job. I'll spread the word."),
		Tr.N("I knew I could count on you."),
		Tr.N("Ha! They won't trouble us again soon."),
		Tr.N("Good hunting. Come back for more.")
	};

	private static readonly string[] ShortRoad = new string[3]
	{
		Tr.N("Barely broke a sweat, did you? A stroll for someone like you."),
		Tr.N("That was a short walk. Still, thank you."),
		Tr.N("Back already? Quick feet.")
	};

	private static readonly string[] MediumRoad = new string[3]
	{
		Tr.N("A fair road. Thank you for bringing it safely."),
		Tr.N("Not the shortest trip. You made good time."),
		Tr.N("Delivered in one piece. Good work.")
	};

	private static readonly string[] LongRoad = new string[3]
	{
		Tr.N("You have come a long way. You must be exhausted."),
		Tr.N("Many miles behind you. Sit and rest a moment."),
		Tr.N("That was a long road. I owe you for this one.")
	};

	internal static void ContractCompleted(Player player, string traderId, string rewardText, string contractId = "")
	{
		TraderTally.Add(player, "contract", traderId);
		if (!string.IsNullOrEmpty(contractId))
		{
			TraderTally.Add(player, "contractdone", contractId);
		}
		ShardReward.Give(player, traderId, "a contract");
		Announce(player, rewardText);
		React(player, traderId, Pick(ContractLines), null);
	}

	internal static void CargoDelivered(Player player, TraderDefinition target, string treasureId, float routeMetres, string rewardText)
	{
		ShardReward.Give(player, target.Id, "a cargo");
		Announce(player, rewardText);
		if (target.LiesAboutRewards)
		{
			React(player, target.Id, Tr.T("Oh... this. Yes. I was expecting it. I think."), null);
			return;
		}
		string line;
		if (routeMetres < 1000f)
		{
			line = Pick(ShortRoad);
		}
		else
		{
			line = ((routeMetres < 3000f) ? Pick(MediumRoad) : Pick(LongRoad));
		}
		React(player, target.Id, line, GoodsLine(treasureId));
	}

	internal static float RouteMetres(ItemDrop.ItemData shipment, Vector3 deliveredAt)
	{
		if (!TreasureMetadata.TryGetSourcePosition(shipment, out var x, out var z))
		{
			return 0f;
		}
		return Vector2.Distance(new Vector2(x, z), new Vector2(deliveredAt.x, deliveredAt.z));
	}

	private static void Announce(Player player, string rewardText)
	{
		player.Message(MessageHud.MessageType.Center, Tr.T("Task completed"));
		if (!string.IsNullOrEmpty(rewardText))
		{
			player.Message(MessageHud.MessageType.TopLeft, rewardText);
		}
	}

	private static string? GoodsLine(string treasureId)
	{
		string name = (TreasureRegistry.Treasures.FirstOrDefault((TreasureDefinition x) => x.Id == treasureId)?.DisplayName ?? treasureId).ToLowerInvariant();
		if (Has(new string[8] { "medicine", "bandage", "herb", "resin", "healing", "remed", "fire resistance", "frost resistance" }))
		{
			return Tr.T("I have been waiting so long for this medicine.");
		}
		if (Has(new string[9] { "meat", "sausage", "provision", "barley", "flour", "onion", "berr", "honey", "spiced" }))
		{
			return Tr.T("Finally, food for the hungry mouths around here.");
		}
		if (Has(new string[10] { "copper", "tin", "iron", "silver", "black metal", "flametal", "scrap", "grausten", "obsidian", "marble" }))
		{
			return Tr.T("Good metal and stone. The forge will sing tonight.");
		}
		if (Has(new string[4] { "wood", "timber", "bark", "root" }))
		{
			return Tr.T("Fine timber. Just what we needed for repairs.");
		}
		if (Has(new string[1] { "coin" }))
		{
			return Tr.T("Careful with that crate. Every coin is counted.");
		}
		if (Has(new string[2] { "hide", "pelt" }))
		{
			return Tr.T("Good hides. Winter won't catch us unprepared.");
		}
		if (Has(new string[4] { "arrow", "chain", "smoke", "fortification" }))
		{
			return Tr.T("Supplies for the fight ahead. Much appreciated.");
		}
		if (Has(new string[17]
		{
			"amber", "rub", "crystal", "jelly", "eitr", "sap", "puff", "magecap", "tissue", "core",
			"guck", "bloodbag", "entrail", "thistle", "seed", "flax", "cloudberr"
		}))
		{
			return Tr.T("Rare goods, and not a scratch on them.");
		}
		return null;
		bool Has(params string[] words)
		{
			return words.Any((string w) => name.Contains(w));
		}
	}

	private static void React(Player player, string traderId, string line, string? followUp)
	{
		TraderNpc traderNpc = (from x in TraderNpc.All()
			where x != null && x.TraderId == traderId
			orderby (x.transform.position - player.transform.position).sqrMagnitude
			select x).FirstOrDefault();
		if (traderNpc == null || (traderNpc.transform.position - player.transform.position).sqrMagnitude > 1600f)
		{
			return;
		}
		PlayVoice(traderNpc.gameObject, traderId);
		TraderBanter component = traderNpc.GetComponent<TraderBanter>();
		if (!(component == null))
		{
			component.Say(line);
			if (followUp != null)
			{
				component.SayLater(followUp, 4.5f);
			}
		}
	}

	private static void PlayVoice(GameObject npc, string traderId)
	{
		string name = NativeTraderWindow.VoiceTemplate(traderId);
		Trader trader = ZNetScene.instance?.GetPrefab(name)?.GetComponent<Trader>();
		try
		{
			trader?.m_randomTalkFX?.Create(npc.transform.position, npc.transform.rotation);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Trader voice for " + traderId + " failed: " + ex.Message);
		}
	}

	private static string Pick(string[] lines)
	{
		return Tr.T(lines[UnityEngine.Random.Range(0, lines.Length)]);
	}
}
