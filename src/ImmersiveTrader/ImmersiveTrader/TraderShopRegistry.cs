using System.Collections.Generic;
using System.Linq;
using ImmersiveTrader.Models;

namespace ImmersiveTrader;

public static class TraderShopRegistry
{
	public static readonly IReadOnlyDictionary<string, string> ScrollOffer = new Dictionary<string, string>
	{
		["midka"] = "vitality",
		["troldad"] = "embers",
		["grimvald"] = "spirit",
		["rudy_warg"] = "embers",
		["mokra_dzika"] = "hunter",
		["encek"] = "pathfinder",
		["hrothgar"] = "storm",
		["ylva_frost"] = "wanderer",
		["bjarki_goldtooth"] = "venom",
		["ragnar_turnipson"] = "burden",
		["cmok"] = "frost",
		["grelka"] = "focus",
		["spalony_zenek"] = "storm",
		["skjold_cinderborn"] = "hunter"
	};

	public static readonly IReadOnlyList<TraderOfferDefinition> BaseOffers = Build();

	private static IReadOnlyList<TraderOfferDefinition>? _custom;

	private static IReadOnlyList<TraderOfferDefinition>? _all;

	private static IReadOnlyDictionary<string, int>? _prices;

	public static double ScrollCooldownDays => ActivitySettings.ScrollPurchaseCooldown.Value;

	public static IReadOnlyList<TraderOfferDefinition> Offers
	{
		get
		{
			IReadOnlyList<TraderOfferDefinition> active = CustomStock.Active;
			IReadOnlyDictionary<string, int> prices = CustomPrices.Active;
			if (_all == null || active != _custom || prices != _prices)
			{
				_custom = active;
				_prices = prices;
				IReadOnlyList<TraderOfferDefinition> readOnlyList2;
				if (prices.Count != 0)
				{
					IReadOnlyList<TraderOfferDefinition> readOnlyList = BaseOffers.Select((TraderOfferDefinition o) => (!prices.TryGetValue(CustomPrices.KeyOf(o.TraderId, o.ItemPrefab), out var value)) ? o : (o with
					{
						Price = value
					})).ToList();
					readOnlyList2 = readOnlyList;
				}
				else
				{
					readOnlyList2 = BaseOffers;
				}
				IReadOnlyList<TraderOfferDefinition> readOnlyList3 = readOnlyList2;
				IReadOnlyList<TraderOfferDefinition> all;
				if (active.Count != 0)
				{
					IReadOnlyList<TraderOfferDefinition> readOnlyList = readOnlyList3.Concat(active).ToList();
					all = readOnlyList;
				}
				else
				{
					all = readOnlyList3;
				}
				_all = all;
			}
			return _all;
		}
	}

	public static void Validate()
	{
		List<string> list = new List<string>();
		foreach (TraderOfferDefinition baseOffer in BaseOffers)
		{
			if (ObjectDB.instance.GetItemPrefab(baseOffer.ItemPrefab) == null)
			{
				list.Add("offer " + baseOffer.TraderId + ":" + baseOffer.ItemPrefab);
			}
		}
		foreach (KeyValuePair<string, TraderTrustReward.Gift[]> gift2 in TraderTrustReward.Gifts)
		{
			TraderTrustReward.Gift[] value = gift2.Value;
			foreach (TraderTrustReward.Gift gift in value)
			{
				if (ObjectDB.instance.GetItemPrefab(gift.Prefab) == null)
				{
					list.Add("gift " + gift2.Key + ":" + gift.Prefab);
				}
			}
		}
		if (list.Count == 0)
		{
			Plugin.Log.LogDebug($"Trader stock ready: {Offers.Count} offers, all prefabs found.");
		}
		else
		{
			Plugin.Log.LogWarning("Trader stock prefabs missing: " + string.Join(", ", list));
		}
	}

