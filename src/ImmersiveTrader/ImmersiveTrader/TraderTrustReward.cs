using System;
using System.Collections.Generic;
using System.Linq;
using HypnoCode;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader;

public static class TraderTrustReward
{
	public sealed record Gift(string Prefab, string Name, int Quantity = 1);

	private const string GiftVersion = "|trust-gift-v4";

	public static readonly IReadOnlyDictionary<string, Gift[]> Gifts = new Dictionary<string, Gift[]>
	{
		["midka"] = new Gift[1]
		{
			new Gift("MeadHealthMajor", Tr.N("Major Healing Mead"), 5)
		},
		["troldad"] = new Gift[2]
		{
			new Gift("MeadTamer", Tr.N("Brew of Animal Whispers")),
			new Gift(EnhancementScrollItems.PrefabName("nokidding"), Tr.N("It ain't funny"))
		},
		["grimvald"] = new Gift[1]
		{
			new Gift("IronScrap", Tr.N("Scrap Iron"), 30)
		},
		["rudy_warg"] = Array.Empty<Gift>(),
		["mokra_dzika"] = new Gift[1]
		{
			new Gift("SilverOre", Tr.N("Silver Ore"), 30)
		},
		["encek"] = new Gift[2]
		{
			new Gift("SilverOre", Tr.N("Silver Ore"), 30),
			new Gift(EnhancementScrollItems.PrefabName("endurance"), Tr.N("Scroll of Endurance"))
		},
		["hrothgar"] = new Gift[1]
		{
			new Gift("SaddleLox", Tr.N("Lox Saddle"))
		},
		["ylva_frost"] = new Gift[1]
		{
			new Gift("BlackMetalScrap", Tr.N("Black Metal Scrap"), 30)
		},
		["bjarki_goldtooth"] = new Gift[1]
		{
			new Gift("GrapplingHook", Tr.N("Grappling Hook"))
		},
		["ragnar_turnipson"] = new Gift[3]
		{
			new Gift("MeatPlatter", Tr.N("Meat Platter")),
			new Gift("HoneyGlazedChicken", Tr.N("Honey Glazed Chicken")),
			new Gift("MushroomOmelette", Tr.N("Mushroom Omelette"))
		},
		["cmok"] = new Gift[1]
		{
			new Gift("MoltenCore", Tr.N("Molten Core"), 5)
		},
		["grelka"] = new Gift[1]
		{
			new Gift("FlametalOreNew", Tr.N("Flametal Ore"), 10)
		},
		["spalony_zenek"] = new Gift[1]
		{
			new Gift("SaddleAsksvin", Tr.N("Asksvin Saddle"))
		},
		["skjold_cinderborn"] = new Gift[1]
		{
			new Gift("SaddleMoose", Tr.N("Moose Saddle"))
		}
	};

	private static readonly object Sync = new object();

	private static readonly HashSet<string> Claimed = new HashSet<string>();

	private static readonly Dictionary<string, List<Gift>> PendingBundles = new Dictionary<string, List<Gift>>();

	private static bool loaded;

	private static string FilePath => StateFile.PathOf("ImmersiveTrader", "ImmersiveTrader-trust-gifts.txt");

	private static string PendingFilePath => StateFile.PathOf("ImmersiveTrader", "ImmersiveTrader-trust-pending.txt");

	private static List<Gift> Bundle(string trader)
	{
		List<Gift> list = new List<Gift>
		{
			new Gift(EnhancementScrollItems.PrefabName("rested"), Tr.T("Scroll of Rested"))
		};
		TraderShopRegistry.ScrollOffer.TryGetValue(trader, out string sold);
		List<string> list2 = EnhancementScrollItems.RegisteredIds.Where((string text) => text != "rested" && text != "nokidding" && text != sold).ToList();
		if (list2.Count > 0)
		{
			string id = list2[UnityEngine.Random.Range(0, list2.Count)];
			list.Add(new Gift(EnhancementScrollItems.PrefabName(id), "Scroll of " + EnhancementStatusRegistry.DisplayName(id)));
		}
		if (Gifts.TryGetValue(trader, out Gift[] value))
		{
			list.AddRange(value);
		}
		return list;
	}

