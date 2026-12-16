using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using HarmonyLib;
using HypnoCode.Sea;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class SeaContracts
{
	internal const int Price = 200;

	internal const int Reward = 3;

	internal const int MaxHeld = 2;

	internal const int MinReputation = 2;

	internal const double DaySeconds = 1800.0;

	private const float Nearest = 1000f;

	private const float Farthest = 2000f;

	private const float Arrive = 100f;

	private const float Ask = 300f;

	private const float Circle = 150f;

	private const string ItemTag = "it_sea";

	private static float nextAsk;

	private static readonly Dictionary<string, Minimap.PinData> pins = new Dictionary<string, Minimap.PinData>();

	private static Minimap pinOwner;

	internal static double Lifetime => (double)ActivitySettings.SeaContractLifetime.Value * 1800.0;

	internal static double Cooldown => (double)ActivitySettings.SeaContractCooldown.Value * 1800.0;

	private static string Prefix => "it.sea." + QuestProgress.Tag + ".";

	private static double Now
	{
		get
		{
			if (!(ZNet.instance != null))
			{
				return 0.0;
			}
			return ZNet.instance.GetTimeSeconds();
		}
	}

	internal static IEnumerable<TraderDefinition> Traders => TraderRegistry.Traders.Where((TraderDefinition t) => !t.IsLegendary);

	private static string Slot(string trader, SeaJob job)
	{
		string prefix = Prefix;
		int num = (int)job;
		return prefix + trader + "." + num;
	}

	internal static TraderDefinition Trader(string id)
	{
		return TraderRegistry.Traders.FirstOrDefault((TraderDefinition t) => t.Id == id);
	}

	internal static string TraderName(string id)
	{
		TraderDefinition traderDefinition = Trader(id);
		if (!(traderDefinition != null))
		{
			return id;
		}
		return Tr.T(traderDefinition.Name);
	}

	internal static SeaOrder Get(Player player, string trader, SeaJob job)
	{
		if (player == null || !player.m_customData.TryGetValue(Slot(trader, job), out var value))
		{
			return null;
		}
		string[] array = value.Split('|');
		if (array.Length < 12)
		{
			return null;
		}
		try
		{
			CultureInfo c = CultureInfo.InvariantCulture;
			return new SeaOrder
			{
				TraderId = trader,
				Job = job,
				Step = int.Parse(array[0], c),
				Target = new Vector3(float.Parse(array[1], c), 30f, float.Parse(array[2], c)),
				Taken = double.Parse(array[3], c),
				Storm = (array[4] == "1"),
				Discharges = (array[5] == "1"),
				Fog = (array[6] == "1"),
				Drowned = (array[7] == "1"),
				Fader = (array[8] == "1"),
				Barrel = (array[9] == "1"),
				Ships = ((array[10].Length == 0) ? new int[0] : (from x in array[10].Split(',')
					select int.Parse(x, c)).ToArray()),
				Opening = int.Parse(array[11], c)
			};
		}
		catch (Exception ex)
		{
			ImmersiveTrader.Plugin.Log.LogWarning("Sea contract of " + trader + " could not be read: " + ex.Message);
			return null;
		}
	}

	private static void Save(Player player, SeaOrder o)
	{
		CultureInfo c = CultureInfo.InvariantCulture;
		player.m_customData[Slot(o.TraderId, o.Job)] = string.Join("|", o.Step.ToString(c), o.Target.x.ToString("0.0", c), o.Target.z.ToString("0.0", c), o.Taken.ToString("0", c), B(o.Storm), B(o.Discharges), B(o.Fog), B(o.Drowned), B(o.Fader), B(o.Barrel), string.Join(",", o.Ships.Select((int x) => x.ToString(c))), o.Opening.ToString(c));
		static string B(bool b)
		{
			if (!b)
			{
				return "0";
			}
			return "1";
		}
	}

	internal static bool Holds(Player player, string key)
	{
		if (player != null && !string.IsNullOrEmpty(key))
		{
			return Held(player).Any((SeaOrder o) => o.Key(player) == key);
		}
		return false;
	}

	internal static string WorldOf(Player player, string key)
	{
		if (player == null || string.IsNullOrEmpty(key))
		{
			return null;
		}
		if (Holds(player, key))
		{
			return QuestProgress.Tag;
		}
		CultureInfo invariantCulture = CultureInfo.InvariantCulture;
		string text = player.GetPlayerID().ToString(invariantCulture);
		foreach (KeyValuePair<string, string> customDatum in player.m_customData)
		{
			if (!customDatum.Key.StartsWith("it.sea.", StringComparison.Ordinal))
			{
				continue;
			}
			string[] array = customDatum.Key.Split('.');
			if (array.Length == 5)
			{
				string[] array2 = (customDatum.Value ?? "").Split('|');
				if (array2.Length >= 12 && double.TryParse(array2[3], NumberStyles.Float, invariantCulture, out var result) && "it:" + text + ":" + array[3] + ":" + array[4] + ":" + ((long)result).ToString(invariantCulture) == key)
				{
					return array[2];
				}
			}
		}
		return null;
	}

	internal static List<SeaOrder> Held(Player player)
	{
		List<SeaOrder> list = new List<SeaOrder>();
		if (player == null)
		{
			return list;
		}
		foreach (TraderDefinition trader in Traders)
		{
			foreach (SeaJob value in Enum.GetValues(typeof(SeaJob)))
			{
				SeaOrder seaOrder = Get(player, trader.Id, value);
				if (seaOrder != null)
				{
					list.Add(seaOrder);
				}
			}
		}
		return list;
	}

	internal static int DaysToWait(Player player, string trader, SeaJob job)
	{
		if (Cooldown == 0.0 || player == null || !player.m_customData.TryGetValue(Slot(trader, job) + ".last", out var value) || !double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return 0;
		}
		double num = Cooldown - (Now - result);
		if (!(num <= 0.0))
		{
			return (int)Math.Ceiling(num / 1800.0);
		}
		return 0;
	}

	internal static int EndCooldowns(Player player, double upto)
	{
		int num = 0;
		foreach (string item in player.m_customData.Keys.Where((string k) => k.StartsWith(Prefix, StringComparison.Ordinal) && k.EndsWith(".last", StringComparison.Ordinal)).ToList())
		{
			if (!double.TryParse(player.m_customData[item], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || !(result > upto))
			{
				player.m_customData.Remove(item);
				num++;
			}
		}
		return num;
	}

	internal static string Title(string trader, SeaJob job)
	{
		return SeaContractTexts.Name(trader, job);
	}

	internal static string About(string trader, SeaJob job)
	{
		return SeaContractTexts.Lore(trader, job);
	}

	internal static string StepText(SeaOrder o, int step)
	{
		string text = TraderName(o.TraderId);
		if (o.Job == SeaJob.Pirates)
		{
			return step switch
			{
				2 => Tr.T("Grab a package"),
				1 => Tr.T("It's a trap! Fight or die!"),
				0 => Tr.T("Sail to destination and find a package"),
				_ => Tr.F("Return package to {0}", text),
			};
		}
		if (o.Job == SeaJob.Monsters)
		{
			return step switch
			{
				1 => Tr.T("Kill all the beasts!"),
				0 => Tr.T("Sail to destination"),
				_ => Tr.F("Report to {0}", text),
			};
		}
		if (o.Job == SeaJob.Den)
		{
			return step switch
			{
				1 => Tr.T("Take the pirate den and kill the keeper of its treasure"),
				0 => Tr.T("Sail to destination"),
				_ => Tr.F("Report to {0}", text),
			};
		}
		switch (step)
		{
		case 0:
			if (o.Opening != 0)
			{
				if (o.Opening != 1)
				{
					return Tr.T("Assist friendly ships in adventure");
				}
				return Tr.T("Sail and find traders' ships");
			}
			return Tr.T("Sail to escort a caravan");
		default:
			return Tr.F("Report sad news to {0}", text);
		case 1:
			return Tr.T("Oh no! The sea got to them first. Look for the remains of supplies.");
		}
	}

	internal static int Tier(TraderDefinition t)
	{
		return Mathf.Clamp(t.BiomeTier + 1, 1, 7);
	}

	internal static string ShardOf(TraderDefinition t)
	{
		return ShardReward.PrefabOf(t.Biome);
	}

	internal static bool Offers(TraderDefinition t, SeaJob job)
	{
		if (job == SeaJob.Den)
		{
			return t != null;
		}
		return true;
	}

	private static bool Brings(SeaJob job)
	{
		if (job != SeaJob.Pirates)
		{
			return job == SeaJob.Wrecks;
		}
		return true;
	}

	private static int Island(string key, int tier)
	{
		int num = key.GetStableHashCode() & 0x7FFFFFFF;
		if (tier == 6)
		{
			return (num % 3) switch
			{
				1 => 6,
				0 => 5,
				_ => 7,
			};
		}
		if ((num & 1) != 0)
		{
			return 2;
		}
		if (tier < 7)
		{
			return 1;
		}
		return 8;
	}

	private static string ReputationRefusal(string trader)
	{
		return Tr.F("Needs reputation level {0} with {1}.", 2, TraderName(trader));
	}

	internal static bool ShutByReputation(Player player, string trader, SeaJob job)
	{
		return Refusal(player, trader, job) == ReputationRefusal(trader);
	}

	internal static string Refusal(Player player, string trader, SeaJob job)
	{
		TraderDefinition traderDefinition = Trader(trader);
		if (player == null || traderDefinition == null || !Offers(traderDefinition, job))
		{
			return Tr.T("Not available.");
		}
		if (Get(player, trader, job) != null)
		{
			return Tr.T("You hold this contract");
		}
		if (!ProgressionGate.CanAccessTrader(player, traderDefinition))
		{
			return Tr.T("Not available.");
		}
		int num = DaysToWait(player, trader, job);
		if (num > 0)
		{
			return Tr.F("Available in {0} Valheim day{1}", num, (num == 1) ? "" : "s");
		}
		if (TraderReputation.GetLevel(player, trader) < 2)
		{
			return ReputationRefusal(trader);
		}
		if (Held(player).Count >= 2)
		{
			return Tr.F("You already hold {0} sea contracts.", 2);
		}
		if (player.GetInventory().CountItems("$item_coins") < 200)
		{
			return Tr.F("It costs {0} coins.", 200);
		}
		return null;
	}

	internal static void Take(Player player, string trader, SeaJob job)
	{
		string text = Refusal(player, trader, job);
		if (text != null)
		{
			player?.Message(MessageHud.MessageType.Center, text);
			return;
		}
		if (!TraderQuestApi.TryGetTraderPosition(trader, out var position))
		{
			position = player.transform.position;
		}
		if (!Place(position, job == SeaJob.Den, job == SeaJob.Den && Tier(Trader(trader)) >= 7, out var at))
		{
			player.Message(MessageHud.MessageType.Center, Tr.T("No open sea can be found for this contract."));
			return;
		}
		bool flag = SeaSettings.Storms && UnityEngine.Random.value < 0.5f;
		bool flag2 = flag || UnityEngine.Random.value < 0.5f;
		SeaOrder seaOrder = new SeaOrder
		{
			TraderId = trader,
			Job = job,
			Target = at,
			Taken = Math.Floor(Now),
			Storm = flag,
			Discharges = (flag && UnityEngine.Random.value < 0.5f),
			Fog = (!flag && UnityEngine.Random.value < 0.5f),
			Drowned = flag2,
			Fader = (flag2 && UnityEngine.Random.value < 0.5f),
			Barrel = (UnityEngine.Random.value < 0.4f),
			Opening = UnityEngine.Random.Range(0, 3)
		};
		if (job == SeaJob.Pirates)
		{
			int[] array = new int[3] { 0, 1, 2 };
			seaOrder.Ships = new int[(UnityEngine.Random.value < 0.5f) ? 1 : 2];
			for (int i = 0; i < seaOrder.Ships.Length; i++)
			{
				seaOrder.Ships[i] = array[UnityEngine.Random.Range(0, array.Length)];
			}
		}
		player.GetInventory().RemoveItem("$item_coins", 200);
		player.m_customData[Slot(trader, job) + ".last"] = seaOrder.Taken.ToString("0", CultureInfo.InvariantCulture);
		Save(player, seaOrder);
		player.Message(MessageHud.MessageType.Center, Tr.F("Contract taken: {0}", Title(trader, job)));
		ImmersiveTrader.Plugin.Log.LogInfo("Sea contract " + seaOrder.Key(player) + " taken: tier " + Tier(Trader(trader)) + ", at " + at.ToString("0") + (flag ? ", storm" : ", calm") + ".");
	}

	private static bool Place(Vector3 from, bool den, bool ashlands, out Vector3 at)
	{
		List<ZDO> leviathans = SeaEventServer.Leviathans();
		List<Vector3> list = WaterSpots.Occupied(Player.m_localPlayer, null);
		for (int i = 0; i < 4; i++)
		{
			float minInclusive = ((i == 0) ? 1000f : (2000f * (float)i));
			float maxInclusive = ((i == 0) ? 2000f : (2000f * (float)(i + 1)));
			for (int j = 0; j < 300; j++)
			{
				float f = UnityEngine.Random.Range(0f, MathF.PI * 2f);
				float num = UnityEngine.Random.Range(minInclusive, maxInclusive);
				at = from + new Vector3(Mathf.Cos(f) * num, 0f, Mathf.Sin(f) * num);
				at.y = SeaWater.Level;
				bool num2;
				if (!den)
				{
					if (!SeaWater.InTheTemperateSea(at.x, at.z))
					{
						continue;
					}
					num2 = SeaWater.OpenWater(at, 90f, 14f);
				}
				else
				{
					num2 = DenPart.GoodPlace(at, ashlands);
				}
				if (num2 && !SeaEventServer.NearLeviathan(leviathans, at) && !WaterSpots.Near(list, at, 600f))
				{
					return true;
				}
			}
		}
		at = Vector3.zero;
		return false;
	}

	private static ItemDrop.ItemData Carried(Player player, string key)
	{
		return player.GetInventory().GetAllItems().FirstOrDefault((ItemDrop.ItemData x) => x.m_customData != null && x.m_customData.TryGetValue("it_sea", out var value) && value == key);
	}

	internal static bool Ready(Player player, SeaOrder o)
	{
		if (o != null && o.Step >= o.Last)
		{
			if (Brings(o.Job))
			{
				return Carried(player, o.Key(player)) != null;
			}
			return true;
		}
		return false;
	}

	internal static void Complete(Player player, string trader, SeaJob job)
	{
		SeaOrder seaOrder = Get(player, trader, job);
		if (!Ready(player, seaOrder))
		{
			return;
		}
		string text = seaOrder.Key(player);
		if (Brings(seaOrder.Job))
		{
			ItemDrop.ItemData itemData = Carried(player, text);
			if (itemData == null)
			{
				return;
			}
			player.GetInventory().RemoveItem(itemData);
		}
		Pay(player, ShardOf(Trader(trader)));
		if (PovXp.Active)
		{
			PovXp.Pay(ImmersiveTrader.Plugin.SeaContractLevelPercent.Value, travelling: false, Title(trader, job));
		}
		Remove(player, seaOrder);
		TraderTally.Add(player, "newcontract", trader);
		player.Message(MessageHud.MessageType.Center, Tr.F("Contract completed: {0}", Title(trader, job)));
		ImmersiveTrader.Plugin.Log.LogInfo("Sea contract " + text + " completed.");
	}

	private static void Pay(Player player, string shard)
	{
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(shard);
		ItemDrop itemDrop = ((itemPrefab != null) ? itemPrefab.GetComponent<ItemDrop>() : null);
		if (itemDrop == null)
		{
			ImmersiveTrader.Plugin.Log.LogError("Sea contract reward: the item " + shard + " is missing.");
			return;
		}
		ItemDrop.ItemData itemData = itemDrop.m_itemData.Clone();
		itemData.m_dropPrefab = itemPrefab;
		itemData.m_stack = 3;
		if (player.GetInventory().AddItem(itemData))
		{
			player.ShowPickupMessage(itemData, 3);
		}
		else
		{
			ItemDrop.DropItem(itemData, 3, player.transform.position + player.transform.forward + Vector3.up, Quaternion.identity);
		}
	}

	internal static void Cancel(Player player, string trader, SeaJob job)
	{
		SeaOrder seaOrder = Get(player, trader, job);
		if (seaOrder != null)
		{
			ImmersiveTrader.Plugin.Log.LogInfo("Sea contract " + seaOrder.Key(player) + " given up.");
			Remove(player, seaOrder);
		}
	}

	private static void Remove(Player player, SeaOrder o)
	{
		string key = o.Key(player);
		player.m_customData.Remove(Slot(o.TraderId, o.Job));
		SeaEventNet.ContractEnd(key);
		foreach (ItemDrop.ItemData item in (from x in player.GetInventory().GetAllItems()
			where x.m_customData != null && x.m_customData.TryGetValue("it_sea", out var value) && value == key
			select x).ToList())
		{
			player.GetInventory().RemoveItem(item);
		}
	}

	internal static void Cleared(string key)
	{
		Player player = Player.m_localPlayer;
		if (!(player == null))
		{
			SeaOrder seaOrder = Held(player).FirstOrDefault((SeaOrder x) => !Brings(x.Job) && x.Key(player) == key);
			if (seaOrder != null && seaOrder.Step < seaOrder.Last)
			{
				Advance(player, seaOrder, seaOrder.Last);
			}
		}
	}

	private static void Advance(Player player, SeaOrder o, int step)
	{
		o.Step = step;
		Save(player, o);
		QuestRunner.QuestUiSound();
		ImmersiveTrader.Plugin.Log.LogInfo("Sea contract " + o.Key(player) + ": step " + (step + 1) + ".");
	}

	internal static void Tick(Player player)
	{
		if (player == null || ZNet.instance == null)
		{
			ClearPins();
			return;
		}
		List<SeaOrder> list = Held(player);
		bool flag = Time.time >= nextAsk;
		if (flag)
		{
			nextAsk = Time.time + 5f;
		}
		foreach (SeaOrder item in list.ToList())
		{
			if (Now - item.Taken >= Lifetime)
			{
				player.Message(MessageHud.MessageType.Center, Tr.F("Contract expired: {0}", Title(item.TraderId, item.Job)));
				ImmersiveTrader.Plugin.Log.LogInfo("Sea contract " + item.Key(player) + " ran out.");
				Remove(player, item);
				list.Remove(item);
				continue;
			}
			string key = item.Key(player);
			Vector3 vector = player.transform.position - item.Target;
			vector.y = 0f;
			float magnitude = vector.magnitude;
			bool flag2 = player.transform.position.y > 3000f;
			if (Brings(item.Job) && item.Step < item.Last && Carried(player, key) != null)
			{
				Advance(player, item, item.Last);
				continue;
			}
			if (item.Job == SeaJob.Pirates && item.Step < 2 && SeaCargo.Lies(key))
			{
				Advance(player, item, 2);
				continue;
			}
			if (item.Step == 0 && !flag2 && magnitude <= 100f)
			{
				Advance(player, item, 1);
			}
			bool flag3 = ((item.Job == SeaJob.Pirates) ? (item.Step < 2) : (item.Step < item.Last));
			if ((flag & flag3) && !flag2 && magnitude <= 300f)
			{
				SeaEventNet.Contract(new SeaContractWish
				{
					Key = key,
					Owner = player.GetPlayerID(),
					Target = item.Target,
					From = player.transform.position,
					Kind = ((item.Job == SeaJob.Pirates) ? SeaKind.Pirates : ((item.Job != SeaJob.Monsters) ? ((item.Job != SeaJob.Den) ? SeaKind.Wrecks : SeaKind.Den) : SeaKind.Monsters)),
					Island = ((item.Job == SeaJob.Den) ? Island(key, Tier(Trader(item.TraderId))) : 0),
					Storm = item.Storm,
					Discharges = item.Discharges,
					Fog = item.Fog,
					Drowned = item.Drowned,
					Fader = item.Fader,
					Barrel = item.Barrel,
					Tier = Tier(Trader(item.TraderId)),
					Ships = item.Ships
				});
			}
		}
		HashSet<string> keys = new HashSet<string>(list.Select((SeaOrder x) => x.Key(player)));
		foreach (ItemDrop.ItemData item2 in (from x in player.GetInventory().GetAllItems()
			where x.m_customData != null && x.m_customData.TryGetValue("it_sea", out var value) && !keys.Contains(value) && !OrderStash.SeaCargoOfAnotherWorld(player, x)
			select x).ToList())
		{
			player.GetInventory().RemoveItem(item2);
		}
		Pins(list);
	}

	private static void Pins(List<SeaOrder> held)
	{
		Minimap instance = Minimap.instance;
		if (instance == null)
		{
			pins.Clear();
			pinOwner = null;
			return;
		}
		if (pinOwner != instance)
		{
			pins.Clear();
			pinOwner = instance;
		}
		Dictionary<string, Vector3> wanted = held.Where((SeaOrder o) => o.Step < o.Last).ToDictionary((SeaOrder o) =>
		{
			string[] array = new string[5] { o.TraderId, ".", null, null, null };
			int job = (int)o.Job;
			array[2] = job.ToString();
			array[3] = ".";
			array[4] = ((long)o.Taken).ToString();
			return string.Concat(array);
		}, (SeaOrder o) => o.Target);
		foreach (string item in pins.Keys.Where((string k) => !wanted.ContainsKey(k)).ToList())
		{
			instance.RemovePin(pins[item]);
			pins.Remove(item);
		}
		List<Minimap.PinData> list = AccessTools.Field(typeof(Minimap), "m_pins").GetValue(instance) as List<Minimap.PinData>;
		foreach (KeyValuePair<string, Vector3> item2 in wanted)
		{
			if (!pins.TryGetValue(item2.Key, out var value) || (list != null && !list.Contains(value)))
			{
				value = instance.AddPin(item2.Value, Minimap.PinType.EventArea, Tr.T("Destination"), save: false, isChecked: false, 0L);
				value.m_worldSize = 300f;
				pins[item2.Key] = value;
			}
		}
	}

	private static void ClearPins()
	{
		if (pins.Count == 0)
		{
			return;
		}
		if (Minimap.instance != null && pinOwner == Minimap.instance)
		{
			foreach (Minimap.PinData value in pins.Values)
			{
				Minimap.instance.RemovePin(value);
			}
		}
		pins.Clear();
	}

	internal static List<(string trader, string text)> HudEntries(Player player, Vector3? at)
	{
		List<(string, string)> list = new List<(string, string)>();
		foreach (SeaOrder item in Held(player))
		{
			if (!QuestHud.Hidden(player, item.Key(player)))
			{
				StringBuilder stringBuilder = new StringBuilder();
				stringBuilder.Append("<size=19><b><color=#").Append(QuestUi.Hex(QuestUi.HudGold)).Append('>')
					.Append(Title(item.TraderId, item.Job))
					.Append("</color></b></size>\n");
				for (int i = 0; i < item.Step; i++)
				{
					stringBuilder.Append("<size=14><color=#").Append(QuestUi.Hex(QuestUi.HudGreen)).Append(">- ")
						.Append(StepText(item, i))
						.Append("</color></size>\n");
				}
				stringBuilder.Append("- ").Append(StepText(item, item.Step));
				if (item.Step < item.Last && at.HasValue)
				{
					Vector3 vector = item.Target - at.Value;
					vector.y = 0f;
					stringBuilder.Append("  <color=#").Append(QuestUi.Hex(QuestUi.HudGrey)).Append(">(")
						.Append(Mathf.RoundToInt(vector.magnitude))
						.Append(" m)</color>");
				}
				stringBuilder.Append('\n');
				if (Brings(item.Job) && item.Step >= item.Last && Carried(player, item.Key(player)) == null)
				{
					stringBuilder.Append("<color=#FF4A3D>- ").Append(Tr.T("You have no package in your inventory")).Append("</color>\n");
				}
				list.Add((item.TraderId, stringBuilder.ToString()));
			}
		}
		return list;
	}
}