	private static List<TraderOfferDefinition> Build()
	{
		List<TraderOfferDefinition> list = new List<TraderOfferDefinition>
		{
			new TraderOfferDefinition("midka", "MeadHealthMinor", 70, 1, 0, Tr.T("Minor Healing Mead")),
			new TraderOfferDefinition("midka", "Honey", 30, 1, 0, Tr.T("Honey")),
			new TraderOfferDefinition("midka", "Dandelion", 20, 1, 0, Tr.T("Dandelion"), 2),
			new TraderOfferDefinition("midka", "Feathers", 40, 1, 0, Tr.T("Feathers"), 3),
			new TraderOfferDefinition("midka", "HardAntler", 500, 1, 0, Tr.T("Hard Antler"), 4),
			new TraderOfferDefinition("midka", EnhancementScrollItems.PrefabName("vitality"), 500, 1, 0, Tr.T("Scroll of Vitality"), 5),
			new TraderOfferDefinition("troldad", "LeatherScraps", 20, 1, 0, Tr.T("Leather Scraps")),
			new TraderOfferDefinition("troldad", "DeerHide", 30, 1, 0, Tr.T("Deer Hide"), 2),
			new TraderOfferDefinition("troldad", "NeckTail", 24, 1, 0, Tr.T("Neck Tail"), 3),
			new TraderOfferDefinition("troldad", "FineWood", 100, 1, 0, Tr.T("Fine Wood"), 4),
			new TraderOfferDefinition("troldad", EnhancementScrollItems.PrefabName("embers"), 500, 1, 0, Tr.T("Scroll of Embers"), 5),
			new TraderOfferDefinition("grimvald", "GreydwarfEye", 24, 1, 1, Tr.T("Greydwarf Eye")),
			new TraderOfferDefinition("grimvald", "Thistle", 40, 1, 1, Tr.T("Thistle"), 2),
			new TraderOfferDefinition("grimvald", "TrophyBjorn", 200, 1, 1, Tr.T("Bear Trophy"), 3),
			new TraderOfferDefinition("grimvald", "Bronze", 650, 1, 1, Tr.T("Bronze"), 4),
			new TraderOfferDefinition("grimvald", EnhancementScrollItems.PrefabName("spirit"), 580, 1, 1, Tr.T("Scroll of Spirit"), 5),
			new TraderOfferDefinition("rudy_warg", "TrollHide", 70, 1, 1, Tr.T("Troll Hide")),
			new TraderOfferDefinition("rudy_warg", "Blueberries", 24, 1, 1, Tr.T("Blueberries"), 2),
			new TraderOfferDefinition("rudy_warg", "BjornHide", 120, 1, 1, Tr.T("Bear Hide"), 3),
			new TraderOfferDefinition("rudy_warg", "Copper", 550, 1, 1, Tr.T("Copper"), 4),
			new TraderOfferDefinition("rudy_warg", EnhancementScrollItems.PrefabName("embers"), 580, 1, 1, Tr.T("Scroll of Embers"), 5),
			new TraderOfferDefinition("mokra_dzika", "Entrails", 40, 1, 2, Tr.T("Entrails")),
			new TraderOfferDefinition("mokra_dzika", "ArrowPoison", 140, 20, 2, Tr.T("Poison Arrows"), 2),
			new TraderOfferDefinition("mokra_dzika", "Root", 140, 1, 2, Tr.T("Root"), 3),
			new TraderOfferDefinition("mokra_dzika", "IronScrap", 650, 1, 2, Tr.T("Scrap Iron"), 4),
			new TraderOfferDefinition("mokra_dzika", EnhancementScrollItems.PrefabName("hunter"), 660, 1, 2, Tr.T("Scroll of Hunter"), 5),
			new TraderOfferDefinition("encek", "Guck", 100, 1, 2, Tr.T("Guck")),
			new TraderOfferDefinition("encek", "Bloodbag", 60, 1, 2, Tr.T("Bloodbag"), 2),
			new TraderOfferDefinition("encek", "Chain", 180, 1, 2, "Chain", 3),
			new TraderOfferDefinition("encek", "Iron", 750, 1, 2, Tr.T("Iron"), 4),
			new TraderOfferDefinition("encek", EnhancementScrollItems.PrefabName("pathfinder"), 660, 1, 2, Tr.T("Scroll of Pathfinder"), 5),
			new TraderOfferDefinition("hrothgar", "WolfPelt", 70, 1, 3, Tr.T("Wolf Pelt")),
			new TraderOfferDefinition("hrothgar", "WolfFang", 60, 1, 3, Tr.T("Wolf Fang"), 2),
			new TraderOfferDefinition("hrothgar", "TrophyWolf", 400, 1, 3, Tr.T("Wolf Trophy"), 3),
			new TraderOfferDefinition("hrothgar", "Silver", 850, 1, 3, Tr.T("Silver"), 4),
			new TraderOfferDefinition("hrothgar", EnhancementScrollItems.PrefabName("storm"), 750, 1, 3, Tr.T("Scroll of Storm"), 5),
			new TraderOfferDefinition("ylva_frost", "FreezeGland", 70, 1, 3, Tr.T("Freeze Gland")),
			new TraderOfferDefinition("ylva_frost", "WolfHairBundle", 60, 1, 3, Tr.T("Wolf Hair Bundle"), 2),
			new TraderOfferDefinition("ylva_frost", "Obsidian", 60, 1, 3, Tr.T("Obsidian"), 3),
			new TraderOfferDefinition("ylva_frost", "SilverOre", 750, 1, 3, Tr.T("Silver Ore"), 4),
			new TraderOfferDefinition("ylva_frost", EnhancementScrollItems.PrefabName("wanderer"), 750, 1, 3, Tr.T("Scroll of Wanderer"), 5),
			new TraderOfferDefinition("bjarki_goldtooth", "Needle", 80, 1, 4, Tr.T("Needle")),
			new TraderOfferDefinition("bjarki_goldtooth", "LoxPelt", 110, 1, 4, Tr.T("Lox Pelt"), 2),
			new TraderOfferDefinition("bjarki_goldtooth", "Tar", 80, 1, 4, Tr.T("Tar"), 3),
			new TraderOfferDefinition("bjarki_goldtooth", "BlackMetal", 950, 1, 4, Tr.T("Black Metal"), 4),
			new TraderOfferDefinition("bjarki_goldtooth", EnhancementScrollItems.PrefabName("venom"), 830, 1, 4, Tr.T("Scroll of Venom"), 5),
			new TraderOfferDefinition("ragnar_turnipson", "Cloudberry", 60, 1, 4, Tr.T("Cloudberries")),
			new TraderOfferDefinition("ragnar_turnipson", "ArrowNeedle", 200, 20, 4, Tr.T("Needle Arrows"), 2),
			new TraderOfferDefinition("ragnar_turnipson", "LoxMeat", 80, 1, 4, Tr.T("Lox Meat"), 3),
			new TraderOfferDefinition("ragnar_turnipson", "BlackMetalScrap", 850, 1, 4, Tr.T("Black Metal Scrap"), 4),
			new TraderOfferDefinition("ragnar_turnipson", EnhancementScrollItems.PrefabName("burden"), 830, 1, 4, Tr.T("Scroll of Burden"), 5),
			new TraderOfferDefinition("cmok", "Bilebag", 100, 1, 5, Tr.T("Bilebag")),
			new TraderOfferDefinition("cmok", "Carapace", 140, 1, 5, Tr.T("Carapace"), 2),
			new TraderOfferDefinition("cmok", "Mandible", 160, 1, 5, Tr.T("Mandible"), 3),
			new TraderOfferDefinition("cmok", "Softtissue", 950, 1, 5, Tr.T("Soft Tissue"), 4),
			new TraderOfferDefinition("cmok", EnhancementScrollItems.PrefabName("frost"), 920, 1, 5, Tr.T("Scroll of Frost"), 5),
			new TraderOfferDefinition("grelka", "MushroomJotunPuffs", 90, 1, 5, Tr.T("Jotun Puffs")),
			new TraderOfferDefinition("grelka", "MushroomMagecap", 100, 1, 5, Tr.T("Magecap"), 2),
			new TraderOfferDefinition("grelka", "RoyalJelly", 110, 1, 5, Tr.T("Royal Jelly"), 3),
			new TraderOfferDefinition("grelka", "Sap", 900, 1, 5, Tr.T("Sap"), 4),
			new TraderOfferDefinition("grelka", EnhancementScrollItems.PrefabName("focus"), 920, 1, 5, Tr.T("Scroll of Focus"), 5),
			new TraderOfferDefinition("spalony_zenek", "CharredBone", 110, 1, 6, Tr.T("Charred Bone")),
			new TraderOfferDefinition("spalony_zenek", "SulfurStone", 140, 1, 6, Tr.T("Sulfur"), 2),
			new TraderOfferDefinition("spalony_zenek", "MorgenSinew", 220, 1, 6, Tr.T("Morgen Sinew"), 3),
			new TraderOfferDefinition("spalony_zenek", "FlametalNew", 1000, 1, 6, Tr.T("Flametal"), 4),
			new TraderOfferDefinition("spalony_zenek", EnhancementScrollItems.PrefabName("storm"), 1000, 1, 6, Tr.T("Scroll of Storm"), 5),
			new TraderOfferDefinition("skjold_cinderborn", "VoltureEgg", 100, 1, 6, Tr.T("Volture Egg")),
			new TraderOfferDefinition("skjold_cinderborn", "AskHide", 150, 1, 6, Tr.T("Asksvin Hide"), 2),
			new TraderOfferDefinition("skjold_cinderborn", "CeramicPlate", 180, 1, 6, Tr.T("Ceramic Plate"), 3),
			new TraderOfferDefinition("skjold_cinderborn", "MoltenCore", 3000, 1, 6, Tr.T("Molten Core"), 4),
			new TraderOfferDefinition("skjold_cinderborn", EnhancementScrollItems.PrefabName("hunter"), 1000, 1, 6, Tr.T("Scroll of Hunter"), 5),
			new TraderOfferDefinition("troldad", EnhancementScrollItems.PrefabName("lumberjack"), 500, 1, 0, Tr.T("Scroll of Lumberjack"), 5),
			new TraderOfferDefinition("troldad", EnhancementScrollItems.PrefabName("nokidding"), 500, 1, 0, Tr.T("It ain't funny"), 5),
			new TraderOfferDefinition("grimvald", EnhancementScrollItems.PrefabName("miner"), 580, 1, 1, Tr.T("Scroll of Miner"), 5),
			new TraderOfferDefinition("encek", EnhancementScrollItems.PrefabName("craftsman"), 660, 1, 2, Tr.T("Scroll of Craftsman"), 5),
			new TraderOfferDefinition("hrothgar", EnhancementScrollItems.PrefabName("miner"), 750, 1, 3, Tr.T("Scroll of Miner"), 5),
			new TraderOfferDefinition("ragnar_turnipson", EnhancementScrollItems.PrefabName("lumberjack"), 830, 1, 4, Tr.T("Scroll of Lumberjack"), 5),
			new TraderOfferDefinition("cmok", EnhancementScrollItems.PrefabName("craftsman"), 920, 1, 5, Tr.T("Scroll of Craftsman"), 5),
			new TraderOfferDefinition("grelka", EnhancementScrollItems.PrefabName("craftsman"), 920, 1, 5, Tr.T("Scroll of Craftsman"), 5),
			new TraderOfferDefinition("spalony_zenek", EnhancementScrollItems.PrefabName("lumberjack"), 1000, 1, 6, Tr.T("Scroll of Lumberjack"), 5),
			new TraderOfferDefinition("skjold_cinderborn", EnhancementScrollItems.PrefabName("miner"), 1000, 1, 6, Tr.T("Scroll of Miner"), 5),
			new TraderOfferDefinition("encek", EnhancementScrollItems.PrefabName("embers"), 660, 1, 2, Tr.T("Scroll of Embers"), 5),
			new TraderOfferDefinition("grelka", EnhancementScrollItems.PrefabName("storm"), 920, 1, 5, Tr.T("Scroll of Storm"), 5)
		};
		Idols("midka", "troldad", 0, Tr.T("Wooden"), 50);
		Idols("grimvald", "rudy_warg", 1, Tr.T("Bronze"), 200);
		Idols("mokra_dzika", "encek", 2, Tr.T("Iron"), 500);
		Idols("hrothgar", "ylva_frost", 3, Tr.T("Silver"), 800);
		Idols("bjarki_goldtooth", "ragnar_turnipson", 4, Tr.T("Black Metal"), 1000);
		Idols("cmok", "grelka", 5, Tr.T("Black Marble"), 1250);
		Idols("spalony_zenek", "skjold_cinderborn", 6, Tr.T("Flametal"), 1500);
		int[] attackPrice = new int[7] { 500, 580, 660, 750, 830, 920, 1000 };
		Ward("midka", 0, "ward_pierce");
		Ward("troldad", 0, "ward_lightning");
		Ward("grimvald", 1, "ward_blunt");
		Ward("rudy_warg", 1, "ward_slash");
		Ward("mokra_dzika", 2, "ward_poison");
		Ward("encek", 2, "ward_spirit");
		Ward("hrothgar", 3, "ward_frost");
		Ward("ylva_frost", 3, "ward_fall");
		Ward("bjarki_goldtooth", 4, "ward_pierce");
		Ward("ragnar_turnipson", 4, "ward_poison");
		Ward("cmok", 5, "ward_blunt");
		Ward("grelka", 5, "ward_fire");
		Ward("spalony_zenek", 6, "ward_fire");
		Ward("skjold_cinderborn", 6, "ward_slash");
		Mieteg(1, new string[4] { "lumberjack", "wanderer", "pathfinder", "nokidding" });
		Mieteg(2, new string[4] { "miner", "craftsman", "hunter", "embers" });
		Mieteg(3, new string[3] { "vitality", "focus", "burden" });
		Mieteg(4, new string[3] { "endurance", "frost", "venom" });
		Mieteg(5, new string[3] { "rested", "storm", "spirit" });
		MietegWards(3, new string[3] { "ward_slash", "ward_pierce", "ward_blunt" });
		MietegWards(4, new string[3] { "ward_fire", "ward_frost", "ward_lightning" });
		MietegWards(5, new string[3] { "ward_poison", "ward_spirit", "ward_fall" });
		(string, int)[] array = new (string, int)[14]
		{
			("midka", 0),
			("troldad", 0),
			("grimvald", 1),
			("rudy_warg", 1),
			("mokra_dzika", 2),
			("encek", 2),
			("hrothgar", 3),
			("ylva_frost", 3),
			("bjarki_goldtooth", 4),
			("ragnar_turnipson", 4),
			("cmok", 5),
			("grelka", 5),
			("spalony_zenek", 6),
			("skjold_cinderborn", 6)
		};
		ShipUpgrades.AddOffers(list);
		(string, int)[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			var (traderId, requiredTier) = array2[i];
			list.Add(new TraderOfferDefinition(traderId, ShellItems.PrefabName("shell_reef"), 500, 3, requiredTier, "Reef-Crusted Shell", 3));
			list.Add(new TraderOfferDefinition(traderId, ShellItems.PrefabName("shell_deep"), 850, 3, requiredTier, "Deep Sea Shell", 4));
			list.Add(new TraderOfferDefinition(traderId, ShellItems.PrefabName("shell_pearl"), 1000, 3, requiredTier, "Pearl-Bearing Shell", 5));
		}
		return list;
		void Idols(string battleTrader, string protectionTrader, int tier, string material, int price)
		{
			list.Add(new TraderOfferDefinition(battleTrader, $"Upgrader{tier}Weapon", price, 1, tier, Tr.F("{0} Battle Idol", material), 2));
			list.Add(new TraderOfferDefinition(protectionTrader, $"Upgrader{tier}Armor", price, 1, tier, Tr.F("{0} Protection Idol", material), 2));
		}
		void Mieteg(int level, params string[] ids)
		{
			foreach (string id in ids)
			{
				list.Add(new TraderOfferDefinition("legendary_mieteg", EnhancementScrollItems.PrefabName(id), 500, 1, 0, "Scroll of " + EnhancementStatusRegistry.DisplayName(id), level));
			}
		}
		void MietegWards(int level, params string[] ids)
		{
			foreach (string id in ids)
			{
				list.Add(new TraderOfferDefinition("legendary_mieteg", EnhancementScrollItems.PrefabName(id), 650, 1, 0, "Scroll of " + EnhancementStatusRegistry.DisplayName(id), level));
			}
		}
		void Ward(string trader, int tier, string ward)
		{
			list.Add(new TraderOfferDefinition(trader, EnhancementScrollItems.PrefabName(ward), attackPrice[tier] + 150, 1, tier, "Scroll of " + EnhancementStatusRegistry.DisplayName(ward), 4));
		}
	}
}