	internal static void Reload()
	{
		lock (Sync)
		{
			Claimed.Clear();
			PendingBundles.Clear();
			loaded = false;
		}
	}

	private static void Load()
	{
		if (loaded)
		{
			return;
		}
		string[] array = StateFile.ReadLines(FilePath);
		foreach (string text in array)
		{
			if (!string.IsNullOrWhiteSpace(text))
			{
				Claimed.Add(text.Trim());
			}
		}
		array = StateFile.ReadLines(PendingFilePath);
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split('\t');
			if (array2.Length < 2)
			{
				continue;
			}
			List<Gift> list = new List<Gift>();
			for (int j = 1; j + 1 < array2.Length; j += 2)
			{
				if (int.TryParse(array2[j + 1], out var result) && result > 0)
				{
					list.Add(new Gift(array2[j], array2[j], result));
				}
			}
			if (list.Count > 0)
			{
				PendingBundles[array2[0]] = list;
			}
		}
		loaded = true;
	}

	private static bool IsClaimed(long playerId, string trader)
	{
		return TraderReputation.RewardIdentities(playerId, trader).Any((string id) => Claimed.Contains(id + "|trust-gift-v4"));
	}

	internal static bool CanClaimAuthoritative(long playerId, string trader)
	{
		MultiplayerAuthority.RequireServer("trusted reward eligibility");
		if (TraderReputation.GetLevel(playerId, trader) < 5 || !Gifts.ContainsKey(trader))
		{
			return false;
		}
		TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == trader);
		if (traderDefinition == null || !ProgressionGate.CanAccessTrader(playerId, traderDefinition))
		{
			return false;
		}
		lock (Sync)
		{
			Load();
			return !IsClaimed(playerId, trader);
		}
	}

	internal static bool ClaimedAuthoritative(long playerId, string trader)
	{
		lock (Sync)
		{
			Load();
			return IsClaimed(playerId, trader);
		}
	}

	internal static List<Gift> ResolveBundleAuthoritative(long playerId, string trader)
	{
		MultiplayerAuthority.RequireServer("trusted reward bundle resolution");
		if (!CanClaimAuthoritative(playerId, trader))
		{
			return new List<Gift>();
		}
		lock (Sync)
		{
			string text = TraderReputation.RewardIdentity(playerId, trader) + "|trust-gift-v4";
			if (PendingBundles.TryGetValue(text, out List<Gift> value))
			{
				return new List<Gift>(value);
			}
			List<Gift> list = Bundle(trader);
			PendingBundles[text] = list;
			List<string> list2 = new List<string> { text };
			foreach (Gift item in list)
			{
				list2.Add(item.Prefab);
				list2.Add(item.Quantity.ToString());
			}
			StateFile.Append(PendingFilePath, string.Join("\t", list2));
			return new List<Gift>(list);
		}
	}

	internal static bool MarkClaimedAuthoritative(long playerId, string trader)
	{
		MultiplayerAuthority.RequireServer("trusted reward claim");
		lock (Sync)
		{
			Load();
			string text = TraderReputation.RewardIdentity(playerId, trader) + "|trust-gift-v4";
			if (Claimed.Contains(text) || IsClaimed(playerId, trader))
			{
				return false;
			}
			StateFile.Append(FilePath, text);
			Claimed.Add(text);
			PendingBundles.Remove(text);
			RewritePending();
			return true;
		}
	}

	internal static bool CanClaimAuthoritative(Player player, string trader)
	{
		return CanClaimAuthoritative(player.GetPlayerID(), trader);
	}

	internal static List<Gift> ResolveBundleAuthoritative(Player player, string trader)
	{
		return ResolveBundleAuthoritative(player.GetPlayerID(), trader);
	}

	internal static bool MarkClaimedAuthoritative(Player player, string trader)
	{
		return MarkClaimedAuthoritative(player.GetPlayerID(), trader);
	}

	private static void RewritePending()
	{
		List<string> list = new List<string>();
		foreach (KeyValuePair<string, List<Gift>> pendingBundle in PendingBundles)
		{
			List<string> list2 = new List<string> { pendingBundle.Key };
			foreach (Gift item in pendingBundle.Value)
			{
				list2.Add(item.Prefab);
				list2.Add(item.Quantity.ToString());
			}
			list.Add(string.Join("\t", list2));
		}
		StateFile.Rewrite(PendingFilePath, list);
	}

	public static void TryGrant(Player player, string trader)
	{
		if (!MultiplayerAuthority.CanMutatePersistentState())
		{
			MultiplayerNetwork.RequestTrustReward(player, trader);
		}
		else
		{
			if (TraderReputation.GetLevel(player, trader) < 5 || !Gifts.ContainsKey(trader))
			{
				return;
			}
			TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == trader);
			if (traderDefinition == null || !ProgressionGate.CanAccessTrader(player, traderDefinition))
			{
				return;
			}
			lock (Sync)
			{
				Load();
				string text = TraderReputation.RewardIdentity(player, trader) + "|trust-gift-v4";
				if (Claimed.Contains(text) || IsClaimed(player.GetPlayerID(), trader))
				{
					return;
				}
				List<Gift> list = Bundle(trader);
				List<(Gift, GameObject, int)> list2 = new List<(Gift, GameObject, int)>();
				int num = 0;
				foreach (Gift item4 in list)
				{
					GameObject gameObject = ObjectDB.instance?.GetItemPrefab(item4.Prefab);
					if (gameObject == null)
					{
						Plugin.Log.LogWarning("Trust gift item missing for " + trader + ": " + item4.Prefab);
						continue;
					}
					int num2 = Math.Max(1, gameObject.GetComponent<ItemDrop>().m_itemData.m_shared.m_maxStackSize);
					num += (item4.Quantity + num2 - 1) / num2;
					list2.Add((item4, gameObject, num2));
				}
				if (list2.Count == 0)
				{
					return;
				}
				Inventory inventory = player.GetInventory();
				if (inventory.GetEmptySlots() < num)
				{
					player.Message(MessageHud.MessageType.Center, traderDefinition.Name + ": " + RefusalReason.GiftNoRoom(num));
					return;
				}
				List<(string, int)> list3 = new List<(string, int)>();
				bool flag = false;
				foreach (var item5 in list2)
				{
					Gift item = item5.Item1;
					GameObject item2 = item5.Item2;
					int item3 = item5.Item3;
					int num3 = item.Quantity;
					string name = item2.GetComponent<ItemDrop>().m_itemData.m_shared.m_name;
					while (num3 > 0)
					{
						int num4 = Math.Min(num3, item3);
						if (!inventory.AddItem(item2, num4))
						{
							flag = true;
							break;
						}
						num3 -= num4;
						list3.Add((name, num4));
					}
					if (flag)
					{
						break;
					}
				}
				if (flag)
				{
					foreach (var (name2, amount) in list3)
					{
						inventory.RemoveItem(name2, amount);
					}
					player.Message(MessageHud.MessageType.Center, traderDefinition.Name + ": My gift won't fit in your pack. Make room and come see me again.");
					return;
				}
				try
				{
					StateFile.Append(FilePath, text);
					Claimed.Add(text);
					string text2 = string.Join(", ", list2.Select(((Gift gift, GameObject prefab, int stack) r) => $"{r.gift.Quantity} x {Tr.T(r.gift.Name)}"));
					player.Message(MessageHud.MessageType.Center, traderDefinition.Name + ": " + RefusalReason.GiftGiven(text2));
					Plugin.Log.LogInfo("Trust gift granted by " + trader + ": " + text2);
				}
				catch (Exception arg)
				{
					Plugin.Log.LogError($"Could not record trust gift for {trader}: {arg}");
					foreach (var (name3, amount2) in list3)
					{
						inventory.RemoveItem(name3, amount2);
					}
					player.Message(MessageHud.MessageType.Center, Tr.T("Trusted reward could not be saved; reopen this trader's shop later."));
				}
			}
		}
	}
}
