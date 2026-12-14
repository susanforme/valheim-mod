// Meldurson LetMeTameYou 0.1.1, with the pack's three-minute taming preset.
using System.Collections.Generic;

namespace AllInOne.Domestication;

internal sealed partial class TameRules
{
	private static Dictionary<string,TameRules> Defaults()
	{
		var rules = new Dictionary<string,TameRules>();
		void Add(string names, TameRules defaults)
		{
			foreach (string name in Split(names))
			{
				var rule = (TameRules)defaults.MemberwiseClone();
				rule.PrefabName = name;
				rules.Add(name,rule);
			}
		}

		Add("Deer", new TameRules
		{
			pregnancyDuration = 90, growTime = 2100, maxCreatures = 7,
			consumeItems = "Raspberry,Blueberries,Carrot,Turnip,Mushroom,Cloudberry,OnionSoup,Onion",
			consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f, offspringName = "Fawn",
		});
		Add("Boar", new TameRules
		{
			pregnancyDuration = 90, growTime = 2100, maxCreatures = 7,
			consumeItems = "Raspberry,Blueberries,Carrot,Turnip,Mushroom,Cloudberry,OnionSoup,Onion",
			consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f,
		});
		Add("Greyling", new TameRules
		{
			pregnancyDuration = 90, growTime = 2100, maxCreatures = 7,
			consumeItems = "SerpentMeatCooked,NeckTailGrilled,CookedMeat,CookedLoxMeat,Bread,Raspberry,Blueberries,Carrot,Turnip,Mushroom,Cloudberry,Honey,Mushroom,MushroomYellow,MushroomBlue,MinceMeatSauce,DeerStew,CookedDeerMeat,BoarJerky,BlackSoup,WolfMeatSkewer,WolfJerky,CookedWolfMeat,OnionSoup,Onion,CookedHareMeat",
			consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f,
		});
		Add("Neck", new TameRules
		{
			pregnancyDuration = 90, growTime = 2100, maxCreatures = 7, consumeRange = 1.4f, consumeSearchRange = 15,
			size = 1.5f,
			consumeItems = "SerpentMeat,FishRaw,Bread,Raspberry,Blueberries,Cloudberry,Carrot,Mushroom,MushroomYellow,MushroomBlue,Turnip",
			egg = "drake(1200:#00FF00:0.3)",
		});
		Add("Bat", new TameRules
		{
			pregnancyDuration = 90, growTime = 2100, maxCreatures = 7,
			consumeItems = "Raspberry,Blueberries,Carrot,Turnip,Mushroom,Cloudberry,OnionSoup,Onion",
			consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f,
		});
		Add("Greydwarf", new TameRules
		{
			pregnancyDuration = 100, growTime = 2300, maxCreatures = 7,
			consumeItems = "SerpentMeatCooked,NeckTailGrilled,CookedMeat,CookedLoxMeat,Bread,Raspberry,Blueberries,Carrot,Turnip,Mushroom,Cloudberry,Honey,Mushroom,MushroomYellow,MushroomBlue,MinceMeatSauce,DeerStew,CookedDeerMeat,BoarJerky,BlackSoup,WolfMeatSkewer,WolfJerky,CookedWolfMeat,OnionSoup,Onion,CookedHareMeat",
			consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f,
		});
		Add("Skeleton", new TameRules
		{
			pregnancyDuration = 100, growTime = 2300, maxCreatures = 7,
			consumeItems = "SerpentMeat,RawMeat,NeckTail,FishRaw,LoxMeat,DeerMeat,WolfMeat,HareMeat",
			consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f, specialGroup = "skeleton",
		});
		Add("Surtling", new TameRules
		{
			pregnancyDuration = 100, growTime = 2300, maxCreatures = 7, consumeRange = 1.4f, consumeSearchRange = 15,
			size = 1.5f, consumeItems = "Coal,ElderBark",
		});
		Add("Blob", new TameRules
		{
			pregnancyDuration = 110, growTime = 2600, maxCreatures = 7,
			consumeItems = "SerpentMeat,RawMeat,NeckTail,FishRaw,LoxMeat,DeerMeat,WolfMeat,HareMeat",
			consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f,
		});
		Add("Draugr", new TameRules
		{
			pregnancyDuration = 110, growTime = 2600, maxCreatures = 7,
			consumeItems = "SerpentMeat,RawMeat,NeckTail,FishRaw,LoxMeat,DeerMeat,WolfMeat,HareMeat",
			consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f,
		});
		Add("Ghost", new TameRules
		{
			pregnancyDuration = 110, growTime = 2600, maxCreatures = 7,
			consumeItems = "SerpentMeat,RawMeat,NeckTail,FishRaw,LoxMeat,DeerMeat,WolfMeat,HareMeat",
			consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f,
		});
		Add("Wraith", new TameRules
		{
			pregnancyDuration = 110, growTime = 2600, maxCreatures = 7,
			consumeItems = "SerpentMeat,RawMeat,NeckTail,FishRaw,LoxMeat,DeerMeat,WolfMeat,HareMeat",
			consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f,
		});
		Add("Skeleton_Poison", new TameRules
		{
			pregnancyDuration = 110, growTime = 2600, maxCreatures = 7,
			consumeItems = "SerpentMeat,RawMeat,NeckTail,FishRaw,LoxMeat,DeerMeat,WolfMeat,HareMeat",
			consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f, specialGroup = "skeleton",
		});
		Add("Greydwarf_Shaman", new TameRules
		{
			pregnancyDuration = 110, growTime = 2600, maxCreatures = 7,
			consumeItems = "SerpentMeatCooked,NeckTailGrilled,CookedMeat,CookedLoxMeat,Bread,Raspberry,Blueberries,Carrot,Turnip,Mushroom,Cloudberry,Honey,Mushroom,MushroomYellow,MushroomBlue,MinceMeatSauce,DeerStew,CookedDeerMeat,BoarJerky,BlackSoup,WolfMeatSkewer,WolfJerky,CookedWolfMeat,OnionSoup,Onion,CookedHareMeat",
			consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f,
		});
		Add("Leech", new TameRules
		{
			pregnancyDuration = 110, growTime = 2600, maxCreatures = 7, consumeRange = 1.4f, consumeSearchRange = 15,
			size = 1.5f,
			consumeItems = "Bloodbag,SerpentMeat,RawMeat,NeckTail,FishRaw,LoxMeat,DeerMeat,WolfMeat,HareMeat",
			egg = "chicken(1200:#B10000:1.5)",
		});
		Add("Serpent", new TameRules
		{
			pregnancyDuration = 110, growTime = 2600, maxCreatures = 7,
			consumeItems = "SerpentMeat,RawMeat,NeckTail,FishRaw,LoxMeat,DeerMeat,WolfMeat,HareMeat",
			consumeRange = 2.2f, consumeSearchRange = 20, size = 2.1f, egg = "drake(1500:#00B1B1:0.7)",
		});
		Add("Bjorn", new TameRules
		{
			pregnancyDuration = 110, growTime = 2600, maxCreatures = 7,
			consumeItems = "SerpentMeat,RawMeat,NeckTail,FishRaw,LoxMeat,DeerMeat,WolfMeat,HareMeat",
			consumeRange = 2.2f, consumeSearchRange = 20, size = 2.1f,
		});
		Add("BlobElite", new TameRules
		{
			pregnancyDuration = 110, growTime = 2600, maxCreatures = 6,
			consumeItems = "SerpentMeat,RawMeat,NeckTail,FishRaw,LoxMeat,DeerMeat,WolfMeat,HareMeat",
			consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f,
		});
		Add("Greydwarf_Elite", new TameRules
		{
			pregnancyDuration = 110, growTime = 2600, maxCreatures = 6,
			consumeItems = "SerpentMeatCooked,NeckTailGrilled,CookedMeat,CookedLoxMeat,Bread,Raspberry,Blueberries,Carrot,Turnip,Mushroom,Cloudberry,Honey,Mushroom,MushroomYellow,MushroomBlue,MinceMeatSauce,DeerStew,CookedDeerMeat,BoarJerky,BlackSoup,WolfMeatSkewer,WolfJerky,CookedWolfMeat,OnionSoup,Onion,CookedHareMeat",
			consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f,
		});
		Add("Deathsquito", new TameRules
		{
			pregnancyDuration = 80, growTime = 400, maxCreatures = 15, consumeRange = 1, consumeSearchRange = 12,
			size = 1.2f, consumeItems = "Bloodbag,SerpentMeat,RawMeat,NeckTail,FishRaw,DeerMeat,WolfMeat,HareMeat",
			egg = "chicken(800:#D8DF00:0.6)",
		});
		Add("Draugr_Elite", new TameRules
		{
			pregnancyDuration = 120, growTime = 2900, maxCreatures = 7,
			consumeItems = "SerpentMeat,RawMeat,NeckTail,FishRaw,LoxMeat,DeerMeat,WolfMeat,HareMeat",
			consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f,
		});
		Add("Abomination", new TameRules
		{
			pregnancyDuration = 200, growTime = 4000, maxCreatures = 4,
			consumeItems = "SerpentMeat,RawMeat,NeckTail,FishRaw,LoxMeat,DeerMeat,WolfMeat,HareMeat",
			consumeRange = 4, consumeSearchRange = 30, size = 3,
		});
		Add("Fenring", new TameRules
		{
			pregnancyDuration = 120, growTime = 2900, maxCreatures = 7,
			consumeItems = "SerpentMeat,RawMeat,NeckTail,FishRaw,LoxMeat,DeerMeat,WolfMeat,HareMeat",
			consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f, offspringName = "Fenring_Pup",
		});
		Add("Goblin", new TameRules
		{
			pregnancyDuration = 120, growTime = 2900, maxCreatures = 7,
			consumeItems = "SerpentMeatCooked,CookedLoxMeat,BloodPudding,FishWraps,LoxPie,TurnipStew,SerpentStew,BlackSoup,WolfMeatSkewer,WolfJerky,CookedWolfMeat,CookedHareMeat",
			hostileToSelf = true, consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f,
		});
		Add("Hatchling", new TameRules
		{
			pregnancyDuration = 120, growTime = 2900, maxCreatures = 7,
			consumeItems = "CookedMeat,CookedLoxMeat,Sausages,NeckTailGrilled,SerpentMeatCooked,FishCooked,CookedDeerMeat,BoarJerky,WolfJerky,CookedWolfMeat,CookedHareMeat",
			consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f,
		});
		Add("Wolf", new TameRules
		{
			pregnancyChance = 0.33f, consumeItems = "RawMeat,DeerMeat,LoxMeat,NeckTail,FishRaw,ChickenMeat,Sausages",
			consumeRange = 1.4f, maxCreatures = 4, pregnancyDuration = 60, growTime = 3000,
		});
		Add("Troll", new TameRules
		{
			pregnancyDuration = 200, growTime = 4000, maxCreatures = 4, consumeRange = 4, consumeSearchRange = 30,
			size = 2.5f,
			consumeItems = "SerpentMeat,RawMeat,NeckTail,FishRaw,LoxMeat,Sausages,CookedMeat,CookedLoxMeat,Sausages,NeckTailGrilled,SerpentMeatCooked,Honey,DeerMeat,WolfMeat,CookedDeerMeat,BoarJerky,WolfJerky,CookedWolfMeat,CookedHareMeat",
		});
		Add("BlobTar", new TameRules
		{
			pregnancyDuration = 130, growTime = 3100, maxCreatures = 6,
			consumeItems = "SerpentMeat,RawMeat,NeckTail,FishRaw,LoxMeat,DeerMeat,WolfMeat,HareMeat",
			consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f,
		});
		Add("Ulv", new TameRules
		{
			pregnancyDuration = 130, growTime = 3100, maxCreatures = 6,
			consumeItems = "SerpentMeat,RawMeat,NeckTail,FishRaw,LoxMeat,DeerMeat,WolfMeat,HareMeat",
			consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f, offspringName = "Ulv_Pup",
		});
		Add("Unbjorn", new TameRules
		{
			pregnancyDuration = 130, growTime = 3100, maxCreatures = 6,
			consumeItems = "SerpentMeat,RawMeat,NeckTail,FishRaw,LoxMeat,DeerMeat,WolfMeat,HareMeat",
			consumeRange = 2.2f, consumeSearchRange = 20, size = 2.1f,
		});
		Add("Fenring_Cultist", new TameRules
		{
			pregnancyDuration = 130, growTime = 3100, maxCreatures = 6,
			consumeItems = "SerpentMeat,RawMeat,NeckTail,FishRaw,LoxMeat,DeerMeat,WolfMeat,HareMeat",
			consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f,
		});
		Add("GoblinBrute", new TameRules
		{
			pregnancyDuration = 130, growTime = 3100, maxCreatures = 6,
			consumeItems = "SerpentMeatCooked,CookedLoxMeat,BloodPudding,FishWraps,LoxPie,TurnipStew,SerpentStew,BlackSoup,WolfMeatSkewer,WolfJerky,CookedWolfMeat,CookedHareMeat",
			hostileToSelf = true, consumeRange = 2.2f, consumeSearchRange = 20, size = 2.1f,
		});
		Add("GoblinShaman", new TameRules
		{
			pregnancyDuration = 130, growTime = 3100, maxCreatures = 6,
			consumeItems = "SerpentMeatCooked,CookedLoxMeat,BloodPudding,FishWraps,LoxPie,TurnipStew,SerpentStew,BlackSoup,WolfMeatSkewer,WolfJerky,CookedWolfMeat,CookedHareMeat",
			hostileToSelf = true, consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f,
		});
		Add("StoneGolem", new TameRules
		{
			pregnancyDuration = 200, growTime = 4000, maxCreatures = 4, consumeRange = 4, consumeSearchRange = 30,
			size = 2.3f, consumeItems = "CopperOre,IronOre,SilverOre,TinOre,Ruby",
		});
		Add("Dverger", new TameRules
		{
			consumeItems = "MushroomOmelette,MisthareSupreme,FishAndBread,HoneyGlazedChicken,MeatPlatter,Salad",
			pregnancyDuration = 140, growTime = 3300, maxCreatures = 5, consumeRange = 1.4f, consumeSearchRange = 15,
			size = 1.5f, trade = "BlackCore:10,FishAndBread:5",
		});
		Add("DvergerMage,DvergerMageFire,DvergerMageIce,DvergerMageSupport,DvergerAshlands,DvergerDeepNorth", new TameRules
		{
			consumeItems = "MagicallyStuffedShroom,YggdrasilPorridge,SeekerAspic", pregnancyDuration = 140,
			growTime = 3300, maxCreatures = 5, consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f,
			trade = "BlackCore:10,FishAndBread:5",
		});
		Add("Seeker", new TameRules
		{
			pregnancyDuration = 140, growTime = 1800, maxCreatures = 6, consumeRange = 1.4f, consumeSearchRange = 15,
			size = 1.5f, consumeItems = "Sap,HareMeat,CookedHareMeat,ChickenMeat,CookedChickenMeat,RoyalJelly",
			egg = "drake(1600:#AE00A9:0.6)",
		});
		Add("SeekerBrute", new TameRules
		{
			pregnancyDuration = 180, growTime = 1800, maxCreatures = 6, consumeRange = 2.2f, consumeSearchRange = 20,
			size = 2.1f, consumeItems = "Sap,HareMeat,CookedHareMeat,ChickenMeat,CookedChickenMeat,RoyalJelly",
			egg = "drake(1800:#7D0079:0.8)",
		});
		Add("Tick", new TameRules
		{
			consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f, pregnancyDuration = 150, maxCreatures = 10,
			consumeItems = "BugMeat,CookedBugMeat,HareMeat,CookedHareMeat,Bloodbag,Entrails",
			egg = "chicken(1400:#E38600:3)", growTime = 1000,
		});
		Add("Gjall", new TameRules
		{
			pregnancyDuration = 200, growTime = 2400, maxCreatures = 4, consumeRange = 4, consumeSearchRange = 30,
			size = 2.3f, egg = "chicken(3500:#2C0800:6)",
			consumeItems = "BugMeat,CookedBugMeat,HareMeat,CookedHareMeat,Bloodbag,Entrails",
		});
		Add("Hare", new TameRules
		{
			pregnancyChance = 0.33f,
			consumeItems = "Raspberry,Blueberries,Carrot,Turnip,Mushroom,Cloudberry,OnionSoup,Onion",
			consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f, pregnancyDuration = 60, growTime = 2300,
			maxCreatures = 7,
		});
		Add("Charred_Twitcher,Charred_Twitcher_Summoned", new TameRules
		{
			consumeItems = "SerpentMeatCooked,CookedBugMeat,CookedAsksvinMeat,CookedVoltureMeat", maxCreatures = 5,
			pregnancyDuration = 200, growTime = 3200, consumeRange = 2, consumeSearchRange = 20, size = 1.7f,
		});
		Add("Charred_Melee,Charred_Melee_Fader", new TameRules
		{
			consumeItems = "SerpentMeatCooked,CookedBugMeat,CookedAsksvinMeat,CookedVoltureMeat", maxCreatures = 5,
			pregnancyDuration = 200, growTime = 3200, consumeRange = 2, consumeSearchRange = 20, size = 1.7f,
		});
		Add("Charred_Archer,Charred_Archer_Fader", new TameRules
		{
			consumeItems = "SerpentMeatCooked,CookedBugMeat,CookedAsksvinMeat,CookedVoltureMeat", maxCreatures = 5,
			pregnancyDuration = 200, growTime = 3200, consumeRange = 2, consumeSearchRange = 20, size = 1.7f,
		});
		Add("Charred_Mage", new TameRules
		{
			consumeItems = "MorgenHeart,BlackCore", maxCreatures = 5, pregnancyDuration = 200, growTime = 3200,
			consumeRange = 2, consumeSearchRange = 20, size = 1.7f,
		});
		Add("Volture", new TameRules
		{
			consumeItems = "AsksvinMeat,MorgenHeart,Softtissue,BugMeat", maxCreatures = 5, pregnancyDuration = 200,
			growTime = 1800, consumeRange = 2, consumeSearchRange = 20, size = 1.7f, egg = "chicken(1600:#A87F4E:2)",
			offspringName = "Volture_Chick",
		});
		Add("BlobLava", new TameRules
		{
			consumeItems = "Tar,Ooze", maxCreatures = 5, pregnancyDuration = 200, growTime = 3200, consumeRange = 2,
			consumeSearchRange = 20, size = 1.7f,
		});
		Add("BonemawSerpent", new TameRules
		{
			consumeItems = "SerpentMeatCooked,AsksvinEgg,PiquantPie,RoastedCrustPie", maxCreatures = 5,
			pregnancyDuration = 250, growTime = 2200, consumeRange = 2.5f, consumeSearchRange = 20, size = 2,
			egg = "asksvin(1900:#C42B2B:1.5)",
		});
		Add("Morgen,Morgen_NonSleeping", new TameRules
		{
			consumeItems = "SerpentMeatCooked,AsksvinEgg,PiquantPie,RoastedCrustPie,CookedBoneMawSerpentMeat",
			maxCreatures = 5, pregnancyDuration = 250, growTime = 3200, consumeRange = 2.5f, consumeSearchRange = 20,
			size = 2,
		});
		Add("FallenValkyrie", new TameRules
		{
			consumeItems = "SerpentMeatCooked,AsksvinEgg,PiquantPie,RoastedCrustPie,CookedBoneMawSerpentMeat",
			maxCreatures = 5, pregnancyDuration = 250, growTime = 2200, consumeRange = 2.5f, consumeSearchRange = 20,
			size = 2, egg = "chicken(1900:#F1B5A5:3)",
		});
		Add("Seal", new TameRules
		{
			pregnancyChance = 0.33f,
			consumeItems = "Raspberry,Blueberries,Carrot,Turnip,Mushroom,Cloudberry,OnionSoup,Onion",
			consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f, pregnancyDuration = 60, growTime = 2300,
			maxCreatures = 7, offspringPrefab = "Seal_Pup",
		});
		Add("GoblinDeepNorth", new TameRules
		{
			pregnancyDuration = 120, growTime = 2900, maxCreatures = 7,
			consumeItems = "SerpentMeatCooked,CookedLoxMeat,BloodPudding,FishWraps,LoxPie,TurnipStew,SerpentStew,BlackSoup,WolfMeatSkewer,WolfJerky,CookedWolfMeat,CookedHareMeat",
			hostileToSelf = true, consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f,
		});
		Add("Elaking", new TameRules
		{
			consumeItems = "SealBlubber,MooseMeat", maxCreatures = 5, pregnancyDuration = 250, growTime = 3200,
			consumeRange = 2.5f, consumeSearchRange = 20, size = 1.7f,
		});
		Add("ElakingMole", new TameRules
		{
			consumeItems = "SealBlubber,MooseMeat", maxCreatures = 5, pregnancyDuration = 250, growTime = 3200,
			consumeRange = 2.5f, consumeSearchRange = 20, size = 2,
		});
		Add("BlobMorkMini", new TameRules
		{
			consumeItems = "SealBlubber,MooseMeat", maxCreatures = 5, pregnancyDuration = 250, growTime = 3200,
			consumeRange = 2.5f, consumeSearchRange = 20, size = 2, procreation = false,
		});
		Add("BlobMork", new TameRules
		{
			consumeItems = "SealBlubber,MooseMeat", maxCreatures = 5, pregnancyDuration = 250, growTime = 180,
			consumeRange = 2.5f, consumeSearchRange = 20, size = 2, offspringPrefab = "BlobMorkMini",
		});
		Add("Barka", new TameRules
		{
			consumeItems = "CookedMooseMeat", maxCreatures = 5, pregnancyDuration = 250, growTime = 3200,
			consumeRange = 2.5f, consumeSearchRange = 20, size = 3,
		});
		Add("JotunWitch", new TameRules
		{
			consumeItems = "CookedMooseMeat", maxCreatures = 5, pregnancyDuration = 250, growTime = 3200,
			consumeRange = 2.5f, consumeSearchRange = 20, size = 2,
		});
		Add("TrollFrost", new TameRules
		{
			consumeItems = "CookedMooseMeat", maxCreatures = 4, pregnancyDuration = 200, growTime = 4000,
			consumeRange = 4, consumeSearchRange = 30, size = 3,
		});
		Add("JotunWarriorDualWield", new TameRules
		{
			consumeItems = "CookedMooseMeat", maxCreatures = 5, pregnancyDuration = 250, growTime = 3200,
			consumeRange = 2.5f, consumeSearchRange = 20, size = 2,
		});
		Add("Skeleton_Hildir,Skeleton_Hildir_nochest", new TameRules
		{
			pregnancyDuration = 120, growTime = 2900, maxCreatures = 3, consumeRange = 1.4f, consumeSearchRange = 15,
			size = 1.5f, requiredWorldKeys = "defeated_eikthyr",
			consumeItems = "CookedMeat,CookedLoxMeat,Sausages,NeckTailGrilled,SerpentMeatCooked,FishCooked,CookedDeerMeat,BoarJerky,WolfJerky,CookedWolfMeat,CookedHareMeat",
		});
		Add("Fenring_Cultist_Hildir,Fenring_Cultist_Hildir_nochest", new TameRules
		{
			pregnancyDuration = 140, growTime = 3300, maxCreatures = 3, consumeRange = 1.4f, consumeSearchRange = 15,
			size = 1.5f, requiredWorldKeys = "defeated_eikthyr",
			consumeItems = "SerpentMeat,RawMeat,NeckTail,FishRaw,LoxMeat,DeerMeat,WolfMeat,HareMeat",
		});
		Add("GoblinShaman_Hildir,GoblinShaman_Hildir_nochest", new TameRules
		{
			pregnancyDuration = 180, growTime = 3300, maxCreatures = 3, consumeRange = 1.4f, consumeSearchRange = 15,
			size = 1.5f, requiredWorldKeys = "defeated_eikthyr",
			consumeItems = "SerpentMeatCooked,CookedLoxMeat,BloodPudding,FishWraps,LoxPie,TurnipStew,SerpentStew,BlackSoup,WolfMeatSkewer,WolfJerky,CookedWolfMeat,CookedHareMeat",
			hostileToSelf = true,
		});
		Add("GoblinBruteBros,GoblinBruteBros_nochest", new TameRules
		{
			pregnancyDuration = 180, growTime = 3300, maxCreatures = 3, consumeRange = 1.4f, consumeSearchRange = 15,
			size = 1.5f, requiredWorldKeys = "defeated_eikthyr",
			consumeItems = "SerpentMeatCooked,CookedLoxMeat,BloodPudding,FishWraps,LoxPie,TurnipStew,SerpentStew,BlackSoup,WolfMeatSkewer,WolfJerky,CookedWolfMeat,CookedHareMeat",
			hostileToSelf = true,
		});
		Add("Charred_Melee_Dyrnwyn", new TameRules
		{
			consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f, requiredWorldKeys = "defeated_eikthyr",
			maxCreatures = 3, consumeItems = "MorgenHeart,BlackCore", pregnancyDuration = 200, growTime = 4000,
		});
		Add("BogWitchKvastur", new TameRules
		{
			pregnancyChance = 0.66f, consumeRange = 1.4f, consumeSearchRange = 15, size = 1.5f,
			consumeItems = "YggdrasilWood", pregnancyDuration = 250, growTime = 3400, offspringName = "Kvester",
			requiredWorldKeys = "defeated_bonemass", trade = "TrophyKvastur:10",
		});
		Add("Eikthyr", new TameRules
		{
			maxCreatures = 4, pregnancyDuration = 200, growTime = 4000, consumeRange = 2.2f, consumeSearchRange = 20,
			size = 2.1f,
			consumeItems = "Raspberry,Blueberries,Carrot,Turnip,Mushroom,Cloudberry,Onion,Honey,Barley,Bread",
			requiredWorldKeys = "defeated_eikthyr",
		});
		Add("gd_king", new TameRules
		{
			maxCreatures = 4, pregnancyDuration = 200, growTime = 4000, consumeRange = 4, consumeSearchRange = 30,
			size = 3,
			consumeItems = "CookedMeat,CookedLoxMeat,Sausages,NeckTailGrilled,SerpentMeatCooked,FishCooked,CookedDeerMeat,BoarJerky,WolfJerky,CookedWolfMeat,CookedHareMeat",
			requiredWorldKeys = "defeated_gdking",
		});
		Add("Bonemass", new TameRules
		{
			maxCreatures = 4, pregnancyDuration = 200, growTime = 4000, consumeRange = 4, consumeSearchRange = 30,
			size = 3, consumeItems = "SerpentMeat,RawMeat,NeckTail,FishRaw,LoxMeat,DeerMeat,WolfMeat,HareMeat",
			requiredWorldKeys = "defeated_Bonemass",
		});
		Add("Dragon", new TameRules
		{
			maxCreatures = 4, pregnancyDuration = 200, growTime = 4000, consumeRange = 4, consumeSearchRange = 30,
			size = 3, consumeItems = "SerpentMeat,RawMeat,NeckTail,FishRaw,LoxMeat,DeerMeat,WolfMeat,HareMeat",
			requiredWorldKeys = "defeated_Dragon",
		});
		Add("GoblinKing", new TameRules
		{
			maxCreatures = 4, pregnancyDuration = 200, growTime = 4000, consumeRange = 4, consumeSearchRange = 30,
			size = 3,
			consumeItems = "CookedMeat,CookedLoxMeat,Sausages,NeckTailGrilled,SerpentMeatCooked,FishCooked,CookedDeerMeat,BoarJerky,WolfJerky,CookedWolfMeat,CookedHareMeat",
			requiredWorldKeys = "defeated_GoblinKing",
		});
		Add("SeekerQueen", new TameRules
		{
			maxCreatures = 4, pregnancyDuration = 200, growTime = 2500, consumeRange = 4, consumeSearchRange = 30,
			size = 3, requiredWorldKeys = "defeated_queen",
			consumeItems = "Sap,HareMeat,CookedHareMeat,ChickenMeat,CookedChickenMeat,RoyalJelly",
			egg = "drake(2400:#7D00B0:2)",
		});
		Add("Fader", new TameRules
		{
			maxCreatures = 4, pregnancyDuration = 250, growTime = 4000, consumeRange = 4, consumeSearchRange = 30,
			size = 3, requiredWorldKeys = "defeated_fader",
			consumeItems = "SerpentMeatCooked,CookedBoneMawSerpentMeat",
		});
		return rules;
	}
}
